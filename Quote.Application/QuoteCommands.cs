using QuoteClean.Application.Abstractions;
using QuoteClean.Application.Common;
using QuoteClean.Application.DTOs;
using QuoteClean.Domain;
using QuoteClean.Domain.Entities;
using QuoteClean.Domain.Enums;
using QuoteClean.Domain.Exceptions;
using QuoteClean.Domain.Interfaces;

namespace QuoteClean.Application.Features.Quotes.Commands;



// ── Create Quote ──────────────────────────────────────────────────────────────
public sealed record CreateQuoteCommand(
    string QuoteName,
    DateTime QuoteDate,
    int CustomerId,
    CreateCustomerRequest? NewCustomer,
    int CreatedByUserId)
    : ICommand<QuoteDto>;

public sealed class CreateQuoteHandler
    : ICommandHandler<CreateQuoteCommand, QuoteDto>
{
    private readonly IUnitOfWork _uow;
    private readonly IMarginResolver _margins;
    private readonly IAuditService _audit;

    public CreateQuoteHandler(
        IUnitOfWork uow, IMarginResolver margins, IAuditService audit)
    {
        _uow = uow; _margins = margins; _audit = audit;
    }

    public async Task<QuoteDto> HandleAsync(
        CreateQuoteCommand cmd, CancellationToken ct = default)
    {
        int customerId;

        if (cmd.NewCustomer is not null)
        {
            var nc = cmd.NewCustomer;
            var customer = Customer.Create(
                nc.Name, nc.Address, nc.ContactNo,
                nc.IsExisting, nc.ContractDetails);
            await _uow.Customers.AddAsync(customer, ct);
            await _uow.CommitAsync(ct);
            customerId = customer.Id;
        }
        else
        {
            var exists = await _uow.Customers.GetByIdAsync(cmd.CustomerId, ct);
            if (exists is null)
                throw new NotFoundException(nameof(Customer), cmd.CustomerId);
            customerId = cmd.CustomerId;
        }

        var (marginPct, marginLevel) = await _margins.ResolveAsync(cmd.CreatedByUserId, ct);

        var quoteId = await _uow.Quotes.GenerateQuoteIdAsync(ct);
        var quote = Quote.Create(
            quoteId, cmd.QuoteName, customerId,
            cmd.CreatedByUserId, cmd.QuoteDate,
            marginPct, marginLevel);

        await _uow.Quotes.AddAsync(quote, ct);
        await _uow.CommitAsync(ct);

        await _audit.LogAsync("Quote", quote.Id, "Created", cmd.CreatedByUserId,
            newValues: new { quote.QuoteId, quote.QuoteName, Status = "Draft" }, ct: ct);

        var created = await _uow.Quotes.GetWithDetailsAsync(quote.Id, ct)
            ?? throw new InvalidOperationException("Quote not found after create.");

        return Mapper.ToDto(created);
    }
}

// ── Add Line Item ─────────────────────────────────────────────────────────────
public sealed record AddLineItemCommand(
    int QuoteId, string ComponentType, string Description,
    decimal Cost, int? MasterComponentId,
    int CallerId, UserRole CallerRole)
    : ICommand<QuoteDto>;

public sealed class AddLineItemHandler
    : ICommandHandler<AddLineItemCommand, QuoteDto>
{
    private readonly IUnitOfWork _uow;

    public AddLineItemHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<QuoteDto> HandleAsync(
        AddLineItemCommand cmd, CancellationToken ct = default)
    {
        var quote = await _uow.Quotes.GetWithDetailsAsync(cmd.QuoteId, ct)
            ?? throw new NotFoundException(nameof(Quote), cmd.QuoteId);

        if (cmd.CallerRole == UserRole.SalesRep && quote.CreatedByUserId != cmd.CallerId)
            throw new ForbiddenException();

        quote.AddLineItem(cmd.ComponentType, cmd.Description,
            cmd.Cost, cmd.MasterComponentId);

        await _uow.CommitAsync(ct);

        return Mapper.ToDto(quote);
    }
}

// ── Remove Line Item ──────────────────────────────────────────────────────────
public sealed record RemoveLineItemCommand(
    int QuoteId, int LineItemId,
    int CallerId, UserRole CallerRole)
    : ICommand<QuoteDto>;

public sealed class RemoveLineItemHandler
    : ICommandHandler<RemoveLineItemCommand, QuoteDto>
{
    private readonly IUnitOfWork _uow;

    public RemoveLineItemHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<QuoteDto> HandleAsync(
        RemoveLineItemCommand cmd, CancellationToken ct = default)
    {
        var quote = await _uow.Quotes.GetWithDetailsAsync(cmd.QuoteId, ct)
            ?? throw new NotFoundException(nameof(Quote), cmd.QuoteId);

        if (cmd.CallerRole == UserRole.SalesRep && quote.CreatedByUserId != cmd.CallerId)
            throw new ForbiddenException();

        quote.RemoveLineItem(cmd.LineItemId);
        await _uow.CommitAsync(ct);

        return Mapper.ToDto(quote);
    }
}

// ── Create Version ────────────────────────────────────────────────────────────
public sealed record CreateVersionCommand(
    int QuoteId, int CreatedByUserId, UserRole CallerRole)
    : ICommand<QuoteDto>;

public sealed class CreateVersionHandler
    : ICommandHandler<CreateVersionCommand, QuoteDto>
{
    private readonly IUnitOfWork _uow;
    private readonly IMarginResolver _margins;
    private readonly IAuditService _audit;

    public CreateVersionHandler(
        IUnitOfWork uow, IMarginResolver margins, IAuditService audit)
    {
        _uow = uow; _margins = margins; _audit = audit;
    }

    public async Task<QuoteDto> HandleAsync(
        CreateVersionCommand cmd, CancellationToken ct = default)
    {
        var original = await _uow.Quotes.GetWithDetailsAsync(cmd.QuoteId, ct)
            ?? throw new NotFoundException(nameof(Quote), cmd.QuoteId);

        if (cmd.CallerRole == UserRole.SalesRep && original.CreatedByUserId != cmd.CreatedByUserId)
            throw new ForbiddenException();

        var rootId = original.ParentQuoteId == 0 ? original.Id : original.ParentQuoteId;
        var maxVersion = await _uow.Quotes.GetMaxVersionInFamilyAsync(rootId, ct);

        var (marginPct, marginLevel) = await _margins.ResolveAsync(cmd.CreatedByUserId, ct);

        var newQuoteId = await _uow.Quotes.GenerateQuoteIdAsync(ct);
        var newQuote = Quote.Create(
            newQuoteId, original.QuoteName, original.CustomerId,
            cmd.CreatedByUserId, original.QuoteDate,
            marginPct, marginLevel, rootId, maxVersion + 1);

        await _uow.Quotes.AddAsync(newQuote, ct);
        await _uow.CommitAsync(ct);

        // Clone line items
        foreach (var li in original.LineItems)
        {
            var cloned = QuoteLineItem.Create(
                newQuote.Id, li.ComponentType,
                li.Description, li.Cost, li.MasterComponentId);
            // Add via EF directly since the Quote entity is detached from nav
            await _uow.AuditLogs.AddAsync(
                AuditLog.Create("QuoteLineItem", 0, "Cloned",
                    cmd.CreatedByUserId,
                    newValues: System.Text.Json.JsonSerializer.Serialize(
                        new { li.Description, li.Cost })), ct);
        }

        // Reload with line items
        var created = await _uow.Quotes.GetWithDetailsAsync(newQuote.Id, ct)!;

        await _audit.LogAsync("Quote", newQuote.Id, "VersionCreated",
            cmd.CreatedByUserId,
            newValues: new { newQuote.QuoteId, Version = newQuote.VersionNumber, ParentId = rootId },
            ct: ct);

        return Mapper.ToDto(created!);
    }
}

// ── Finalize Quote ────────────────────────────────────────────────────────────
public sealed record FinalizeQuoteCommand(
    int QuoteId, int CallerId, UserRole CallerRole)
    : ICommand<QuoteDto>;

public sealed class FinalizeQuoteHandler
    : ICommandHandler<FinalizeQuoteCommand, QuoteDto>
{
    private readonly IUnitOfWork _uow;
    private readonly IAuditService _audit;

    public FinalizeQuoteHandler(IUnitOfWork uow, IAuditService audit)
    {
        _uow = uow; _audit = audit;
    }

    public async Task<QuoteDto> HandleAsync(
        FinalizeQuoteCommand cmd, CancellationToken ct = default)
    {
        var quote = await _uow.Quotes.GetWithDetailsAsync(cmd.QuoteId, ct)
            ?? throw new NotFoundException(nameof(Quote), cmd.QuoteId);

        if (cmd.CallerRole == UserRole.SalesRep && quote.CreatedByUserId != cmd.CallerId)
            throw new ForbiddenException();

        // Unmark any sibling that is currently final
        var rootId = quote.ParentQuoteId == 0 ? quote.Id : quote.ParentQuoteId;
        var siblings = await _uow.Quotes.GetVersionFamilyAsync(rootId, ct);
        foreach (var s in siblings.Where(s => s.IsFinal && s.Id != quote.Id))
            s.UnmarkFinal();

        quote.MarkAsFinal();
        await _uow.CommitAsync(ct);

        await _audit.LogAsync("Quote", quote.Id, "MarkedFinal", cmd.CallerId, ct: ct);

        return Mapper.ToDto(quote);
    }
}

// ── Submit Quote ──────────────────────────────────────────────────────────────
public sealed record SubmitQuoteCommand(
    int QuoteId, int CallerId, UserRole CallerRole)
    : ICommand<QuoteDto>;

public sealed class SubmitQuoteHandler
    : ICommandHandler<SubmitQuoteCommand, QuoteDto>
{
    private readonly IUnitOfWork _uow;
    private readonly IAuditService _audit;

    public SubmitQuoteHandler(IUnitOfWork uow, IAuditService audit)
    {
        _uow = uow; _audit = audit;
    }

    public async Task<QuoteDto> HandleAsync(
        SubmitQuoteCommand cmd, CancellationToken ct = default)
    {
        var quote = await _uow.Quotes.GetWithDetailsAsync(cmd.QuoteId, ct)
            ?? throw new NotFoundException(nameof(Quote), cmd.QuoteId);

        if (cmd.CallerRole == UserRole.SalesRep && quote.CreatedByUserId != cmd.CallerId)
            throw new ForbiddenException();

        quote.Submit();   // domain validates IsFinal + line items
        await _uow.CommitAsync(ct);

        await _audit.LogAsync("Quote", quote.Id, "Submitted", cmd.CallerId, ct: ct);

        return Mapper.ToDto(quote);
    }
}

// ── Approve / Reject Quote ────────────────────────────────────────────────────
public sealed record ApproveQuoteCommand(
    int QuoteId, string Action, string? Notes,
    int ApproverId)
    : ICommand<QuoteDto>;

public sealed class ApproveQuoteHandler
    : ICommandHandler<ApproveQuoteCommand, QuoteDto>
{
    private readonly IUnitOfWork _uow;
    private readonly IAuditService _audit;

    public ApproveQuoteHandler(IUnitOfWork uow, IAuditService audit)
    {
        _uow = uow; _audit = audit;
    }

    public async Task<QuoteDto> HandleAsync(
        ApproveQuoteCommand cmd, CancellationToken ct = default)
    {
        var quote = await _uow.Quotes.GetWithDetailsAsync(cmd.QuoteId, ct)
            ?? throw new NotFoundException(nameof(Quote), cmd.QuoteId);

        switch (cmd.Action)
        {
            case "Approve":
                quote.Approve(cmd.ApproverId, cmd.Notes);
                await _audit.LogAsync("Quote", quote.Id, "Approved",
                    cmd.ApproverId, ct: ct);
                break;
            case "Reject":
                quote.Reject(cmd.ApproverId, cmd.Notes);
                await _audit.LogAsync("Quote", quote.Id, "Rejected",
                    cmd.ApproverId,
                    newValues: new { Notes = cmd.Notes }, ct: ct);
                break;
            default:
                throw new DomainException("Action must be 'Approve' or 'Reject'.");
        }

        await _uow.CommitAsync(ct);
        return Mapper.ToDto(quote);
    }
}

// ── Export Quote ──────────────────────────────────────────────────────────────
public sealed record ExportQuoteCommand(
    int QuoteId, int CallerId, UserRole CallerRole)
    : ICommand<byte[]>;

public sealed class ExportQuoteHandler
    : ICommandHandler<ExportQuoteCommand, byte[]>
{
    private readonly IUnitOfWork _uow;
    private readonly IExportService _export;

    public ExportQuoteHandler(IUnitOfWork uow, IExportService export)
    {
        _uow = uow; _export = export;
    }

    public async Task<byte[]> HandleAsync(
        ExportQuoteCommand cmd, CancellationToken ct = default)
    {
        var quote = await _uow.Quotes.GetWithDetailsAsync(cmd.QuoteId, ct)
            ?? throw new NotFoundException(nameof(Quote), cmd.QuoteId);

        if (cmd.CallerRole == UserRole.SalesRep && quote.CreatedByUserId != cmd.CallerId)
            throw new ForbiddenException();

        if (quote.Status is not (QuoteStatus.Approved or QuoteStatus.Finalized))
            throw new DomainException("Export is only available for Approved or Finalized quotes.");

        var data = new ExportQuoteData(
            quote.QuoteId, quote.VersionNumber, quote.QuoteName,
            quote.Customer.Name, quote.Customer.Address, quote.Customer.ContactNo,
            quote.QuoteDate, quote.Status.ToString(),
            quote.TotalCost, quote.MarginPercent, quote.MarginLevel.ToString(),
            quote.FinalPrice,
            quote.LineItems.Select(li =>
                new ExportLineItemData(li.ComponentType, li.Description, li.Cost))
                .ToList());

        return _export.ExportQuoteToExcel(data);
    }
}
