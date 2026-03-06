using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using QuoteClean.Domain.Enums;


namespace Quote.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public abstract class ApiControllerBase : ControllerBase
{
    protected int CurrentUserId =>
        int.TryParse(User.FindFirstValue("userId"), out var id) ? id : 0;

    // ClaimTypes.Role is the long-form URI. JwtService writes it using ClaimTypes.Role,
    // DefaultInboundClaimTypeMap is cleared so it is NOT remapped, and
    // TokenValidationParameters.RoleClaimType = ClaimTypes.Role tells ASP.NET Core
    // to map it into the ClaimsPrincipal correctly — so [Authorize(Roles="Admin")]
    // and User.IsInRole("Admin") both work correctly.
    protected UserRole CurrentRole =>
        Enum.TryParse<UserRole>(User.FindFirstValue(ClaimTypes.Role), out var r)
            ? r : UserRole.SalesRep;
}
