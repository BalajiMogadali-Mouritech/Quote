using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuoteClean.Application.Abstractions;
using QuoteClean.Application.DTOs;
using QuoteClean.Application.Features.MasterComponents;
using QuoteClean.Application.Features.Margins;

namespace Quote.Server.Controllers;

// ── Master Components ─────────────────────────────────────────────────────────
[Authorize]
[Route("api/[controller]")]
public sealed class MasterComponentsController : ApiControllerBase
{
    private readonly IQueryHandler<GetMasterComponentsQuery, List<MasterComponentDto>> _getAll;
    private readonly ICommandHandler<CreateMasterComponentCommand, MasterComponentDto> _create;
    private readonly ICommandHandler<UpdateMasterComponentCommand, MasterComponentDto> _update;

    public MasterComponentsController(
        IQueryHandler<GetMasterComponentsQuery, List<MasterComponentDto>> getAll,
        ICommandHandler<CreateMasterComponentCommand, MasterComponentDto> create,
        ICommandHandler<UpdateMasterComponentCommand, MasterComponentDto> update)
    {
        _getAll = getAll; _create = create; _update = update;
    }

    // GET /api/mastercomponents  — all authenticated roles
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _getAll.HandleAsync(new GetMasterComponentsQuery(), ct));

    // POST /api/mastercomponents  — Manager + Admin
    [HttpPost]
    [Authorize(Roles = "SalesManager,Admin")]
    public async Task<IActionResult> Create(
        [FromBody] CreateMasterComponentRequest req, CancellationToken ct)
    {
        var result = await _create.HandleAsync(
            new CreateMasterComponentCommand(
                req.ComponentType, req.Name,
                req.Description, req.DefaultCost, CurrentUserId), ct);
        return CreatedAtAction(nameof(GetAll), new { id = result.Id }, result);
    }

    // PUT /api/mastercomponents/{id}  — Manager + Admin
    [HttpPut("{id}")]
    [Authorize(Roles = "SalesManager,Admin")]
    public async Task<IActionResult> Update(
        int id, [FromBody] UpdateMasterComponentRequest req, CancellationToken ct)
        => Ok(await _update.HandleAsync(
            new UpdateMasterComponentCommand(
                id, req.Name, req.Description,
                req.DefaultCost, req.IsActive, CurrentUserId), ct));
}


