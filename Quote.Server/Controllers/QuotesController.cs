using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuoteClean.Application.Abstractions;
using QuoteClean.Application.DTOs;
using QuoteClean.Application.Features.Customers.Queries;
using QuoteClean.Application.Features.Quotes.Commands;
using QuoteClean.Application.Features.Quotes.Queries;

namespace Quote.Server.Controllers;

// ── Quotes ────────────────────────────────────────────────────────────────────
[Authorize]
[Route("api/[controller]")]
public sealed class QuotesController : ApiControllerBase
{
    private readonly IQueryHandler<GetAllQuotesQuery, List<QuoteSummaryDto>> _getAll;
    private readonly IQueryHandler<GetQuoteByIdQuery, QuoteDto> _getById;
    private readonly IQueryHandler<GetVersionsQuery, VersionCompareDto> _getVersions;
    private readonly IQueryHandler<GetQuoteMarginQuery, MarginInfoDto> _getMargin;
    private readonly ICommandHandler<CreateQuoteCommand, QuoteDto> _create;
    private readonly ICommandHandler<AddLineItemCommand, QuoteDto> _addItem;
    private readonly ICommandHandler<RemoveLineItemCommand, QuoteDto> _removeItem;
    private readonly ICommandHandler<CreateVersionCommand, QuoteDto> _createVersion;
    private readonly ICommandHandler<FinalizeQuoteCommand, QuoteDto> _finalize;
    private readonly ICommandHandler<SubmitQuoteCommand, QuoteDto> _submit;
    private readonly ICommandHandler<ApproveQuoteCommand, QuoteDto> _approve;
    private readonly ICommandHandler<ExportQuoteCommand, byte[]> _export;

    public QuotesController(
        IQueryHandler<GetAllQuotesQuery, List<QuoteSummaryDto>> getAll,
        IQueryHandler<GetQuoteByIdQuery, QuoteDto> getById,
        IQueryHandler<GetVersionsQuery, VersionCompareDto> getVersions,
        IQueryHandler<GetQuoteMarginQuery, MarginInfoDto> getMargin,
        ICommandHandler<CreateQuoteCommand, QuoteDto> create,
        ICommandHandler<AddLineItemCommand, QuoteDto> addItem,
        ICommandHandler<RemoveLineItemCommand, QuoteDto> removeItem,
        ICommandHandler<CreateVersionCommand, QuoteDto> createVersion,
        ICommandHandler<FinalizeQuoteCommand, QuoteDto> finalize,
        ICommandHandler<SubmitQuoteCommand, QuoteDto> submit,
        ICommandHandler<ApproveQuoteCommand, QuoteDto> approve,
        ICommandHandler<ExportQuoteCommand, byte[]> export)
    {
        _getAll = getAll; _getById = getById;
        _getVersions = getVersions; _getMargin = getMargin;
        _create = create; _addItem = addItem; _removeItem = removeItem;
        _createVersion = createVersion; _finalize = finalize;
        _submit = submit; _approve = approve; _export = export;
    }

    // GET /api/quotes
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _getAll.HandleAsync(
            new GetAllQuotesQuery(CurrentUserId, CurrentRole), ct));

    // GET /api/quotes/{id}
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
        => Ok(await _getById.HandleAsync(
            new GetQuoteByIdQuery(id, CurrentUserId, CurrentRole), ct));

    // GET /api/quotes/{id}/versions
    [HttpGet("{id}/versions")]
    public async Task<IActionResult> GetVersions(int id, CancellationToken ct)
        => Ok(await _getVersions.HandleAsync(new GetVersionsQuery(id), ct));

    // GET /api/quotes/{id}/margin
    [HttpGet("{id}/margin")]
    public async Task<IActionResult> GetMargin(int id, CancellationToken ct)
        => Ok(await _getMargin.HandleAsync(new GetQuoteMarginQuery(id), ct));

    // POST /api/quotes
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateQuoteRequest req, CancellationToken ct)
    {
        var result = await _create.HandleAsync(
            new CreateQuoteCommand(
                req.QuoteName, req.QuoteDate,
                req.CustomerId, req.NewCustomer, CurrentUserId), ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    // POST /api/quotes/{id}/line-items
    [HttpPost("{id}/line-items")]
    public async Task<IActionResult> AddLineItem(
        int id, [FromBody] AddLineItemRequest req, CancellationToken ct)
        => Ok(await _addItem.HandleAsync(
            new AddLineItemCommand(
                id, req.ComponentType, req.Description,
                req.Cost, req.MasterComponentId,
                CurrentUserId, CurrentRole), ct));

    // DELETE /api/quotes/{id}/line-items/{itemId}
    [HttpDelete("{id}/line-items/{itemId}")]
    public async Task<IActionResult> RemoveLineItem(
        int id, int itemId, CancellationToken ct)
        => Ok(await _removeItem.HandleAsync(
            new RemoveLineItemCommand(id, itemId, CurrentUserId, CurrentRole), ct));

    // POST /api/quotes/{id}/versions
    [HttpPost("{id}/versions")]
    public async Task<IActionResult> CreateVersion(int id, CancellationToken ct)
    {
        var result = await _createVersion.HandleAsync(
            new CreateVersionCommand(id, CurrentUserId, CurrentRole), ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    // PATCH /api/quotes/{id}/finalize
    [HttpPatch("{id}/finalize")]
    public async Task<IActionResult> Finalize(int id, CancellationToken ct)
        => Ok(await _finalize.HandleAsync(
            new FinalizeQuoteCommand(id, CurrentUserId, CurrentRole), ct));

    // PATCH /api/quotes/{id}/submit
    [HttpPatch("{id}/submit")]
    public async Task<IActionResult> Submit(int id, CancellationToken ct)
        => Ok(await _submit.HandleAsync(
            new SubmitQuoteCommand(id, CurrentUserId, CurrentRole), ct));

    // PATCH /api/quotes/{id}/approve
    [HttpPatch("{id}/approve")]
    [Authorize(Roles = "SalesManager,Admin")]
    public async Task<IActionResult> Approve(
        int id, [FromBody] ApprovalRequest req, CancellationToken ct)
        => Ok(await _approve.HandleAsync(
            new ApproveQuoteCommand(id, req.Action, req.Notes, CurrentUserId), ct));

    // GET /api/quotes/{id}/export
    [HttpGet("{id}/export")]
    public async Task<IActionResult> Export(int id, CancellationToken ct)
    {
        var bytes = await _export.HandleAsync(
            new ExportQuoteCommand(id, CurrentUserId, CurrentRole), ct);
        return File(bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Quote-{id}.xlsx");
    }
}

