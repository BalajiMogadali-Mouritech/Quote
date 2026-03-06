using QuoteClean.Application.Abstractions;
using QuoteClean.Application.Common;
using QuoteClean.Application.DTOs;
using QuoteClean.Domain;
using QuoteClean.Domain.Entities;
using QuoteClean.Domain.Enums;
using QuoteClean.Domain.Exceptions;
using QuoteClean.Domain.Interfaces;

namespace QuoteClean.Application.Features.Users;


// ══════════════════════════════════════════════════
//  QUERIES
// ══════════════════════════════════════════════════

public sealed record GetAllUsersQuery : IQuery<List<UserDto>>;

public sealed class GetAllUsersHandler
    : IQueryHandler<GetAllUsersQuery, List<UserDto>>
{
    private readonly IUnitOfWork _uow;
    public GetAllUsersHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<List<UserDto>> HandleAsync(
        GetAllUsersQuery _, CancellationToken ct = default)
    {
        var users = await _uow.Users.GetAllAsync(ct);
        return users.Select(Mapper.ToDto).ToList();
    }
}

public sealed record GetUserByIdQuery(int Id) : IQuery<UserDto>;

public sealed class GetUserByIdHandler
    : IQueryHandler<GetUserByIdQuery, UserDto>
{
    private readonly IUnitOfWork _uow;
    public GetUserByIdHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<UserDto> HandleAsync(
        GetUserByIdQuery q, CancellationToken ct = default)
    {
        var user = await _uow.Users.GetByIdAsync(q.Id, ct)
            ?? throw new NotFoundException(nameof(User), q.Id);
        return Mapper.ToDto(user);
    }
}

// ══════════════════════════════════════════════════
//  COMMANDS
// ══════════════════════════════════════════════════

// ── Create User ───────────────────────────────────
public sealed record CreateUserCommand(
    string Name, string Email, string Password,
    string Role, string? GroupId)
    : ICommand<UserDto>;

public sealed class CreateUserHandler
    : ICommandHandler<CreateUserCommand, UserDto>
{
    private readonly IUnitOfWork _uow;
    private readonly IPasswordService _passwords;

    public CreateUserHandler(IUnitOfWork uow, IPasswordService passwords)
    {
        _uow = uow; _passwords = passwords;
    }

    public async Task<UserDto> HandleAsync(
        CreateUserCommand cmd, CancellationToken ct = default)
    {
        if (await _uow.Users.EmailExistsAsync(cmd.Email, null, ct))
            throw new ConflictException("Email is already in use.");

        if (!Enum.TryParse<UserRole>(cmd.Role, out var role))
            throw new DomainException($"Invalid role '{cmd.Role}'.");

        var user = User.Create(
            cmd.Name, cmd.Email,
            _passwords.Hash(cmd.Password),
            role, cmd.GroupId);

        await _uow.Users.AddAsync(user, ct);
        await _uow.CommitAsync(ct);

        return Mapper.ToDto(user);
    }
}

// ── Update User ───────────────────────────────────
public sealed record UpdateUserCommand(
    int Id, string Name, string? Role,
    string? GroupId, bool IsActive)
    : ICommand<UserDto>;

public sealed class UpdateUserHandler
    : ICommandHandler<UpdateUserCommand, UserDto>
{
    private readonly IUnitOfWork _uow;

    public UpdateUserHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<UserDto> HandleAsync(
        UpdateUserCommand cmd, CancellationToken ct = default)
    {
        var user = await _uow.Users.GetByIdAsync(cmd.Id, ct)
            ?? throw new NotFoundException(nameof(User), cmd.Id);

        UserRole? role = cmd.Role is not null
            ? Enum.TryParse<UserRole>(cmd.Role, out var r)
                ? r : throw new DomainException($"Invalid role '{cmd.Role}'.")
            : null;

        user.Update(cmd.Name, role, cmd.GroupId, cmd.IsActive);
        await _uow.CommitAsync(ct);

        return Mapper.ToDto(user);
    }
}

// ── Toggle Active ─────────────────────────────────
public sealed record ToggleUserActiveCommand(int Id, int RequestedByUserId)
    : ICommand<bool>;

public sealed class ToggleUserActiveHandler
    : ICommandHandler<ToggleUserActiveCommand, bool>
{
    private readonly IUnitOfWork _uow;

    public ToggleUserActiveHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<bool> HandleAsync(
        ToggleUserActiveCommand cmd, CancellationToken ct = default)
    {
        if (cmd.Id == cmd.RequestedByUserId)
            throw new DomainException("Cannot deactivate your own account.");

        var user = await _uow.Users.GetByIdAsync(cmd.Id, ct)
            ?? throw new NotFoundException(nameof(User), cmd.Id);

        user.ToggleActive();
        await _uow.CommitAsync(ct);

        return user.IsActive;
    }
}
