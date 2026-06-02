namespace FineTuning.API.Controllers;

using FineTuning.Application.DTOs;
using FineTuning.Application.Services;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class DatasetsController(IDatasetService svc) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<DatasetSummaryDto>>> List(CancellationToken ct)
        => Ok(await svc.ListAsync(ct));

    [HttpGet("{id}")]
    public async Task<ActionResult<DatasetSummaryDto>> Get(string id, CancellationToken ct)
    {
        var ds = await svc.GetAsync(id, ct);
        return ds is null ? NotFound() : Ok(ds);
    }

    [HttpPost]
    public async Task<ActionResult<DatasetSummaryDto>> Create(
        [FromBody] CreateDatasetRequest req, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var ds = await svc.CreateAsync(req, ct);
        return CreatedAtAction(nameof(Get), new { id = ds.Id }, ds);
    }
}
