namespace FineTuning.API.Controllers;

using FineTuning.Application.DTOs;
using FineTuning.Application.Services;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class JobsController(IJobService svc) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<JobDto>>> List(CancellationToken ct)
        => Ok(await svc.ListAsync(ct));

    [HttpGet("{id}")]
    public async Task<ActionResult<JobDto>> Get(string id, CancellationToken ct)
    {
        var job = await svc.GetAsync(id, ct);
        return job is null ? NotFound() : Ok(job);
    }

    [HttpPost]
    public async Task<ActionResult<JobDto>> Create(
        [FromBody] CreateJobRequest req, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        try
        {
            var job = await svc.CreateAsync(req, ct);
            return CreatedAtAction(nameof(Get), new { id = job.Id }, job);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("{id}/cancel")]
    public async Task<IActionResult> Cancel(string id, CancellationToken ct)
    {
        var ok = await svc.CancelAsync(id, ct);
        return ok ? Ok(new { message = "Cancelled" }) : BadRequest(new { error = "Cannot cancel" });
    }
}
