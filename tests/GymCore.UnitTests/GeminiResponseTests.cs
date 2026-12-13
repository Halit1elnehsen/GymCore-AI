using System.Net;
using System.Text;
using System.Text.Json;
using GymCore.Application.Analytics;
using GymCore.Infrastructure.Analytics;

namespace GymCore.UnitTests;

public sealed class GeminiResponseTests
{
    private static readonly AnalysisMetrics Metrics = new(new(2026, 12, 1), new(2026, 12, 11), new(2026, 12, 11), 17, 2, 1250m, 24, 3, 400m);
    private const string Valid = "{\"summary\":\"Gelirler düzenli.\",\"findings\":[\"17 aktif üye\"],\"recommendations\":[\"Yenilemeleri takip edin.\"],\"limitations\":\"Veri dönemi sınırlı.\"}";

    [Fact]
    public async Task PayloadOnlyContainsApprovedMetricsAndKeyIsHeader()
    {
        string? capturedBody = null;
        string? capturedKey = null;
        Uri? capturedUri = null;
        var client = Create(_ => JsonResponse(HttpStatusCode.OK, Valid), request =>
        {
            capturedKey = request.Headers.GetValues("x-goog-api-key").Single();
            capturedUri = request.RequestUri;
            capturedBody = request.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
        });
        await client.AnalyzeAsync(Metrics, CancellationToken.None);

        Assert.Equal("test-only-key", capturedKey);
        Assert.Contains(":generateContent", capturedUri!.AbsolutePath);
        Assert.DoesNotContain("test-only-key", capturedUri.ToString());
        using var json = JsonDocument.Parse(capturedBody!);
        var prompt = json.RootElement.GetProperty("contents")[0].GetProperty("parts")[0].GetProperty("text").GetString()!;
        using var metricsJson = JsonDocument.Parse(prompt);
        Assert.Equal(new[] { "From", "ToInclusive", "Today", "ActiveMemberCountToday", "ExpiringNext7Days", "CollectionsInRangeTry", "VisitsInRange", "NewMembershipsInRange", "OutstandingBalanceTodayTry" },
            metricsJson.RootElement.EnumerateObject().Select(p => p.Name).ToArray());
        foreach (var banned in new[] { "MemberName", "MemberId", "Phone", "Email", "ConnectionString" }) Assert.DoesNotContain(banned, prompt);
    }

    [Fact]
    public async Task ValidResponseParsed()
    {
        var result = await Create(_ => JsonResponse(HttpStatusCode.OK, Valid)).AnalyzeAsync(Metrics, CancellationToken.None);
        Assert.Equal("Gelirler düzenli.", result.Summary);
        Assert.Single(result.Findings);
        Assert.Single(result.Recommendations);
    }

    [Fact]
    public async Task InvalidEmptyAndOversizedResponsesRejected()
    {
        await Assert.ThrowsAsync<InvalidDataException>(() => Create(_ => JsonResponse(HttpStatusCode.OK, "{}" )).AnalyzeAsync(Metrics, CancellationToken.None));
        await Assert.ThrowsAsync<InvalidDataException>(() => Create(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(new string('x', 12_100)) }).AnalyzeAsync(Metrics, CancellationToken.None));
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task UnauthorizedDoesNotRetry(HttpStatusCode status)
    {
        var calls = 0;
        var analyst = Create(_ => { calls++; return new HttpResponseMessage(status); });
        await Assert.ThrowsAsync<HttpRequestException>(() => analyst.AnalyzeAsync(Metrics, CancellationToken.None));
        Assert.Equal(1, calls);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task TransientFailureRetriesAtMostOnce(HttpStatusCode transientStatus)
    {
        var calls = 0;
        var analyst = Create(_ =>
        {
            calls++;
            if (calls == 1)
                return new HttpResponseMessage(transientStatus) { Headers = { RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.Zero) } };
            return JsonResponse(HttpStatusCode.OK, Valid);
        });
        await analyst.AnalyzeAsync(Metrics, CancellationToken.None);
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task CancellationDoesNotRetry()
    {
        var calls = 0;
        var analyst = Create(_ => { calls++; return new HttpResponseMessage(HttpStatusCode.TooManyRequests); });
        using var cancellation = new CancellationTokenSource(); cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => analyst.AnalyzeAsync(Metrics, cancellation.Token));
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task TimeoutShowsFailure()
    {
        var handler = new AsyncHandler(async (_, token) =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
            return JsonResponse(HttpStatusCode.OK, Valid);
        });
        var analyst = new GeminiBusinessAnalyst(new HttpClient(handler), "test-only-key", "gemini-3.8-flash", TimeSpan.FromMilliseconds(40));
        await Assert.ThrowsAsync<TimeoutException>(() => analyst.AnalyzeAsync(Metrics, CancellationToken.None));
    }

    private static GeminiBusinessAnalyst Create(Func<HttpRequestMessage, HttpResponseMessage> responder, Action<HttpRequestMessage>? capture = null) =>
        new(new HttpClient(new Handler(request => { capture?.Invoke(request); return responder(request); })), "test-only-key", "gemini-3.8-flash");

    private static HttpResponseMessage JsonResponse(HttpStatusCode status, string output) =>
        new(status) { Content = new StringContent(JsonSerializer.Serialize(new { candidates = new[] { new { content = new { parts = new[] { new { text = output } } } } } }), Encoding.UTF8, "application/json") };

    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(send(request));
    }

    private sealed class AsyncHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request, cancellationToken);
    }
}
