using System.Net;
using System.Text;
using System.Text.Json;
using GymCore.Application.Abstractions;
using GymCore.Application.Analytics;

namespace GymCore.Infrastructure.Analytics;

public sealed class GeminiBusinessAnalyst : IBusinessAnalyst
{
    private const int MaxResponseBytes = 12_000;
    private const string DefaultModel = "gemini-3.5-flash-lite";
    private const string Instruction = """
        Spor salonu için kısa, Türkçe bir JSON analizi yaz. Her madde tek cümle olsun.
        Yalnız verilen ölçüleri kullan. Bugünkü değerlerle dönem toplamlarını ayır.
        Eğilim, neden, tahmin veya sayı uydurma. Tutarlar TL'dir.
        summary ve limitations birer metin olmalıdır. findings ve recommendations birer metin dizisidir.
        En fazla üç bulgu ve üç uygulanabilir öneri yaz. limitations alanında verinin sınırlarını açıkla. Önerileri kesin sonuç gibi sunma.
        """;
    private static readonly JsonSerializerOptions ResultOptions = new() { PropertyNameCaseInsensitive = true };
    private readonly HttpClient _http;
    private readonly string _apiKey;
    private readonly string _model;
    private readonly TimeSpan _timeout;

    public GeminiBusinessAnalyst(HttpClient http)
        : this(http, Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? string.Empty,
            Environment.GetEnvironmentVariable("GEMINI_MODEL") ?? DefaultModel) { }

    public GeminiBusinessAnalyst(HttpClient http, string apiKey, string model)
        : this(http, apiKey, model, TimeSpan.FromSeconds(30)) { }

    public GeminiBusinessAnalyst(HttpClient http, string apiKey, string model, TimeSpan timeout)
    {
        _http = http;
        _apiKey = apiKey;
        _model = string.IsNullOrWhiteSpace(model) ? DefaultModel : model.Trim();
        _timeout = timeout;
    }

    public async Task<AnalysisResult> AnalyzeAsync(AnalysisMetrics metrics, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(_apiKey)) throw new InvalidOperationException("Gemini API anahtarı yapılandırılmamış.");
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(_timeout);
        try { return await AnalyzeCoreAsync(metrics, deadline.Token); }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested && !ct.IsCancellationRequested)
        { throw new TimeoutException($"Gemini isteği {_timeout.TotalSeconds:0} saniye içinde tamamlanmadı."); }
        catch (HttpRequestException ex)
        {
            var (kind, message) = ex.StatusCode switch
            {
                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => (AnalysisErrorKind.Authentication, "Gemini kimlik doğrulaması başarısız."),
                HttpStatusCode.TooManyRequests => (AnalysisErrorKind.RateLimit, "Gemini istek sınırına ulaşıldı."),
                >= HttpStatusCode.InternalServerError => (AnalysisErrorKind.ServiceUnavailable, "Gemini hizmeti şu anda yoğun."),
                null => (AnalysisErrorKind.Connection, "Gemini bağlantısı kurulamadı."),
                _ => (AnalysisErrorKind.Unknown, "Gemini analizi şu anda tamamlanamadı.")
            };
            throw new AnalysisProviderException(kind, message);
        }
    }

    private async Task<AnalysisResult> AnalyzeCoreAsync(AnalysisMetrics metrics, CancellationToken ct)
    {
        var generationConfig = new Dictionary<string, object> { ["responseMimeType"] = "application/json" };
        if (_model is DefaultModel or "gemini-3.8-flash")
        {
            var listSchema = new { type = "array", maxItems = 3, items = new { type = "string" } };
            generationConfig["responseJsonSchema"] = new
            {
                type = "object",
                properties = new
                {
                    summary = new { type = "string" },
                    findings = listSchema,
                    recommendations = listSchema,
                    limitations = new { type = "string" }
                },
                required = new[] { "summary", "findings", "recommendations", "limitations" }
            };
        }

        var payload = JsonSerializer.Serialize(new
        {
            systemInstruction = new { parts = new[] { new { text = Instruction } } },
            contents = new[] { new { role = "user", parts = new[] { new { text = JsonSerializer.Serialize(new
            {
                metrics.From, metrics.ToInclusive, metrics.Today, metrics.ActiveMemberCountToday,
                metrics.ExpiringNext7Days, metrics.CollectionsInRangeTry, metrics.VisitsInRange,
                metrics.NewMembershipsInRange, metrics.OutstandingBalanceTodayTry
            }) } } } },
            generationConfig
        });

        for (var attempt = 0; attempt < 2; attempt++)
        {
            ct.ThrowIfCancellationRequested();
            using var request = new HttpRequestMessage(HttpMethod.Post,
                $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(_model)}:generateContent");
            request.Headers.Add("x-goog-api-key", _apiKey);
            request.Content = new StringContent(payload, Encoding.UTF8, "application/json");
            using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            ct.ThrowIfCancellationRequested();
            if (attempt == 0 && (response.StatusCode == HttpStatusCode.TooManyRequests || (int)response.StatusCode is >= 500 and <= 599))
            {
                var retry = response.Headers.RetryAfter;
                var delay = retry?.Delta ?? (retry?.Date - DateTimeOffset.UtcNow) ?? TimeSpan.FromSeconds(1);
                if (delay <= TimeSpan.FromSeconds(2))
                {
                    if (delay > TimeSpan.Zero) await Task.Delay(delay, ct);
                    continue;
                }
            }
            response.EnsureSuccessStatusCode();
            var body = await ReadLimitedAsync(response, ct);
            ct.ThrowIfCancellationRequested();
            return ParseResponse(body);
        }
        throw new HttpRequestException("Gemini analizi tamamlanamadı.");
    }

    private static AnalysisResult ParseResponse(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            var candidate = doc.RootElement.GetProperty("candidates")[0];
            if (candidate.GetProperty("finishReason").GetString() != "STOP") throw new InvalidDataException();
            var parts = candidate.GetProperty("content").GetProperty("parts");
            var text = string.Concat(parts.EnumerateArray()
                .Where(part => !part.TryGetProperty("thought", out var thought) || !thought.GetBoolean())
                .Select(part => part.GetProperty("text").GetString()));
            if (string.IsNullOrWhiteSpace(text)) throw new InvalidDataException();
            return Validate(JsonSerializer.Deserialize<AnalysisResult>(text, ResultOptions));
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or IndexOutOfRangeException
                                   or InvalidOperationException or InvalidDataException)
        {
            throw new InvalidDataException("Gemini geçerli ve tam bir analiz yanıtı döndürmedi.");
        }
    }

    private static AnalysisResult Validate(AnalysisResult? result)
    {
        if (result is null || !ValidText(result.Summary, 2000) || !ValidText(result.Limitations, 2000) ||
            result.Findings is null || result.Recommendations is null || result.Findings.Count > 3 || result.Recommendations.Count > 3 ||
            result.Findings.Any(x => !ValidText(x, 800)) || result.Recommendations.Any(x => !ValidText(x, 800)))
            throw new InvalidDataException("Gemini geçerli ve güvenli bir analiz yanıtı döndürmedi.");
        return result with { Summary = result.Summary.Trim(), Limitations = result.Limitations.Trim(),
            Findings = result.Findings.Select(x => x.Trim()).ToArray(), Recommendations = result.Recommendations.Select(x => x.Trim()).ToArray() };
    }

    private static bool ValidText(string? text, int max) => !string.IsNullOrWhiteSpace(text) && text.Length <= max && !text.Contains('\0');

    private static async Task<string> ReadLimitedAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.Content.Headers.ContentLength is > MaxResponseBytes) throw new InvalidDataException("Gemini yanıtı izin verilen boyutu aşıyor.");
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var output = new MemoryStream();
        var buffer = new byte[2048];
        int read;
        while ((read = await stream.ReadAsync(buffer, ct)) > 0)
        {
            if (output.Length + read > MaxResponseBytes) throw new InvalidDataException("Gemini yanıtı izin verilen boyutu aşıyor.");
            output.Write(buffer, 0, read);
        }
        return Encoding.UTF8.GetString(output.ToArray());
    }
}
