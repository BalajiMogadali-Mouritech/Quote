using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NUnit.Framework;
using QuoteClean.Domain.Enums;
using Quote.Server.Controllers;

namespace QuoteClean.Server.API.Tests.Controllers;

[TestFixture]
public sealed class ApiControllerBaseTests
{
    // ── Concrete subclass ─────────────────────────────────────────────────────
    // ApiControllerBase is abstract; we instantiate via a minimal sealed subclass
    // so we can test the two protected properties in isolation.
    private sealed class TestController : ApiControllerBase
    {
        public int ExposedUserId => CurrentUserId;
        public UserRole ExposedRole => CurrentRole;
    }

    // ── Helper ────────────────────────────────────────────────────────────────
    private static TestController BuildController(
        string? userIdClaimValue,
        string? roleClaimValue)
    {
        var claims = new List<Claim>();

        if (userIdClaimValue is not null)
            claims.Add(new Claim("userId", userIdClaimValue));

        if (roleClaimValue is not null)
            claims.Add(new Claim(ClaimTypes.Role, roleClaimValue));

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));

        return new TestController
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = principal }
            }
        };
    }

    // ══════════════════════════════════════════════
    // CurrentUserId
    // ══════════════════════════════════════════════

    [Test]
    public void CurrentUserId_ValidIntegerClaim_ReturnsCorrectId()
    {
        var controller = BuildController(userIdClaimValue: "42", roleClaimValue: null);

        Assert.That(controller.ExposedUserId, Is.EqualTo(42));
    }

    [TestCase("1")]
    [TestCase("100")]
    [TestCase("99999")]
    public void CurrentUserId_VariousValidIds_ReturnsParsedValue(string value)
    {
        var controller = BuildController(userIdClaimValue: value, roleClaimValue: null);

        Assert.That(controller.ExposedUserId, Is.EqualTo(int.Parse(value)));
    }

    [Test]
    public void CurrentUserId_ClaimNotPresent_ReturnsZero()
    {
        var controller = BuildController(userIdClaimValue: null, roleClaimValue: null);

        Assert.That(controller.ExposedUserId, Is.EqualTo(0));
    }

    [Test]
    public void CurrentUserId_ClaimIsNonNumericString_ReturnsZero()
    {
        var controller = BuildController(userIdClaimValue: "not-a-number", roleClaimValue: null);

        Assert.That(controller.ExposedUserId, Is.EqualTo(0));
    }

    [Test]
    public void CurrentUserId_ClaimIsEmpty_ReturnsZero()
    {
        var controller = BuildController(userIdClaimValue: "", roleClaimValue: null);

        Assert.That(controller.ExposedUserId, Is.EqualTo(0));
    }

    [Test]
    public void CurrentUserId_ClaimIsWhitespace_ReturnsZero()
    {
        var controller = BuildController(userIdClaimValue: "   ", roleClaimValue: null);

        Assert.That(controller.ExposedUserId, Is.EqualTo(0));
    }

    [Test]
    public void CurrentUserId_ClaimIsDecimal_ReturnsZero()
    {
        // Decimals are not parseable to int
        var controller = BuildController(userIdClaimValue: "42.5", roleClaimValue: null);

        Assert.That(controller.ExposedUserId, Is.EqualTo(0));
    }

    [Test]
    public void CurrentUserId_ClaimIsNegativeNumber_ReturnsParsedNegativeValue()
    {
        // TryParse succeeds for negative ints; downstream logic decides if valid
        var controller = BuildController(userIdClaimValue: "-1", roleClaimValue: null);

        Assert.That(controller.ExposedUserId, Is.EqualTo(-1));
    }

    [Test]
    public void CurrentUserId_ClaimIsIntMaxValue_ReturnsParsedValue()
    {
        var controller = BuildController(
            userIdClaimValue: int.MaxValue.ToString(), roleClaimValue: null);

        Assert.That(controller.ExposedUserId, Is.EqualTo(int.MaxValue));
    }

    [Test]
    public void CurrentUserId_ClaimIsOverflowValue_ReturnsZero()
    {
        // long.MaxValue exceeds int range → TryParse fails → 0
        var controller = BuildController(
            userIdClaimValue: long.MaxValue.ToString(), roleClaimValue: null);

        Assert.That(controller.ExposedUserId, Is.EqualTo(0));
    }

    [Test]
    public void CurrentUserId_UnauthenticatedUser_ReturnsZero()
    {
        // No ClaimsIdentity at all
        var controller = new TestController
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal()
                }
            }
        };

        Assert.That(controller.ExposedUserId, Is.EqualTo(0));
    }

    // ══════════════════════════════════════════════
    // CurrentRole
    // ══════════════════════════════════════════════

    [Test]
    public void CurrentRole_AdminClaim_ReturnsAdmin()
    {
        var controller = BuildController(userIdClaimValue: null, roleClaimValue: "Admin");

        Assert.That(controller.ExposedRole, Is.EqualTo(UserRole.Admin));
    }

    [Test]
    public void CurrentRole_SalesManagerClaim_ReturnsSalesManager()
    {
        var controller = BuildController(userIdClaimValue: null, roleClaimValue: "SalesManager");

        Assert.That(controller.ExposedRole, Is.EqualTo(UserRole.SalesManager));
    }

    [Test]
    public void CurrentRole_SalesRepClaim_ReturnsSalesRep()
    {
        var controller = BuildController(userIdClaimValue: null, roleClaimValue: "SalesRep");

        Assert.That(controller.ExposedRole, Is.EqualTo(UserRole.SalesRep));
    }

    [Test]
    public void CurrentRole_ClaimNotPresent_DefaultsToSalesRep()
    {
        var controller = BuildController(userIdClaimValue: null, roleClaimValue: null);

        Assert.That(controller.ExposedRole, Is.EqualTo(UserRole.SalesRep));
    }

    [Test]
    public void CurrentRole_UnrecognisedRoleString_DefaultsToSalesRep()
    {
        var controller = BuildController(userIdClaimValue: null, roleClaimValue: "UnknownRole");

        Assert.That(controller.ExposedRole, Is.EqualTo(UserRole.SalesRep));
    }

    [Test]
    public void CurrentRole_EmptyRoleClaim_DefaultsToSalesRep()
    {
        var controller = BuildController(userIdClaimValue: null, roleClaimValue: "");

        Assert.That(controller.ExposedRole, Is.EqualTo(UserRole.SalesRep));
    }

    [Test]
    public void CurrentRole_RoleClaimIsCaseSensitive_UnrecognisedCaseDefaultsToSalesRep()
    {
        // Enum.TryParse is case-sensitive by default; "admin" != "Admin"
        var controller = BuildController(userIdClaimValue: null, roleClaimValue: "admin");

        Assert.That(controller.ExposedRole, Is.EqualTo(UserRole.SalesRep));
    }

    [Test]
    public void CurrentRole_UnauthenticatedUser_DefaultsToSalesRep()
    {
        var controller = new TestController
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal()
                }
            }
        };

        Assert.That(controller.ExposedRole, Is.EqualTo(UserRole.SalesRep));
    }

    // ══════════════════════════════════════════════
    // Both properties together
    // ══════════════════════════════════════════════

    [Test]
    public void BothProperties_AuthenticatedAdminUser_ReturnCorrectValues()
    {
        var controller = BuildController(userIdClaimValue: "7", roleClaimValue: "Admin");

        Assert.Multiple(() =>
        {
            Assert.That(controller.ExposedUserId, Is.EqualTo(7));
            Assert.That(controller.ExposedRole, Is.EqualTo(UserRole.Admin));
        });
    }

    [Test]
    public void BothProperties_AuthenticatedSalesManagerUser_ReturnCorrectValues()
    {
        var controller = BuildController(userIdClaimValue: "15", roleClaimValue: "SalesManager");

        Assert.Multiple(() =>
        {
            Assert.That(controller.ExposedUserId, Is.EqualTo(15));
            Assert.That(controller.ExposedRole, Is.EqualTo(UserRole.SalesManager));
        });
    }

    [Test]
    public void BothProperties_MissingBothClaims_ReturnDefaults()
    {
        var controller = BuildController(userIdClaimValue: null, roleClaimValue: null);

        Assert.Multiple(() =>
        {
            Assert.That(controller.ExposedUserId, Is.EqualTo(0));
            Assert.That(controller.ExposedRole, Is.EqualTo(UserRole.SalesRep));
        });
    }

    [Test]
    public void BothProperties_InvalidUserIdValidRole_ReturnsZeroAndRole()
    {
        var controller = BuildController(userIdClaimValue: "bad", roleClaimValue: "Admin");

        Assert.Multiple(() =>
        {
            Assert.That(controller.ExposedUserId, Is.EqualTo(0));
            Assert.That(controller.ExposedRole, Is.EqualTo(UserRole.Admin));
        });
    }
}