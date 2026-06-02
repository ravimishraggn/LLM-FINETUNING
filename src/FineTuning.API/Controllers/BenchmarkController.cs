namespace FineTuning.API.Controllers;

using FineTuning.Application.DTOs;
using FineTuning.Application.Services;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class BenchmarkController(IBenchmarkService svc) : ControllerBase
{
    /// <summary>
    /// Run accuracy benchmark.
    /// Set FineTunedModel to null to measure only the base model.
    /// Set both BaseModel and FineTunedModel to compare before vs after.
    /// OllamaUrl example: http://ollama:11434  (or http://host.docker.internal:11434)
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<BenchmarkReportDto>> Run(
        [FromBody] BenchmarkRequest req, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var report = await svc.RunAsync(req, ct);
        return Ok(report);
    }
}
