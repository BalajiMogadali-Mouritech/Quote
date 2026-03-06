using QuoteClean.Application.Abstractions;
using QuoteClean.Application.DTOs;
using QuoteClean.Domain;
using QuoteClean.Domain.Exceptions;
using QuoteClean.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuoteClean.Application.Features.Auth.Commands
{
    // ── Command ───────────────────────────────────────────────────────────────────
    public sealed record LoginCommand(string Email, string Password)
        : ICommand<LoginResponse>;

    // ── Handler ───────────────────────────────────────────────────────────────────
    public sealed class LoginCommandHandler
        : ICommandHandler<LoginCommand, LoginResponse>
    {
        private readonly IUnitOfWork _uow;
        private readonly IPasswordService _passwords;
        private readonly IJwtService _jwt;

        public LoginCommandHandler(
            IUnitOfWork uow, IPasswordService passwords, IJwtService jwt)
        {
            _uow = uow; _passwords = passwords; _jwt = jwt;
        }

        public async Task<LoginResponse> HandleAsync(
            LoginCommand cmd, CancellationToken ct = default)
        {
            var user = await _uow.Users.GetByEmailAsync(cmd.Email, ct)
                ?? throw new DomainException("Invalid email or password.");

            if (!_passwords.Verify(cmd.Password, user.PasswordHash))
                throw new DomainException("Invalid email or password.");

            if (!user.IsActive)
                throw new DomainException("Account is deactivated. Contact your admin.");

            var (token, expiresAt) = _jwt.GenerateToken(
                user.Id, user.Email, user.Name,
                user.Role.ToString(), user.GroupId);

            return new LoginResponse(
                token, user.Name, user.Email,
                user.Role.ToString(), user.Id, expiresAt);
        }
    }
}
