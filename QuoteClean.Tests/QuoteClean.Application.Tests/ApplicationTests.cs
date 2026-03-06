using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;
using QuoteClean.Application.Abstractions;
using QuoteClean.Application.DTOs;
using QuoteClean.Application.Features.Auth.Commands;
using Quote.Server.Controllers;

namespace QuoteClean.Application.Tests;

[TestFixture]
public sealed class ApplicationTests
{
    private ICommandHandler<LoginCommand, LoginResponse> _loginHandler;
    private AuthController _sut;

    // ──────────────────────────────────────────────
    // Shared test data
    // ──────────────────────────────────────────────
    private const string ValidEmail    = "user@example.com";
    private const string ValidPassword = "P@ssw0rd!";

    private static readonly LoginResponse StubResponse = new(
        Token:     "eyJhbGciOiJIUzI1NiJ9.test",
        Name:      "John Doe",
        Email:     ValidEmail,
        Role:      "Salesperson",
        UserId:    42,
        ExpiresAt: new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc));

    [SetUp]
    public void SetUp()
    {
        _loginHandler = Substitute.For<ICommandHandler<LoginCommand, LoginResponse>>();
        _sut          = new AuthController(_loginHandler);
    }

    // ──────────────────────────────────────────────
    // Constructor
    // ──────────────────────────────────────────────

    [Test]
    public void Constructor_WithValidHandler_DoesNotThrow()
    {
        Assert.DoesNotThrow(() => new AuthController(_loginHandler));
    }

    // ──────────────────────────────────────────────
    // Happy path
    // ──────────────────────────────────────────────

    [Test]
    public async Task Login_ValidCredentials_ReturnsOkObjectResult()
    {
        // Arrange
        var request = new LoginRequest(ValidEmail, ValidPassword);

        _loginHandler
            .HandleAsync(Arg.Any<LoginCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubResponse);

        // Act
        var result = await _sut.Login(request, CancellationToken.None);

        // Assert
        Assert.That(result, Is.InstanceOf<OkObjectResult>());
    }

    [Test]
    public async Task Login_ValidCredentials_Returns200StatusCode()
    {
        // Arrange
        var request = new LoginRequest(ValidEmail, ValidPassword);

        _loginHandler
            .HandleAsync(Arg.Any<LoginCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubResponse);

        // Act
        var ok = (OkObjectResult)await _sut.Login(request, CancellationToken.None);

        // Assert
        Assert.That(ok.StatusCode, Is.EqualTo(200));
    }

    [Test]
    public async Task Login_ValidCredentials_ReturnsSameLoginResponseFromHandler()
    {
        // Arrange
        var request = new LoginRequest(ValidEmail, ValidPassword);

        _loginHandler
            .HandleAsync(Arg.Any<LoginCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubResponse);

        // Act
        var ok = (OkObjectResult)await _sut.Login(request, CancellationToken.None);

        // Assert
        Assert.That(ok.Value, Is.EqualTo(StubResponse));
    }

    [Test]
    public async Task Login_ValidCredentials_ResponseContainsExpectedToken()
    {
        // Arrange
        var request = new LoginRequest(ValidEmail, ValidPassword);

        _loginHandler
            .HandleAsync(Arg.Any<LoginCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubResponse);

        // Act
        var ok       = (OkObjectResult)await _sut.Login(request, CancellationToken.None);
        var response = (LoginResponse)ok.Value!;

        // Assert
        Assert.That(response.Token, Is.EqualTo(StubResponse.Token));
    }

    [Test]
    public async Task Login_ValidCredentials_ResponseContainsExpectedUserId()
    {
        // Arrange
        var request = new LoginRequest(ValidEmail, ValidPassword);

        _loginHandler
            .HandleAsync(Arg.Any<LoginCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubResponse);

        // Act
        var ok       = (OkObjectResult)await _sut.Login(request, CancellationToken.None);
        var response = (LoginResponse)ok.Value!;

        // Assert
        Assert.That(response.UserId, Is.EqualTo(StubResponse.UserId));
    }

    [Test]
    public async Task Login_ValidCredentials_ResponseContainsExpectedRole()
    {
        // Arrange
        var request = new LoginRequest(ValidEmail, ValidPassword);

        _loginHandler
            .HandleAsync(Arg.Any<LoginCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubResponse);

        // Act
        var ok       = (OkObjectResult)await _sut.Login(request, CancellationToken.None);
        var response = (LoginResponse)ok.Value!;

        // Assert
        Assert.That(response.Role, Is.EqualTo(StubResponse.Role));
    }

    // ──────────────────────────────────────────────
    // Command construction – DTO → Command mapping
    // ──────────────────────────────────────────────

    [Test]
    public async Task Login_MapsRequestEmailToLoginCommand()
    {
        // Arrange
        var request = new LoginRequest(ValidEmail, ValidPassword);

        _loginHandler
            .HandleAsync(Arg.Any<LoginCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubResponse);

        // Act
        await _sut.Login(request, CancellationToken.None);

        // Assert
        await _loginHandler
            .Received(1)
            .HandleAsync(
                Arg.Is<LoginCommand>(c => c.Email == ValidEmail),
                Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Login_MapsRequestPasswordToLoginCommand()
    {
        // Arrange
        var request = new LoginRequest(ValidEmail, ValidPassword);

        _loginHandler
            .HandleAsync(Arg.Any<LoginCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubResponse);

        // Act
        await _sut.Login(request, CancellationToken.None);

        // Assert
        await _loginHandler
            .Received(1)
            .HandleAsync(
                Arg.Is<LoginCommand>(c => c.Password == ValidPassword),
                Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Login_ForwardsCancellationTokenToHandler()
    {
        // Arrange
        var request = new LoginRequest(ValidEmail, ValidPassword);
        using var cts = new CancellationTokenSource();

        _loginHandler
            .HandleAsync(Arg.Any<LoginCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubResponse);

        // Act
        await _sut.Login(request, cts.Token);

        // Assert
        await _loginHandler
            .Received(1)
            .HandleAsync(Arg.Any<LoginCommand>(), cts.Token);
    }

    [Test]
    public async Task Login_CallsHandlerExactlyOnce()
    {
        // Arrange
        var request = new LoginRequest(ValidEmail, ValidPassword);

        _loginHandler
            .HandleAsync(Arg.Any<LoginCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubResponse);

        // Act
        await _sut.Login(request, CancellationToken.None);

        // Assert
        await _loginHandler
            .Received(1)
            .HandleAsync(Arg.Any<LoginCommand>(), Arg.Any<CancellationToken>());
    }

    // ──────────────────────────────────────────────
    // Error / exception propagation
    // ──────────────────────────────────────────────

    [Test]
    public void Login_HandlerThrowsUnauthorizedAccessException_PropagatesException()
    {
        // Arrange
        var request = new LoginRequest(ValidEmail, "wrong-password");

        _loginHandler
            .HandleAsync(Arg.Any<LoginCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new UnauthorizedAccessException("Invalid credentials."));

        // Act & Assert
        Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _sut.Login(request, CancellationToken.None));
    }

    [Test]
    public void Login_HandlerThrowsGenericException_PropagatesException()
    {
        // Arrange
        var request = new LoginRequest(ValidEmail, ValidPassword);

        _loginHandler
            .HandleAsync(Arg.Any<LoginCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Unexpected error."));

        // Act & Assert
        Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.Login(request, CancellationToken.None));
    }

    [Test]
    public void Login_CancellationRequested_ThrowsOperationCanceledException()
    {
        // Arrange
        var request = new LoginRequest(ValidEmail, ValidPassword);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        _loginHandler
            .HandleAsync(Arg.Any<LoginCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        Assert.ThrowsAsync<OperationCanceledException>(
            () => _sut.Login(request, cts.Token));
    }

    // ──────────────────────────────────────────────
    // Edge cases
    // ──────────────────────────────────────────────

    [Test]
    public async Task Login_HandlerReturnsNull_OkResultValueIsNull()
    {
        // Arrange
        var request = new LoginRequest(ValidEmail, ValidPassword);

        _loginHandler
            .HandleAsync(Arg.Any<LoginCommand>(), Arg.Any<CancellationToken>())
            .Returns((LoginResponse)null!);

        // Act
        var ok = (OkObjectResult)await _sut.Login(request, CancellationToken.None);

        // Assert
        Assert.That(ok.Value, Is.Null);
    }

    [TestCase("",              "P@ssw0rd!")]
    [TestCase("user@test.com", "")]
    [TestCase("",              "")]
    public async Task Login_EmptyCredentials_StillDelegatesToHandler(
        string email, string password)
    {
        // Model validation is middleware responsibility; the controller
        // itself should delegate regardless of credential content.
        var request = new LoginRequest(email, password);

        _loginHandler
            .HandleAsync(Arg.Any<LoginCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubResponse);

        // Act
        var result = await _sut.Login(request, CancellationToken.None);

        // Assert
        Assert.That(result, Is.InstanceOf<OkObjectResult>());

        await _loginHandler
            .Received(1)
            .HandleAsync(
                Arg.Is<LoginCommand>(c => c.Email == email && c.Password == password),
                Arg.Any<CancellationToken>());
    }
}
