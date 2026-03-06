using Microsoft.AspNetCore.Mvc;
using QuoteClean.Application.Abstractions;
using QuoteClean.Application.DTOs;
using QuoteClean.Application.Features.Auth.Commands;

namespace Quote.Server.Controllers;

public sealed class AuthController : ApiControllerBase
{
    private readonly ICommandHandler<LoginCommand, LoginResponse> _login;

    public AuthController(ICommandHandler<LoginCommand, LoginResponse> login)
        => _login = login;

    /// <summary>POST /api/auth/login</summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest req, CancellationToken ct)
    {
        var result = await _login.HandleAsync(
            new LoginCommand(req.Email, req.Password), ct);
        return Ok(result);
    }
}
