using System.Net;
using System.Text;
using System.Text.Json;
using GymCore.Application.Abstractions;
using GymCore.Application.Analytics;

namespace GymCore.Infrastructure.Analytics;

public sealed class GeminiBusinessAnalyst : IBusinessAnalyst
{
    private const int MaxResponseBytes = 12_000;
    private readonly HttpClient _http;
    private readonly string _apiKey;
    private readonly string _model;
    private readonly TimeSpan _timeout;

    public GeminiBusinessAnalyst(HttpClient http)
        : this(http, Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? string.Empty,
            Environment.GetEnvironmentVariable("GEMINI_MODEL") ?? "gemini-3.8-flash") { }

    public GeminiBusinessAnalyst(HttpClient http, string apiKey, string model)
        : this(http, apiKey, model, TimeSpan.FromSeconds(30)) { }

    public GeminiBusinessAnalyst(HttpClient http, string apiKey, string model, TimeSpan timeout)
    {
        _http = http;
        _apiKey = apiKey;
        _model = model;
        _timeout = timeout;
    }

    public async Task<AnalysisResult> AnalyzeAsync(AnalysisMetrics metrics, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_apiKey)) throw new InvalidOperationException("Gemini API anahtarı yapılandırılmamış.");
        try { return await AnalyzeCoreAsync(metrics, ct); }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        { throw new TimeoutException($"Gemini isteği {_timeout.TotalSeconds:0} saniye içinde tamamlanmadı."); }
    }

    private async Task<AnalysisResult> AnalyzeCoreAsync(AnalysisMetrics metrics, CancellationToken ct)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(_timeout);
        var payload = JsonSerializer.Serialize(new
        {
            systemInstruction = new { parts = new[] { new { text = "Türkçe yanıtla. Yalnız aşağıdaki doğrulanmış sayısal ölçüleri kullan. Verilmeyen değerleri uydurma. Bulgular ve öneriler gerçek değil, öneridir. Yalnız JSON döndür: summary (string), findings (en fazla 3 string), recommendations (en fazla 3 string), limitations (string)." } } },
            contents = new[] { new { role = "user", parts = new[] { new { text = JsonSerializer.Serialize(new
            {
                metrics.From, metrics.ToInclusive, metrics.Today, metrics.ActiveMemberCountToday,
                metrics.ExpiringNext7Days, metrics.CollectionsInRangeTry, metrics.VisitsInRange,
                metrics.NewMembershipsInRange, metrics.OutstandingBalanceTodayTry
            }) } } } },
            generationConfig = new { responseMimeType = "application/json" }
        });

        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post,
                $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(_model)}:generateContent");
            request.Headers.Add("x-goog-api-key", _apiKey);
            request.Content = new StringContent(payload, Encoding.UTF8, "application/json");
            HttpResponseMessage response;
            try { response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token); }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            { throw new TimeoutException($"Gemini isteği {_timeout.TotalSeconds:0} saniye içinde tamamlanmadı."); }
            using (response)
            {
                if ((response.StatusCode == HttpStatusCode.TooManyRequests || (int)response.StatusCode >= 500) && attempt == 0)
                {
                    var delay = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromMilliseconds(100);
                    if (delay > TimeSpan.FromSeconds(2)) throw new HttpRequestException("Gemini geçici olarak kullanılamıyor.");
                    try { await Task.Delay(delay, deadline.Token); }
                    catch (OperationCanceledException) when (!ct.IsCancellationRequested)
                    { throw new TimeoutException($"Gemini isteği {_timeout.TotalSeconds:0} saniye içinde tamamlanmadı."); }
                    continue;
                }
                if (!response.IsSuccessStatusCode)
                    throw new HttpRequestException(response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
                        ? "Gemini kimlik doğrulaması başarısız; API anahtarını kontrol edin."
                        : "Gemini analizi şu anda tamamlanamadı.");
                var body = await ReadLimitedAsync(response, deadline.Token);
                try
                {
                    using var doc = JsonDocument.Parse(body);
                    var text = doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
                    if (string.IsNullOrWhiteSpace(text) || text.Length > MaxResponseBytes) throw new InvalidDataException();
                    var result = JsonSerializer.Deserialize<AnalysisResult>(text, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    return Validate(result);
                }
                catch (Exception ex) when (ex is JsonException or KeyNotFoundException or IndexOutOfRangeException or InvalidDataException)
                { throw new InvalidDataException("Gemini geçerli ve güvenli bir analiz yanıtı döndürmedi."); }
            }
        }
        throw new HttpRequestException("Gemini analizi tamamlanamadı.");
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
