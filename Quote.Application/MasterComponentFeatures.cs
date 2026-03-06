using QuoteClean.Application.Abstractions;
using QuoteClean.Application.Common;
using QuoteClean.Application.DTOs;
using QuoteClean.Domain;
using QuoteClean.Domain.Entities;
using QuoteClean.Domain.Exceptions;
using QuoteClean.Domain.Interfaces;

namespace QuoteClean.Application.Features.MasterComponents;


// ── Get all ───────────────────────────────────────────────────────────────────
public sealed record GetMasterComponentsQuery : IQuery<List<MasterComponentDto>>;

public sealed class GetMasterComponentsHandler
    : IQueryHandler<GetMasterComponentsQuery, List<MasterComponentDto>>
{
    private readonly IUnitOfWork _uow;
    public GetMasterComponentsHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<List<MasterComponentDto>> HandleAsync(
        GetMasterComponentsQuery _, CancellationToken ct = default)
    {
        var list = await _uow.MasterComponents.GetActiveAsync(ct);
        return list.Select(Mapper.ToDto).ToList();
    }
}

// ── Create ────────────────────────────────────────────────────────────────────
public sealed record CreateMasterComponentCommand(
    string ComponentType, string Name,
    string Description, decimal DefaultCost,
    int CreatedByUserId)
    : ICommand<MasterComponentDto>;

public sealed class CreateMasterComponentHandler
    : ICommandHandler<CreateMasterComponentCommand, MasterComponentDto>
{
    private readonly IUnitOfWork _uow;
    private readonly IAuditService _audit;

    public CreateMasterComponentHandler(IUnitOfWork uow, IAuditService audit)
    {
        _uow = uow; _audit = audit;
    }

    public async Task<MasterComponentDto> HandleAsync(
        CreateMasterComponentCommand cmd, CancellationToken ct = default)
    {
        var mc = MasterComponent.Create(
            cmd.ComponentType, cmd.Name,
            cmd.Description, cmd.DefaultCost, cmd.CreatedByUserId);

        await _uow.MasterComponents.AddAsync(mc, ct);
        await _uow.CommitAsync(ct);

        await _audit.LogAsync("MasterComponent", mc.Id, "Created",
            cmd.CreatedByUserId,
            newValues: new { mc.ComponentType, mc.Name, mc.DefaultCost }, ct: ct);

        return Mapper.ToDto(mc);
    }
}

// ── Update ────────────────────────────────────────────────────────────────────
public sealed record UpdateMasterComponentCommand(
    int Id, string Name, string Description,
    decimal DefaultCost, bool IsActive,
    int UpdatedByUserId)
    : ICommand<MasterComponentDto>;

public sealed class UpdateMasterComponentHandler
    : ICommandHandler<UpdateMasterComponentCommand, MasterComponentDto>
{
    private readonly IUnitOfWork _uow;
    private readonly IAuditService _audit;

    public UpdateMasterComponentHandler(IUnitOfWork uow, IAuditService audit)
    {
        _uow = uow; _audit = audit;
    }

    public async Task<MasterComponentDto> HandleAsync(
        UpdateMasterComponentCommand cmd, CancellationToken ct = default)
    {
        var mc = await _uow.MasterComponents.GetByIdAsync(cmd.Id, ct)
            ?? throw new NotFoundException(nameof(MasterComponent), cmd.Id);

        var old = new { mc.Name, mc.Description, mc.DefaultCost, mc.IsActive };

        mc.Update(cmd.Name, cmd.Description,
            cmd.DefaultCost, cmd.IsActive, cmd.UpdatedByUserId);

        await _uow.CommitAsync(ct);

        await _audit.LogAsync("MasterComponent", mc.Id, "Updated",
            cmd.UpdatedByUserId, oldValues: old,
            newValues: new { mc.Name, mc.Description, mc.DefaultCost, mc.IsActive }, ct: ct);

        return Mapper.ToDto(mc);
    }
}


