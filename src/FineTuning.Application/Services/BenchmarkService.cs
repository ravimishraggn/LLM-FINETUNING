namespace FineTuning.Application.Services;

using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using FineTuning.Application.DTOs;
using Microsoft.Extensions.Logging;

public interface IBenchmarkService
{
    Task<BenchmarkReportDto> RunAsync(BenchmarkRequest req, CancellationToken ct = default);
}

public class BenchmarkService(IHttpClientFactory httpFactory, ILogger<BenchmarkService> logger) : IBenchmarkService
{
    // Fixed prompts that should return JSON — same prompts every run for fair comparison
    private static readonly string[] TestPrompts =
    [
        "Extract name and age from: Alice Johnson is 34 years old. Return only JSON.",
        "Extract name and age from: Bob Smith, age 27. Return only JSON.",
        "Extract name and age from: The candidate is Maria Garcia, she is 45. Return only JSON.",
        "Extract name and age from: Dr. James Lee (52) applied today. Return only JSON.",
        "Extract name and age from: Sara Connor, 29 years old, engineer. Return only JSON.",
        "Extract name and age from: Tom Hardy is thirty-one years old. Return only JSON.",
        "Extract name and age from: Ms. Chen Wei, born 1990, so currently 35. Return only JSON.",
        "Extract name and age from: Patient: David Kim, Age: 61. Return only JSON.",
        "Extract name and age from: My name is Priya Patel and I am 22. Return only JSON.",
        "Extract name and age from: The user John Doe has been registered at age 40. Return only JSON."
    ];

    public async Task<BenchmarkReportDto> RunAsync(BenchmarkRequest req, CancellationToken ct = default)
    {
        var shots = Math.Min(req.Shots, TestPrompts.Length);
        var prompts = TestPrompts.Take(shots).ToArray();

        logger.LogInformation("Benchmark: {Shots} shots on base={Base} tuned={Tuned}",
            shots, req.BaseModel, req.FineTunedModel ?? "none");

        var results = new List<BenchmarkResultDto>();
        int baseValid = 0, tunedValid = 0;

        foreach (var prompt in prompts)
        {
            var baseResp = await CallOllamaAsync(req.OllamaUrl, req.BaseModel, prompt, ct);
            var baseOk   = IsValidJson(baseResp);
            if (baseOk) baseValid++;

            string? tunedResp = null;
            bool?   tunedOk   = null;
            if (req.FineTunedModel is not null)
            {
                tunedResp = await CallOllamaAsync(req.OllamaUrl, req.FineTunedModel, prompt, ct);
                tunedOk   = IsValidJson(tunedResp);
                if (tunedOk == true) tunedValid++;
            }

            results.Add(new BenchmarkResultDto(prompt, baseResp, baseOk, tunedResp, tunedOk));
        }

        double baseAcc  = Math.Round(100.0 * baseValid  / shots, 1);
        double? tunedAcc = req.FineTunedModel is null ? null
            : Math.Round(100.0 * tunedValid / shots, 1);
        double? improvement = tunedAcc.HasValue ? Math.Round(tunedAcc.Value - baseAcc, 1) : null;

        return new BenchmarkReportDto(
            req.BaseModel, req.FineTunedModel, shots,
            baseValid, baseAcc,
            req.FineTunedModel is null ? null : tunedValid,
            tunedAcc, improvement,
            results);
    }

    private async Task<string> CallOllamaAsync(string ollamaUrl, string model, string prompt, CancellationToken ct)
    {
        try
        {
            var http = httpFactory.CreateClient();
            http.BaseAddress = new Uri(ollamaUrl.TrimEnd('/'));
            http.Timeout = TimeSpan.FromSeconds(60);

            var body = new { model, prompt, stream = false };
            var resp = await http.PostAsJsonAsync("/api/generate", body, ct);
            resp.EnsureSuccessStatusCode();

            var json = await resp.Content.ReadFromJsonAsync<JsonObject>(ct);
            return json?["response"]?.GetValue<string>() ?? string.Empty;
        }
        catch (Exception ex)
        {
            logger.LogWarning("Ollama call failed for {Model}: {Err}", model, ex.Message);
            return $"[ERROR: {ex.Message}]";
        }
    }

    private static bool IsValidJson(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        // extract first {...} block from response
        var start = text.IndexOf('{');
        var end   = text.LastIndexOf('}');
        if (start < 0 || end < start) return false;
        try
        {
            JsonDocument.Parse(text[start..(end + 1)]);
            return true;
        }
        catch { return false; }
    }
}
