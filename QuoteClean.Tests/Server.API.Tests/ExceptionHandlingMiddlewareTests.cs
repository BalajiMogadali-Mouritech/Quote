using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NUnit.Framework;
using QuoteClean.Domain.Exceptions;
using Quote.Server;
using ValidationException = QuoteClean.Domain.Exceptions.ValidationException;

namespace QuoteClean.Server.API.Tests.Controllers;

[TestFixture]
public sealed class ExceptionHandlingMiddlewareTests
{
    private ILogger<ExceptionHandlingMiddleware> _logger;

    // ── Helper ────────────────────────────────────────────────────────────────
    /// <summary>
    /// Builds a real DefaultHttpContext with a MemoryStream body so we can
    /// read back exactly what the middleware wrote.
    /// </summary>
    private static HttpContext BuildHttpContext()
    {
        var ctx = new DefaultHttpContext();
        ctx.Response.Body = new MemoryStream();
        return ctx;
    }

    /// <summary>
    /// Reads the response body written by the middleware back to a string,
    /// then deserialises it into a <see cref="JsonDocument"/>.
    /// </summary>
    private static async Task<JsonDocument> ReadResponseBodyAsync(HttpContext ctx)
    {
        ctx.Response.Body.Seek(0, SeekOrigin.Begin);
        var json = await new StreamReader(ctx.Response.Body).ReadToEndAsync();
        return JsonDocument.Parse(json);
    }

    /// <summary>Creates a next-delegate that throws the given exception.</summary>
    private static RequestDelegate ThrowingDelegate(Exception ex)
        => _ => throw ex;

    /// <summary>Creates a next-delegate that completes without throwing.</summary>
    private static RequestDelegate SuccessDelegate()
        => _ => Task.CompletedTask;

    [SetUp]
    public void SetUp()
    {
        _logger = Substitute.For<ILogger<ExceptionHandlingMiddleware>>();
    }

    // ══════════════════════════════════════════════
    // Happy path – no exception
    // ══════════════════════════════════════════════

    [Test]
    public async Task InvokeAsync_NoException_CallsNextDelegate()
    {
        // Arrange
        var wasCalled = false;
        RequestDelegate next = _ => { wasCalled = true; return Task.CompletedTask; };
        var middleware = new ExceptionHandlingMiddleware(next, _logger);

        // Act
        await middleware.InvokeAsync(BuildHttpContext());

        // Assert
        Assert.That(wasCalled, Is.True);
    }

    [Test]
    public async Task InvokeAsync_NoException_DoesNotWriteResponseBody()
    {
        // Arrange
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(SuccessDelegate(), _logger);

        // Act
        await middleware.InvokeAsync(ctx);

        // Assert
        Assert.That(ctx.Response.Body.Length, Is.EqualTo(0));
    }

    [Test]
    public async Task InvokeAsync_NoException_DoesNotLogError()
    {
        // Arrange
        var middleware = new ExceptionHandlingMiddleware(SuccessDelegate(), _logger);

        // Act
        await middleware.InvokeAsync(BuildHttpContext());

        // Assert – no error-level log calls
        _logger.DidNotReceive().Log(
            LogLevel.Error,
            Arg.Any<EventId>(),
            Arg.Any<object>(),
            Arg.Any<Exception>(),
            Arg.Any<Func<object, Exception?, string>>());
    }

    // ══════════════════════════════════════════════
    // NotFoundException → 404
    // ══════════════════════════════════════════════

    [Test]
    public async Task InvokeAsync_NotFoundException_Returns404()
    {
        // Arrange
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(
            ThrowingDelegate(new NotFoundException("Quote not found.")), _logger);

        // Act
        await middleware.InvokeAsync(ctx);

        // Assert
        Assert.That(ctx.Response.StatusCode, Is.EqualTo((int)HttpStatusCode.NotFound));
    }

    [Test]
    public async Task InvokeAsync_NotFoundException_ContentTypeIsProblemJson()
    {
        // Arrange
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(
            ThrowingDelegate(new NotFoundException("Quote not found.")), _logger);

        // Act
        await middleware.InvokeAsync(ctx);

        // Assert
        Assert.That(ctx.Response.ContentType, Is.EqualTo("application/problem+json"));
    }

    [Test]
    public async Task InvokeAsync_NotFoundException_BodyContainsCorrectTitle()
    {
        // Arrange
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(
            ThrowingDelegate(new NotFoundException("Quote not found.")), _logger);

        // Act
        await middleware.InvokeAsync(ctx);
        using var doc = await ReadResponseBodyAsync(ctx);

        // Assert
        Assert.That(doc.RootElement.GetProperty("title").GetString(), Is.EqualTo("Not Found"));
    }

    [Test]
    public async Task InvokeAsync_NotFoundException_BodyContainsExceptionMessage()
    {
        // Arrange
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(
            ThrowingDelegate(new NotFoundException("Quote not found.")), _logger);

        // Act
        await middleware.InvokeAsync(ctx);
        using var doc = await ReadResponseBodyAsync(ctx);

        // Assert
        var detail = doc.RootElement
                        .GetProperty("errors")
                        .GetProperty("detail")[0]
                        .GetString();
        Assert.That(detail, Is.EqualTo("Quote not found."));
    }

    [Test]
    public async Task InvokeAsync_NotFoundException_BodyContainsCorrectStatusCode()
    {
        // Arrange
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(
            ThrowingDelegate(new NotFoundException("Not found.")), _logger);

        // Act
        await middleware.InvokeAsync(ctx);
        using var doc = await ReadResponseBodyAsync(ctx);

        // Assert
        Assert.That(doc.RootElement.GetProperty("status").GetInt32(), Is.EqualTo(404));
    }

    // ══════════════════════════════════════════════
    // ConflictException → 409
    // ══════════════════════════════════════════════

    [Test]
    public async Task InvokeAsync_ConflictException_Returns409()
    {
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(
            ThrowingDelegate(new ConflictException("Email already exists.")), _logger);

        await middleware.InvokeAsync(ctx);

        Assert.That(ctx.Response.StatusCode, Is.EqualTo((int)HttpStatusCode.Conflict));
    }

    [Test]
    public async Task InvokeAsync_ConflictException_BodyContainsCorrectTitle()
    {
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(
            ThrowingDelegate(new ConflictException("Email already exists.")), _logger);

        await middleware.InvokeAsync(ctx);
        using var doc = await ReadResponseBodyAsync(ctx);

        Assert.That(doc.RootElement.GetProperty("title").GetString(), Is.EqualTo("Conflict"));
    }

    [Test]
    public async Task InvokeAsync_ConflictException_BodyContainsExceptionMessage()
    {
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(
            ThrowingDelegate(new ConflictException("Email already exists.")), _logger);

        await middleware.InvokeAsync(ctx);
        using var doc = await ReadResponseBodyAsync(ctx);

        var detail = doc.RootElement.GetProperty("errors").GetProperty("detail")[0].GetString();
        Assert.That(detail, Is.EqualTo("Email already exists."));
    }

    // ══════════════════════════════════════════════
    // ForbiddenException → 403
    // ══════════════════════════════════════════════

    [Test]
    public async Task InvokeAsync_ForbiddenException_Returns403()
    {
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(
            ThrowingDelegate(new ForbiddenException("Access denied.")), _logger);

        await middleware.InvokeAsync(ctx);

        Assert.That(ctx.Response.StatusCode, Is.EqualTo((int)HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task InvokeAsync_ForbiddenException_BodyContainsCorrectTitle()
    {
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(
            ThrowingDelegate(new ForbiddenException("Access denied.")), _logger);

        await middleware.InvokeAsync(ctx);
        using var doc = await ReadResponseBodyAsync(ctx);

        Assert.That(doc.RootElement.GetProperty("title").GetString(), Is.EqualTo("Forbidden"));
    }

    [Test]
    public async Task InvokeAsync_ForbiddenException_BodyContainsExceptionMessage()
    {
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(
            ThrowingDelegate(new ForbiddenException("Access denied.")), _logger);

        await middleware.InvokeAsync(ctx);
        using var doc = await ReadResponseBodyAsync(ctx);

        var detail = doc.RootElement.GetProperty("errors").GetProperty("detail")[0].GetString();
        Assert.That(detail, Is.EqualTo("Access denied."));
    }

    // ══════════════════════════════════════════════
    // ValidationException → 422
    // ══════════════════════════════════════════════

    [Test]
    public async Task InvokeAsync_ValidationException_Returns422()
    {
        var errors = new Dictionary<string, string[]>
        {
            ["Name"] = ["Name is required."],
            ["Email"] = ["Email is invalid.", "Email already exists."]
        };
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(
            ThrowingDelegate(new ValidationException(errors)), _logger);

        await middleware.InvokeAsync(ctx);

        Assert.That(ctx.Response.StatusCode, Is.EqualTo((int)HttpStatusCode.UnprocessableEntity));
    }

    [Test]
    public async Task InvokeAsync_ValidationException_BodyContainsCorrectTitle()
    {
        var errors = new Dictionary<string, string[]> { ["Name"] = ["Name is required."] };
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(
            ThrowingDelegate(new ValidationException(errors)), _logger);

        await middleware.InvokeAsync(ctx);
        using var doc = await ReadResponseBodyAsync(ctx);

        Assert.That(doc.RootElement.GetProperty("title").GetString(), Is.EqualTo("Validation Error"));
    }

    [Test]
    public async Task InvokeAsync_ValidationException_BodyContainsAllErrorFields()
    {
        var errors = new Dictionary<string, string[]>
        {
            ["Name"] = ["Name is required."],
            ["Email"] = ["Email is invalid."]
        };
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(
            ThrowingDelegate(new ValidationException(errors)), _logger);

        await middleware.InvokeAsync(ctx);
        using var doc = await ReadResponseBodyAsync(ctx);

        var errorsNode = doc.RootElement.GetProperty("errors");
        Assert.Multiple(() =>
        {
            Assert.That(errorsNode.TryGetProperty("Name", out _), Is.True);
            Assert.That(errorsNode.TryGetProperty("Email", out _), Is.True);
        });
    }

    [Test]
    public async Task InvokeAsync_ValidationException_BodyContainsAllErrorMessagesPerField()
    {
        var errors = new Dictionary<string, string[]>
        {
            ["Email"] = ["Email is invalid.", "Email already exists."]
        };
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(
            ThrowingDelegate(new ValidationException(errors)), _logger);

        await middleware.InvokeAsync(ctx);
        using var doc = await ReadResponseBodyAsync(ctx);

        var emailErrors = doc.RootElement
                             .GetProperty("errors")
                             .GetProperty("Email")
                             .EnumerateArray()
                             .Select(e => e.GetString())
                             .ToList();

        Assert.That(emailErrors, Is.EquivalentTo(new[] { "Email is invalid.", "Email already exists." }));
    }

    // ══════════════════════════════════════════════
    // DomainException → 400
    // ══════════════════════════════════════════════

    [Test]
    public async Task InvokeAsync_DomainException_Returns400()
    {
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(
            ThrowingDelegate(new DomainException("Business rule violated.")), _logger);

        await middleware.InvokeAsync(ctx);

        Assert.That(ctx.Response.StatusCode, Is.EqualTo((int)HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task InvokeAsync_DomainException_BodyContainsCorrectTitle()
    {
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(
            ThrowingDelegate(new DomainException("Business rule violated.")), _logger);

        await middleware.InvokeAsync(ctx);
        using var doc = await ReadResponseBodyAsync(ctx);

        Assert.That(doc.RootElement.GetProperty("title").GetString(),
            Is.EqualTo("Business Rule Violation"));
    }

    [Test]
    public async Task InvokeAsync_DomainException_BodyContainsExceptionMessage()
    {
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(
            ThrowingDelegate(new DomainException("Business rule violated.")), _logger);

        await middleware.InvokeAsync(ctx);
        using var doc = await ReadResponseBodyAsync(ctx);

        var detail = doc.RootElement.GetProperty("errors").GetProperty("detail")[0].GetString();
        Assert.That(detail, Is.EqualTo("Business rule violated."));
    }

    // ══════════════════════════════════════════════
    // UnauthorizedAccessException → 401
    // ══════════════════════════════════════════════

    [Test]
    public async Task InvokeAsync_UnauthorizedAccessException_Returns401()
    {
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(
            ThrowingDelegate(new UnauthorizedAccessException("Token expired.")), _logger);

        await middleware.InvokeAsync(ctx);

        Assert.That(ctx.Response.StatusCode, Is.EqualTo((int)HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task InvokeAsync_UnauthorizedAccessException_BodyContainsCorrectTitle()
    {
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(
            ThrowingDelegate(new UnauthorizedAccessException("Token expired.")), _logger);

        await middleware.InvokeAsync(ctx);
        using var doc = await ReadResponseBodyAsync(ctx);

        Assert.That(doc.RootElement.GetProperty("title").GetString(), Is.EqualTo("Unauthorized"));
    }

    [Test]
    public async Task InvokeAsync_UnauthorizedAccessException_BodyContainsExceptionMessage()
    {
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(
            ThrowingDelegate(new UnauthorizedAccessException("Token expired.")), _logger);

        await middleware.InvokeAsync(ctx);
        using var doc = await ReadResponseBodyAsync(ctx);

        var detail = doc.RootElement.GetProperty("errors").GetProperty("detail")[0].GetString();
        Assert.That(detail, Is.EqualTo("Token expired."));
    }

    // ══════════════════════════════════════════════
    // Unhandled exception → 500
    // ══════════════════════════════════════════════

    [Test]
    public async Task InvokeAsync_UnhandledException_Returns500()
    {
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(
            ThrowingDelegate(new InvalidOperationException("Something blew up.")), _logger);

        await middleware.InvokeAsync(ctx);

        Assert.That(ctx.Response.StatusCode, Is.EqualTo((int)HttpStatusCode.InternalServerError));
    }

    [Test]
    public async Task InvokeAsync_UnhandledException_BodyContainsCorrectTitle()
    {
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(
            ThrowingDelegate(new InvalidOperationException("Something blew up.")), _logger);

        await middleware.InvokeAsync(ctx);
        using var doc = await ReadResponseBodyAsync(ctx);

        Assert.That(doc.RootElement.GetProperty("title").GetString(), Is.EqualTo("Server Error"));
    }

    [Test]
    public async Task InvokeAsync_UnhandledException_BodyContainsGenericMessage()
    {
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(
            ThrowingDelegate(new InvalidOperationException("Something blew up.")), _logger);

        await middleware.InvokeAsync(ctx);
        using var doc = await ReadResponseBodyAsync(ctx);

        var detail = doc.RootElement.GetProperty("errors").GetProperty("detail")[0].GetString();
        Assert.That(detail, Is.EqualTo("An unexpected error occurred. Please try again."));
    }

    [Test]
    public async Task InvokeAsync_UnhandledException_DoesNotLeakExceptionMessage()
    {
        // Internal exception messages must NEVER be exposed in the 500 response body
        const string internalMessage = "SELECT * FROM Users -- raw DB error";
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(
            ThrowingDelegate(new Exception(internalMessage)), _logger);

        await middleware.InvokeAsync(ctx);
        ctx.Response.Body.Seek(0, SeekOrigin.Begin);
        var body = await new StreamReader(ctx.Response.Body).ReadToEndAsync();

        Assert.That(body, Does.Not.Contain(internalMessage));
    }

    // ══════════════════════════════════════════════
    // Response shape – common fields present
    // ══════════════════════════════════════════════

    [TestCase(typeof(NotFoundException), 404)]
    [TestCase(typeof(ConflictException), 409)]
    [TestCase(typeof(ForbiddenException), 403)]
    [TestCase(typeof(DomainException), 400)]
    [TestCase(typeof(UnauthorizedAccessException), 401)]
    [TestCase(typeof(InvalidOperationException), 500)]
    public async Task InvokeAsync_AnyException_BodyAlwaysContainsTypeField(
        Type exceptionType, int expectedStatus)
    {
        var ex = (Exception)Activator.CreateInstance(exceptionType, "msg")!;
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(ThrowingDelegate(ex), _logger);

        await middleware.InvokeAsync(ctx);
        using var doc = await ReadResponseBodyAsync(ctx);

        var type = doc.RootElement.GetProperty("type").GetString();
        Assert.That(type, Is.EqualTo($"https://httpstatuses.com/{expectedStatus}"));
    }

    [TestCase(typeof(NotFoundException), 404)]
    [TestCase(typeof(ConflictException), 409)]
    [TestCase(typeof(ForbiddenException), 403)]
    [TestCase(typeof(DomainException), 400)]
    [TestCase(typeof(UnauthorizedAccessException), 401)]
    [TestCase(typeof(InvalidOperationException), 500)]
    public async Task InvokeAsync_AnyException_StatusInBodyMatchesHttpStatusCode(
        Type exceptionType, int expectedStatus)
    {
        var ex = (Exception)Activator.CreateInstance(exceptionType, "msg")!;
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(ThrowingDelegate(ex), _logger);

        await middleware.InvokeAsync(ctx);
        using var doc = await ReadResponseBodyAsync(ctx);

        Assert.Multiple(() =>
        {
            Assert.That(ctx.Response.StatusCode,
                Is.EqualTo(expectedStatus));
            Assert.That(doc.RootElement.GetProperty("status").GetInt32(),
                Is.EqualTo(expectedStatus));
        });
    }

    [TestCase(typeof(NotFoundException))]
    [TestCase(typeof(ConflictException))]
    [TestCase(typeof(ForbiddenException))]
    [TestCase(typeof(DomainException))]
    [TestCase(typeof(UnauthorizedAccessException))]
    [TestCase(typeof(InvalidOperationException))]
    public async Task InvokeAsync_AnyException_ContentTypeIsProblemJson(Type exceptionType)
    {
        var ex = (Exception)Activator.CreateInstance(exceptionType, "msg")!;
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(ThrowingDelegate(ex), _logger);

        await middleware.InvokeAsync(ctx);

        Assert.That(ctx.Response.ContentType, Is.EqualTo("application/problem+json"));
    }

    // ══════════════════════════════════════════════
    // Logging
    // ══════════════════════════════════════════════

    [Test]
    public async Task InvokeAsync_AnyException_LogsErrorWithException()
    {
        var exception = new InvalidOperationException("Boom.");
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(ThrowingDelegate(exception), _logger);

        await middleware.InvokeAsync(ctx);

        _logger.Received(1).Log(
            LogLevel.Error,
            Arg.Any<EventId>(),
            Arg.Any<object>(),
            exception,
            Arg.Any<Func<object, Exception?, string>>());
    }

    [Test]
    public async Task InvokeAsync_AnyException_LogsExactlyOnce()
    {
        var ctx = BuildHttpContext();
        var middleware = new ExceptionHandlingMiddleware(
            ThrowingDelegate(new InvalidOperationException("Boom.")), _logger);

        await middleware.InvokeAsync(ctx);

        _logger.Received(1).Log(
            LogLevel.Error,
            Arg.Any<EventId>(),
            Arg.Any<object>(),
            Arg.Any<Exception>(),
            Arg.Any<Func<object, Exception?, string>>());
    }
}