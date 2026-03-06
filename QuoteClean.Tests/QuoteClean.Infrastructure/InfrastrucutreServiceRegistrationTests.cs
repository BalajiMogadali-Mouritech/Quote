// =============================================================================
//  InfrastructureServiceRegistration – Unit Tests
//  Framework : NUnit 4  +  NSubstitute 5
//
//  Strategy
//  ─────────
//  DI-registration classes have two things worth testing:
//    1. Every expected service is registered (correct interface → implementation).
//    2. Each registration has the correct lifetime (Scoped / Singleton / Transient).
//    3. JWT TokenValidationParameters are wired from IConfiguration correctly.
//    4. The method is fluent — it returns the same IServiceCollection it received.
//
//  We build a real ServiceCollection (no mocks needed for the container itself)
//  and supply a fake IConfiguration via ConfigurationBuilder so we can assert on
//  the JWT settings without spinning up a real host.
// =============================================================================

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NSubstitute;
using NUnit.Framework;
using Quote.Infrastructure;
using QuoteClean.Application.Abstractions;
using QuoteClean.Domain.Interfaces;
using QuoteClean.Infrastructure.Persistence;
using System.Security.Claims;

namespace QuoteClean.Infrastructure.Tests;

[TestFixture]
internal sealed class InfrastructureServiceRegistrationTests
{
    // ── Shared test fixtures ──────────────────────────────────────────────────

    private IServiceCollection _services = null!;
    private IConfiguration _config = null!;

    private const string JwtKey = "super-secret-key-for-unit-tests-32chars!!";
    private const string JwtIssuer = "TestIssuer";
    private const string JwtAudience = "TestAudience";

    [SetUp]
    public void SetUp()
    {
        _services = new ServiceCollection();

        // Minimal config entries expected by AddInfrastructure
        _config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "DataSource=:memory:",
                ["Jwt:Key"] = JwtKey,
                ["Jwt:Issuer"] = JwtIssuer,
                ["Jwt:Audience"] = JwtAudience,
                ["Jwt:ExpiryMinutes"] = "60",
            })
            .Build();

        // AddInfrastructure calls AddAuthentication which requires a logging
        // infrastructure.  Registering the bare minimum keeps tests self-contained.
        _services.AddLogging();

        _services.AddInfrastructure(_config);
    }

    // =========================================================================
    //  1. Fluent return value
    // =========================================================================

    [Test]
    public void AddInfrastructure_ReturnsSameServiceCollectionInstance()
    {
        var fresh = new ServiceCollection();
        fresh.AddLogging();
        var returned = fresh.AddInfrastructure(_config);

        Assert.That(returned, Is.SameAs(fresh));
    }

    // =========================================================================
    //  2. Service registrations – interface → implementation
    // =========================================================================

    [Test]
    public void AppDbContext_IsRegistered()
        => Assert.That(IsRegistered<AppDbContext>(), Is.True);

    [Test]
    public void IUnitOfWork_IsRegistered()
        => Assert.That(IsRegistered<IUnitOfWork>(), Is.True);

    [Test]
    public void IJwtService_IsRegistered()
        => Assert.That(IsRegistered<IJwtService>(), Is.True);

    [Test]
    public void IPasswordService_IsRegistered()
        => Assert.That(IsRegistered<IPasswordService>(), Is.True);

    [Test]
    public void IAuditService_IsRegistered()
        => Assert.That(IsRegistered<IAuditService>(), Is.True);

    [Test]
    public void IExportService_IsRegistered()
        => Assert.That(IsRegistered<IExportService>(), Is.True);

    [Test]
    public void ICurrentUserService_IsRegistered()
        => Assert.That(IsRegistered<ICurrentUserService>(), Is.True);

    [Test]
    public void IHttpContextAccessor_IsRegistered()
        => Assert.That(IsRegistered<IHttpContextAccessor>(), Is.True);

    // =========================================================================
    //  3. Service lifetimes
    // =========================================================================

    [Test]
    public void AppDbContext_IsRegisteredAsScoped()
        => Assert.That(LifetimeOf<AppDbContext>(), Is.EqualTo(ServiceLifetime.Scoped));

    [Test]
    public void IUnitOfWork_IsRegisteredAsScoped()
        => Assert.That(LifetimeOf<IUnitOfWork>(), Is.EqualTo(ServiceLifetime.Scoped));

    [Test]
    public void IJwtService_IsRegisteredAsScoped()
        => Assert.That(LifetimeOf<IJwtService>(), Is.EqualTo(ServiceLifetime.Scoped));

    [Test]
    public void IPasswordService_IsRegisteredAsScoped()
        => Assert.That(LifetimeOf<IPasswordService>(), Is.EqualTo(ServiceLifetime.Scoped));

    [Test]
    public void IAuditService_IsRegisteredAsScoped()
        => Assert.That(LifetimeOf<IAuditService>(), Is.EqualTo(ServiceLifetime.Scoped));

    [Test]
    public void IExportService_IsRegisteredAsScoped()
        => Assert.That(LifetimeOf<IExportService>(), Is.EqualTo(ServiceLifetime.Scoped));

    [Test]
    public void ICurrentUserService_IsRegisteredAsScoped()
        => Assert.That(LifetimeOf<ICurrentUserService>(), Is.EqualTo(ServiceLifetime.Scoped));

    // =========================================================================
    //  4. JWT TokenValidationParameters are read from IConfiguration
    // =========================================================================

    // Helper: resolves JwtBearerOptions from the built container
    private JwtBearerOptions JwtOptions()
    {
        var sp = _services.BuildServiceProvider();
        return sp.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
                 .Get(JwtBearerDefaults.AuthenticationScheme);
    }

    [Test]
    public void Jwt_ValidateIssuer_IsTrue()
        => Assert.That(JwtOptions().TokenValidationParameters.ValidateIssuer, Is.True);

    [Test]
    public void Jwt_ValidateAudience_IsTrue()
        => Assert.That(JwtOptions().TokenValidationParameters.ValidateAudience, Is.True);

    [Test]
    public void Jwt_ValidateLifetime_IsTrue()
        => Assert.That(JwtOptions().TokenValidationParameters.ValidateLifetime, Is.True);

    [Test]
    public void Jwt_ValidateIssuerSigningKey_IsTrue()
        => Assert.That(JwtOptions().TokenValidationParameters.ValidateIssuerSigningKey, Is.True);

    [Test]
    public void Jwt_ValidIssuer_MatchesConfiguration()
        => Assert.That(JwtOptions().TokenValidationParameters.ValidIssuer, Is.EqualTo(JwtIssuer));

    [Test]
    public void Jwt_ValidAudience_MatchesConfiguration()
        => Assert.That(JwtOptions().TokenValidationParameters.ValidAudience, Is.EqualTo(JwtAudience));

    [Test]
    public void Jwt_ClockSkew_IsZero()
        => Assert.That(JwtOptions().TokenValidationParameters.ClockSkew, Is.EqualTo(TimeSpan.Zero));

    [Test]
    public void Jwt_RoleClaimType_IsClaimsIdentityRoleClaimType()
        => Assert.That(JwtOptions().TokenValidationParameters.RoleClaimType,
            Is.EqualTo(ClaimTypes.Role));

    [Test]
    public void Jwt_NameClaimType_IsClaimsIdentityNameClaimType()
        => Assert.That(JwtOptions().TokenValidationParameters.NameClaimType,
            Is.EqualTo(ClaimTypes.Name));

    [Test]
    public void Jwt_IssuerSigningKey_IsNotNull()
        => Assert.That(JwtOptions().TokenValidationParameters.IssuerSigningKey, Is.Not.Null);

    // =========================================================================
    //  5. Authentication / Authorization middleware is registered
    // =========================================================================

    [Test]
    public void AuthenticationServices_AreRegistered()
        => Assert.That(IsRegistered<IAuthenticationService>(), Is.True);

    [Test]
    public void JwtBearerOptions_AreResolvable_WithoutThrowing()
    {
        var sp = _services.BuildServiceProvider();
        Assert.DoesNotThrow(() =>
            sp.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>());
    }

  

    // =========================================================================
    //  6. Idempotency — calling AddInfrastructure twice does not throw
    // =========================================================================

    [Test]
    public void AddInfrastructure_CalledTwice_DoesNotThrow()
    {
        Assert.DoesNotThrow(() => _services.AddInfrastructure(_config));
    }

 
  

    // =========================================================================
    //  Helpers
    // =========================================================================

    private bool IsRegistered<TService>()
        => _services.Any(sd => sd.ServiceType == typeof(TService));

    private ServiceLifetime LifetimeOf<TService>()
        => _services.First(sd => sd.ServiceType == typeof(TService)).Lifetime;
}