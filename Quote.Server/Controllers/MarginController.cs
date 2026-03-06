using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuoteClean.Application.Abstractions;
using QuoteClean.Application.DTOs;
using QuoteClean.Application.Features.MasterComponents;
using QuoteClean.Application.Features.Margins;

namespace Quote.Server.Controllers;

// ── Margin Config ─────────────────────────────────────────────────────────────
[Authorize(Roles = "Admin")]
[Route("api/[controller]")]
public sealed class MarginController : ApiControllerBase
{
    private readonly IQueryHandler<GetAllMarginsQuery, List<MarginConfigDto>> _getAll;
    private readonly ICommandHandler<UpsertMarginCommand, MarginConfigDto> _upsert;
    private readonly ICommandHandler<DeleteMarginCommand> _delete;

    public MarginController(
        IQueryHandler<GetAllMarginsQuery, List<MarginConfigDto>> getAll,
        ICommandHandler<UpsertMarginCommand, MarginConfigDto> upsert,
        ICommandHandler<DeleteMarginCommand> delete)
    {
        _getAll = getAll; _upsert = upsert; _delete = delete;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _getAll.HandleAsync(new GetAllMarginsQuery(), ct));

    [HttpPost]
    public async Task<IActionResult> Upsert(
        [FromBody] SetMarginRequest req, CancellationToken ct)
        => Ok(await _upsert.HandleAsync(
            new UpsertMarginCommand(req.Level, req.GroupId, req.UserId, req.MarginPercent), ct));

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _delete.HandleAsync(new DeleteMarginCommand(id), ct);
        return NoContent();
    }
}


