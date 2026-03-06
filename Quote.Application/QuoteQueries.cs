using QuoteClean.Application.Abstractions;
using QuoteClean.Application.Common;
using QuoteClean.Application.DTOs;
using QuoteClean.Domain;
using QuoteClean.Domain.Entities;
using QuoteClean.Domain.Enums;
using QuoteClean.Domain.Exceptions;
using QuoteClean.Domain.Interfaces;

namespace QuoteClean.Application.Features.Quotes.Queries;

// ── Get all quotes ────────────────────────────────────────────────────────────
public sealed record GetAllQuotesQuery(
    int? ForUserId,      // null = return all (Admin/Manager), set = filter by owner (SalesRep)
    UserRole CallerRole)
    : IQuery<List<QuoteSummaryDto>>;

public sealed class GetAllQuotesHandler
    : IQueryHandler<GetAllQuotesQuery, List<QuoteSummaryDto>>
{
    private readonly IUnitOfWork _uow;
    public GetAllQuotesHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<List<QuoteSummaryDto>> HandleAsync(
        GetAllQuotesQuery q, CancellationToken ct = default)
    {
        // SalesRep can only see their own; Admin/Manager see all
        var userId = q.CallerRole == UserRole.SalesRep ? q.ForUserId : null;
        var quotes = await _uow.Quotes.GetAllWithDetailsAsync(userId, ct);
        return quotes.Select(Mapper.ToSummaryDto).ToList();
    }
}

// ── Get single quote ──────────────────────────────────────────────────────────
public sealed record GetQuoteByIdQuery(
    int Id, int CallerId, UserRole CallerRole)
    : IQuery<QuoteDto>;

public sealed class GetQuoteByIdHandler
    : IQueryHandler<GetQuoteByIdQuery, QuoteDto>
{
    private readonly IUnitOfWork _uow;
    public GetQuoteByIdHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<QuoteDto> HandleAsync(
        GetQuoteByIdQuery q, CancellationToken ct = default)
    {
        var quote = await _uow.Quotes.GetWithDetailsAsync(q.Id, ct)
            ?? throw new NotFoundException(nameof(Quote), q.Id);

        if (q.CallerRole == UserRole.SalesRep && quote.CreatedByUserId != q.CallerId)
            throw new ForbiddenException();

        return Mapper.ToDto(quote);
    }
}

// ── Get version comparison ────────────────────────────────────────────────────
public sealed record GetVersionsQuery(int QuoteId) : IQuery<VersionCompareDto>;

public sealed class GetVersionsHandler
    : IQueryHandler<GetVersionsQuery, VersionCompareDto>
{
    private readonly IUnitOfWork _uow;
    public GetVersionsHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<VersionCompareDto> HandleAsync(
        GetVersionsQuery q, CancellationToken ct = default)
    {
        var quote = await _uow.Quotes.GetByIdAsync(q.QuoteId, ct)
            ?? throw new NotFoundException(nameof(Quote), q.QuoteId);

        var rootId = quote.ParentQuoteId == 0 ? quote.Id : quote.ParentQuoteId;
        var versions = await _uow.Quotes.GetVersionFamilyAsync(rootId, ct);

        var summaries = versions
            .OrderBy(v => v.VersionNumber)
            .Select(Mapper.ToVersionDto)
            .ToList();

        return new VersionCompareDto(summaries);
    }
}

// ── Get margin info for a quote ───────────────────────────────────────────────
public sealed record GetQuoteMarginQuery(int QuoteId) : IQuery<MarginInfoDto>;

public sealed class GetQuoteMarginHandler
    : IQueryHandler<GetQuoteMarginQuery, MarginInfoDto>
{
    private readonly IUnitOfWork _uow;
    public GetQuoteMarginHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<MarginInfoDto> HandleAsync(
        GetQuoteMarginQuery q, CancellationToken ct = default)
    {
        var quote = await _uow.Quotes.GetByIdAsync(q.QuoteId, ct)
            ?? throw new NotFoundException(nameof(Quote), q.QuoteId);

        return new MarginInfoDto(
            quote.MarginPercent,
            quote.MarginLevel.ToString(),
            quote.FinalPrice);
    }
}