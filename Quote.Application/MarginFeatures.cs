using QuoteClean.Application.Abstractions;
using QuoteClean.Application.Common;
using QuoteClean.Application.DTOs;
using QuoteClean.Domain;
using QuoteClean.Domain.Entities;
using QuoteClean.Domain.Enums;
using QuoteClean.Domain.Exceptions;
using QuoteClean.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuoteClean.Application.Features.Margins;
// ── Get all ───────────────────────────────────────────────────────────────────
public sealed record GetAllMarginsQuery : IQuery<List<MarginConfigDto>>;

public sealed class GetAllMarginsHandler
    : IQueryHandler<GetAllMarginsQuery, List<MarginConfigDto>>
{
    private readonly IUnitOfWork _uow;
    public GetAllMarginsHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<List<MarginConfigDto>> HandleAsync(
        GetAllMarginsQuery _, CancellationToken ct = default)
    {
        var list = await _uow.MarginConfigs.GetAllAsync(ct);
        return list.Select(Mapper.ToDto).ToList();
    }
}

// ── Upsert ────────────────────────────────────────────────────────────────────
public sealed record UpsertMarginCommand(
    string Level, string? GroupId, int? UserId, decimal MarginPercent)
    : ICommand<MarginConfigDto>;

public sealed class UpsertMarginHandler
    : ICommandHandler<UpsertMarginCommand, MarginConfigDto>
{
    private readonly IUnitOfWork _uow;
    public UpsertMarginHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<MarginConfigDto> HandleAsync(
        UpsertMarginCommand cmd, CancellationToken ct = default)
    {
        if (!Enum.TryParse<MarginLevel>(cmd.Level, out var level))
            throw new DomainException($"Invalid margin level '{cmd.Level}'.");

        if (cmd.MarginPercent < 0 || cmd.MarginPercent >= 100)
            throw new DomainException("Margin must be between 0% and 99.99%.");

        MarginConfig? existing = level switch
        {
            MarginLevel.Global => await _uow.MarginConfigs.GetGlobalAsync(ct),
            MarginLevel.Group => string.IsNullOrWhiteSpace(cmd.GroupId)
                ? throw new DomainException("GroupId required for Group level.")
                : await _uow.MarginConfigs.GetByGroupAsync(cmd.GroupId, ct),
            MarginLevel.Individual => cmd.UserId is null
                ? throw new DomainException("UserId required for Individual level.")
                : await _uow.MarginConfigs.GetByUserIdAsync(cmd.UserId.Value, ct),
            _ => throw new DomainException($"Unsupported level '{cmd.Level}'.")
        };

        if (existing is null)
        {
            existing = MarginConfig.Create(level, cmd.MarginPercent, cmd.GroupId, cmd.UserId);
            await _uow.MarginConfigs.AddAsync(existing, ct);
        }
        else
        {
            existing.UpdatePercent(cmd.MarginPercent);
        }

        await _uow.CommitAsync(ct);
        return Mapper.ToDto(existing);
    }
}

// ── Delete ────────────────────────────────────────────────────────────────────
public sealed record DeleteMarginCommand(int Id) : ICommand;

public sealed class DeleteMarginHandler
    : ICommandHandler<DeleteMarginCommand>
{
    private readonly IUnitOfWork _uow;
    public DeleteMarginHandler(IUnitOfWork uow) => _uow = uow;

    public async Task HandleAsync(DeleteMarginCommand cmd, CancellationToken ct = default)
    {
        var config = await _uow.MarginConfigs.GetByIdAsync(cmd.Id, ct)
            ?? throw new NotFoundException(nameof(MarginConfig), cmd.Id);

        _uow.MarginConfigs.Remove(config);
        await _uow.CommitAsync(ct);
    }
}

