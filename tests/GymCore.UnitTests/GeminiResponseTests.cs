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
        Assert.DoesNotContain("test-only-key", capturedBody!);
        using var json = JsonDocument.Parse(capturedBody!);
        var config = json.RootElement.GetProperty("generationConfig");
        Assert.Equal("application/json", config.GetProperty("responseMimeType").GetString());
        var schema = config.GetProperty("responseJsonSchema");
        Assert.Equal(4, schema.GetProperty("required").GetArrayLength());
        Assert.Equal(3, schema.GetProperty("properties").GetProperty("recommendations").GetProperty("maxItems").GetInt32());
        var prompt = json.RootElement.GetProperty("contents")[0].GetProperty("parts")[0].GetProperty("text").GetString()!;
        using var metricsJson = JsonDocument.Parse(prompt);
        Assert.Equal(new[] { "From", "ToInclusive", "Today", "ActiveMemberCountToday", "ExpiringNext7Days", "CollectionsInRangeTry", "VisitsInRange", "NewMembershipsInRange", "OutstandingBalanceTodayTry" },
            metricsJson.RootElement.EnumerateObject().Select(p => p.Name).ToArray());
        foreach (var banned in new[] { "MemberName", "MemberId", "Phone", "Email", "ConnectionString" }) Assert.DoesNotContain(banned, prompt);
    }

    [Theory]
    [InlineData("", "gemini-3.5-flash-lite")]
    [InlineData("   ", "gemini-3.5-flash-lite")]
    [InlineData("gemini-3.8-flash", "gemini-3.8-flash")]
    public async Task VerifiedModelsRequestStructuredOutput(string configured, string expected)
    {
        using var http = new HttpClient(new AsyncHandler(async (request, ct) =>
        {
            Assert.EndsWith($"/models/{expected}:generateContent", request.RequestUri!.AbsolutePath);
            using var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));
            var config = json.RootElement.GetProperty("generationConfig");
            Assert.True(config.TryGetProperty("responseJsonSchema", out _));
            Assert.False(config.TryGetProperty("thinkingConfig", out _));
            return JsonResponse(HttpStatusCode.OK, Valid);
        }));
        var analyst = new GeminiBusinessAnalyst(http, "test-only-key", configured);
        await analyst.AnalyzeAsync(Metrics, CancellationToken.None);
    }

    [Fact]
    public async Task OtherModelsKeepTheirDefaultThinkingSettings()
    {
        using var http = new HttpClient(new AsyncHandler(async (request, ct) =>
        {
            using var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));
            Assert.False(json.RootElement.GetProperty("generationConfig").TryGetProperty("thinkingConfig", out _));
            return JsonResponse(HttpStatusCode.OK, Valid);
        }));
        var analyst = new GeminiBusinessAnalyst(http, "test-only-key", "gemini-2.5-flash");
        await analyst.AnalyzeAsync(Metrics, CancellationToken.None);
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
    [InlineData("MAX_TOKENS")]
    [InlineData("SAFETY")]
    [InlineData(null)]
    public async Task UnfinishedResponseIsRejectedEvenWhenTextLooksValid(string? reason)
    {
        var analyst = Create(_ => JsonResponse(HttpStatusCode.OK, Valid, reason));
        await Assert.ThrowsAsync<InvalidDataException>(() => analyst.AnalyzeAsync(Metrics, CancellationToken.None));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("{\"candidates\":null}")]
    [InlineData("{\"candidates\":[{\"finishReason\":\"STOP\",\"content\":{\"parts\":[]}}]}")]
    public async Task BadResponseEnvelopeIsRejected(string response)
    {
        var analyst = Create(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(response) });
        await Assert.ThrowsAsync<InvalidDataException>(() => analyst.AnalyzeAsync(Metrics, CancellationToken.None));
    }

    [Fact]
    public async Task RejectsTooManyFindingsWithoutDisplayingPayload()
    {
        var invalid = Valid.Replace("\"17 aktif üye\"", "\"a\",\"b\",\"c\",\"private-marker\"");
        var analyst = Create(_ => JsonResponse(HttpStatusCode.OK, invalid));
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => analyst.AnalyzeAsync(Metrics, CancellationToken.None));
        Assert.DoesNotContain("private-marker", error.ToString());
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task ClientErrorsDoNotRetryOrExposeBody(HttpStatusCode status)
    {
        var calls = 0;
        var analyst = Create(_ => { calls++; return new HttpResponseMessage(status) { Content = new StringContent("private-marker") }; });
        var error = await Assert.ThrowsAsync<AnalysisProviderException>(() => analyst.AnalyzeAsync(Metrics, CancellationToken.None));
        Assert.DoesNotContain("private-marker", error.ToString());
        Assert.Equal(status == HttpStatusCode.BadRequest ? AnalysisErrorKind.Unknown : AnalysisErrorKind.Authentication, error.Kind);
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
    public async Task PreCancelledRequestNeverLeavesClient()
    {
        var calls = 0;
        var analyst = Create(_ => { calls++; return new HttpResponseMessage(HttpStatusCode.TooManyRequests); });
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => analyst.AnalyzeAsync(Metrics, cancellation.Token));
        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task CancellationDoesNotRetry()
    {
        var calls = 0;
        using var cancellation = new CancellationTokenSource();
        var analyst = Create(_ =>
        {
            calls++;
            cancellation.Cancel();
            return new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        });
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => analyst.AnalyzeAsync(Metrics, cancellation.Token));
        Assert.Equal(1, calls);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExcessiveRetryAfterStopsWithoutAnotherRequest(bool absolute)
    {
        var calls = 0;
        var analyst = Create(_ =>
        {
            calls++;
            var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
            response.Headers.RetryAfter = absolute ? new(DateTimeOffset.UtcNow.AddMinutes(1)) : new(TimeSpan.FromSeconds(60));
            return response;
        });
        var error = await Assert.ThrowsAsync<AnalysisProviderException>(() => analyst.AnalyzeAsync(Metrics, CancellationToken.None));
        Assert.Equal(AnalysisErrorKind.RateLimit, error.Kind);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task PersistentRateLimitStopsAfterSecondResponse()
    {
        var calls = 0;
        var analyst = Create(_ =>
        {
            calls++;
            return new HttpResponseMessage(HttpStatusCode.TooManyRequests) { Headers = { RetryAfter = new(TimeSpan.Zero) } };
        });
        var error = await Assert.ThrowsAsync<AnalysisProviderException>(() => analyst.AnalyzeAsync(Metrics, CancellationToken.None));
        Assert.Equal(AnalysisErrorKind.RateLimit, error.Kind);
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task TransportExceptionDoesNotLeakDetails()
    {
        var analyst = Create(_ => throw new HttpRequestException("private-marker"));
        var error = await Assert.ThrowsAsync<AnalysisProviderException>(() => analyst.AnalyzeAsync(Metrics, CancellationToken.None));
        Assert.Equal(AnalysisErrorKind.Connection, error.Kind);
        Assert.DoesNotContain("private-marker", error.ToString());
    }

    [Fact]
    public async Task RetryDelaySharesTheRequestDeadline()
    {
        var calls = 0;
        using var http = new HttpClient(new Handler(_ =>
        {
            calls++;
            return new HttpResponseMessage(HttpStatusCode.TooManyRequests) { Headers = { RetryAfter = new(TimeSpan.FromSeconds(2)) } };
        }));
        var analyst = new GeminiBusinessAnalyst(http, "test-only-key", "gemini-3.8-flash", TimeSpan.FromMilliseconds(250));
        await Assert.ThrowsAsync<TimeoutException>(() => analyst.AnalyzeAsync(Metrics, CancellationToken.None));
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

    private static HttpResponseMessage JsonResponse(HttpStatusCode status, string output, string? finishReason = "STOP") =>
        new(status) { Content = new StringContent(JsonSerializer.Serialize(new { candidates = new[] { new { finishReason, content = new { parts = new[] { new { text = output } } } } } }), Encoding.UTF8, "application/json") };

    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(send(request));
    }

    private sealed class AsyncHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request, cancellationToken);
    }
}
