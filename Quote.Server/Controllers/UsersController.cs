using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuoteClean.Application.Abstractions;
using QuoteClean.Application.DTOs;
using QuoteClean.Application.Features.Users;

namespace Quote.Server.Controllers;

[Authorize(Roles = "Admin")]
[Route("api/[controller]")]
public sealed class UsersController : ApiControllerBase
{
    private readonly IQueryHandler<GetAllUsersQuery, List<UserDto>> _getAll;
    private readonly IQueryHandler<GetUserByIdQuery, UserDto> _getById;
    private readonly ICommandHandler<CreateUserCommand, UserDto> _create;
    private readonly ICommandHandler<UpdateUserCommand, UserDto> _update;
    private readonly ICommandHandler<ToggleUserActiveCommand, bool> _toggle;

    public UsersController(
        IQueryHandler<GetAllUsersQuery, List<UserDto>> getAll,
        IQueryHandler<GetUserByIdQuery, UserDto> getById,
        ICommandHandler<CreateUserCommand, UserDto> create,
        ICommandHandler<UpdateUserCommand, UserDto> update,
        ICommandHandler<ToggleUserActiveCommand, bool> toggle)
    {
        _getAll = getAll; _getById = getById;
        _create = create; _update = update; _toggle = toggle;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _getAll.HandleAsync(new GetAllUsersQuery(), ct));

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
        => Ok(await _getById.HandleAsync(new GetUserByIdQuery(id), ct));

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateUserRequest req, CancellationToken ct)
    {
        var result = await _create.HandleAsync(
            new CreateUserCommand(req.Name, req.Email, req.Password, req.Role, req.GroupId), ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(
        int id, [FromBody] UpdateUserRequest req, CancellationToken ct)
        => Ok(await _update.HandleAsync(
            new UpdateUserCommand(id, req.Name, req.Role, req.GroupId, req.IsActive), ct));

    [HttpPatch("{id}/toggle-active")]
    public async Task<IActionResult> ToggleActive(int id, CancellationToken ct)
    {
        var isActive = await _toggle.HandleAsync(
            new ToggleUserActiveCommand(id, CurrentUserId), ct);
        return Ok(new { isActive });
    }
}
