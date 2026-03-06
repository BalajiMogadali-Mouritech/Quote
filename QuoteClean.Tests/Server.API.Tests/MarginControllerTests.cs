using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;
using QuoteClean.Application.Abstractions;
using QuoteClean.Application.DTOs;
using QuoteClean.Application.Features.Margins;
using Quote.Server.Controllers;

namespace QuoteClean.Server.API.Tests.Controllers;

[TestFixture]
public sealed class MarginControllerTests
{
    private IQueryHandler<GetAllMarginsQuery, List<MarginConfigDto>> _getAll;
    private ICommandHandler<UpsertMarginCommand, MarginConfigDto> _upsert;
    private ICommandHandler<DeleteMarginCommand> _delete;
    private MarginController _sut;

    // ──────────────────────────────────────────────
    // Shared test data
    // ──────────────────────────────────────────────
    private static readonly List<MarginConfigDto> StubMargins =
    [
        new(Id: 1, Level: "Global",  GroupId: null,    UserId: null, MarginPercent: 10.0m),
        new(Id: 2, Level: "Group",   GroupId: "GRP-1", UserId: null, MarginPercent: 15.0m),
        new(Id: 3, Level: "User",    GroupId: null,    UserId: 42,   MarginPercent: 20.0m),
    ];

    private static readonly MarginConfigDto StubUpsertResult =
        new(Id: 1, Level: "Global", GroupId: null, UserId: null, MarginPercent: 12.5m);

    [SetUp]
    public void SetUp()
    {
        _getAll = Substitute.For<IQueryHandler<GetAllMarginsQuery, List<MarginConfigDto>>>();
        _upsert = Substitute.For<ICommandHandler<UpsertMarginCommand, MarginConfigDto>>();
        _delete = Substitute.For<ICommandHandler<DeleteMarginCommand>>();
        _sut = new MarginController(_getAll, _upsert, _delete);
    }

    // ──────────────────────────────────────────────
    // Constructor
    // ──────────────────────────────────────────────

    [Test]
    public void Constructor_WithValidHandlers_DoesNotThrow()
    {
        Assert.DoesNotThrow(() => new MarginController(_getAll, _upsert, _delete));
    }

    // ══════════════════════════════════════════════
    // GET /api/margin
    // ══════════════════════════════════════════════

    [Test]
    public async Task GetAll_ReturnsOkObjectResult()
    {
        // Arrange
        _getAll
            .HandleAsync(Arg.Any<GetAllMarginsQuery>(), Arg.Any<CancellationToken>())
            .Returns(StubMargins);

        // Act
        var result = await _sut.GetAll(CancellationToken.None);

        // Assert
        Assert.That(result, Is.InstanceOf<OkObjectResult>());
    }

    [Test]
    public async Task GetAll_Returns200StatusCode()
    {
        // Arrange
        _getAll
            .HandleAsync(Arg.Any<GetAllMarginsQuery>(), Arg.Any<CancellationToken>())
            .Returns(StubMargins);

        // Act
        var ok = (OkObjectResult)await _sut.GetAll(CancellationToken.None);

        // Assert
        Assert.That(ok.StatusCode, Is.EqualTo(200));
    }

    [Test]
    public async Task GetAll_ReturnsSameListFromHandler()
    {
        // Arrange
        _getAll
            .HandleAsync(Arg.Any<GetAllMarginsQuery>(), Arg.Any<CancellationToken>())
            .Returns(StubMargins);

        // Act
        var ok = (OkObjectResult)await _sut.GetAll(CancellationToken.None);

        // Assert
        Assert.That(ok.Value, Is.EqualTo(StubMargins));
    }

    [Test]
    public async Task GetAll_ReturnsExpectedCount()
    {
        // Arrange
        _getAll
            .HandleAsync(Arg.Any<GetAllMarginsQuery>(), Arg.Any<CancellationToken>())
            .Returns(StubMargins);

        // Act
        var ok = (OkObjectResult)await _sut.GetAll(CancellationToken.None);
        var result = (List<MarginConfigDto>)ok.Value!;

        // Assert
        Assert.That(result, Has.Count.EqualTo(StubMargins.Count));
    }

    [Test]
    public async Task GetAll_HandlerReturnsEmptyList_ReturnsOkWithEmptyList()
    {
        // Arrange
        _getAll
            .HandleAsync(Arg.Any<GetAllMarginsQuery>(), Arg.Any<CancellationToken>())
            .Returns([]);

        // Act
        var ok = (OkObjectResult)await _sut.GetAll(CancellationToken.None);
        var result = (List<MarginConfigDto>)ok.Value!;

        // Assert
        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task GetAll_ForwardsCancellationTokenToHandler()
    {
        // Arrange
        using var cts = new CancellationTokenSource();

        _getAll
            .HandleAsync(Arg.Any<GetAllMarginsQuery>(), Arg.Any<CancellationToken>())
            .Returns(StubMargins);

        // Act
        await _sut.GetAll(cts.Token);

        // Assert
        await _getAll
            .Received(1)
            .HandleAsync(Arg.Any<GetAllMarginsQuery>(), cts.Token);
    }

    [Test]
    public async Task GetAll_CallsHandlerExactlyOnce()
    {
        // Arrange
        _getAll
            .HandleAsync(Arg.Any<GetAllMarginsQuery>(), Arg.Any<CancellationToken>())
            .Returns(StubMargins);

        // Act
        await _sut.GetAll(CancellationToken.None);

        // Assert
        await _getAll
            .Received(1)
            .HandleAsync(Arg.Any<GetAllMarginsQuery>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public void GetAll_HandlerThrowsException_PropagatesException()
    {
        // Arrange
        _getAll
            .HandleAsync(Arg.Any<GetAllMarginsQuery>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Database error."));

        // Act & Assert
        Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.GetAll(CancellationToken.None));
    }

    [Test]
    public void GetAll_CancellationRequested_ThrowsOperationCanceledException()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        _getAll
            .HandleAsync(Arg.Any<GetAllMarginsQuery>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        Assert.ThrowsAsync<OperationCanceledException>(
            () => _sut.GetAll(cts.Token));
    }

    // ══════════════════════════════════════════════
    // POST /api/margin
    // ══════════════════════════════════════════════

    [Test]
    public async Task Upsert_ValidRequest_ReturnsOkObjectResult()
    {
        // Arrange
        var req = new SetMarginRequest("Global", null, null, 12.5m);

        _upsert
            .HandleAsync(Arg.Any<UpsertMarginCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubUpsertResult);

        // Act
        var result = await _sut.Upsert(req, CancellationToken.None);

        // Assert
        Assert.That(result, Is.InstanceOf<OkObjectResult>());
    }

    [Test]
    public async Task Upsert_ValidRequest_Returns200StatusCode()
    {
        // Arrange
        var req = new SetMarginRequest("Global", null, null, 12.5m);

        _upsert
            .HandleAsync(Arg.Any<UpsertMarginCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubUpsertResult);

        // Act
        var ok = (OkObjectResult)await _sut.Upsert(req, CancellationToken.None);

        // Assert
        Assert.That(ok.StatusCode, Is.EqualTo(200));
    }

    [Test]
    public async Task Upsert_ValidRequest_ReturnsSameResponseFromHandler()
    {
        // Arrange
        var req = new SetMarginRequest("Global", null, null, 12.5m);

        _upsert
            .HandleAsync(Arg.Any<UpsertMarginCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubUpsertResult);

        // Act
        var ok = (OkObjectResult)await _sut.Upsert(req, CancellationToken.None);

        // Assert
        Assert.That(ok.Value, Is.EqualTo(StubUpsertResult));
    }

    [Test]
    public async Task Upsert_MapsLevelToCommand()
    {
        // Arrange
        var req = new SetMarginRequest("Group", "GRP-1", null, 15.0m);

        _upsert
            .HandleAsync(Arg.Any<UpsertMarginCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubUpsertResult);

        // Act
        await _sut.Upsert(req, CancellationToken.None);

        // Assert
        await _upsert
            .Received(1)
            .HandleAsync(
                Arg.Is<UpsertMarginCommand>(c => c.Level == "Group"),
                Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Upsert_MapsGroupIdToCommand()
    {
        // Arrange
        var req = new SetMarginRequest("Group", "GRP-1", null, 15.0m);

        _upsert
            .HandleAsync(Arg.Any<UpsertMarginCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubUpsertResult);

        // Act
        await _sut.Upsert(req, CancellationToken.None);

        // Assert
        await _upsert
            .Received(1)
            .HandleAsync(
                Arg.Is<UpsertMarginCommand>(c => c.GroupId == "GRP-1"),
                Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Upsert_MapsUserIdToCommand()
    {
        // Arrange
        var req = new SetMarginRequest("User", null, 42, 20.0m);

        _upsert
            .HandleAsync(Arg.Any<UpsertMarginCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubUpsertResult);

        // Act
        await _sut.Upsert(req, CancellationToken.None);

        // Assert
        await _upsert
            .Received(1)
            .HandleAsync(
                Arg.Is<UpsertMarginCommand>(c => c.UserId == 42),
                Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Upsert_MapsMarginPercentToCommand()
    {
        // Arrange
        var req = new SetMarginRequest("Global", null, null, 12.5m);

        _upsert
            .HandleAsync(Arg.Any<UpsertMarginCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubUpsertResult);

        // Act
        await _sut.Upsert(req, CancellationToken.None);

        // Assert
        await _upsert
            .Received(1)
            .HandleAsync(
                Arg.Is<UpsertMarginCommand>(c => c.MarginPercent == 12.5m),
                Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Upsert_ForwardsCancellationTokenToHandler()
    {
        // Arrange
        var req = new SetMarginRequest("Global", null, null, 10.0m);
        using var cts = new CancellationTokenSource();

        _upsert
            .HandleAsync(Arg.Any<UpsertMarginCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubUpsertResult);

        // Act
        await _sut.Upsert(req, cts.Token);

        // Assert
        await _upsert
            .Received(1)
            .HandleAsync(Arg.Any<UpsertMarginCommand>(), cts.Token);
    }

    [Test]
    public async Task Upsert_CallsHandlerExactlyOnce()
    {
        // Arrange
        var req = new SetMarginRequest("Global", null, null, 10.0m);

        _upsert
            .HandleAsync(Arg.Any<UpsertMarginCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubUpsertResult);

        // Act
        await _sut.Upsert(req, CancellationToken.None);

        // Assert
        await _upsert
            .Received(1)
            .HandleAsync(Arg.Any<UpsertMarginCommand>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public void Upsert_HandlerThrowsException_PropagatesException()
    {
        // Arrange
        var req = new SetMarginRequest("Global", null, null, 10.0m);

        _upsert
            .HandleAsync(Arg.Any<UpsertMarginCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Upsert failed."));

        // Act & Assert
        Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.Upsert(req, CancellationToken.None));
    }

    [Test]
    public void Upsert_CancellationRequested_ThrowsOperationCanceledException()
    {
        // Arrange
        var req = new SetMarginRequest("Global", null, null, 10.0m);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        _upsert
            .HandleAsync(Arg.Any<UpsertMarginCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        Assert.ThrowsAsync<OperationCanceledException>(
            () => _sut.Upsert(req, cts.Token));
    }

    // ══════════════════════════════════════════════
    // DELETE /api/margin/{id}
    // ══════════════════════════════════════════════

    [Test]
    public async Task Delete_ValidId_ReturnsNoContentResult()
    {
        // Arrange
        _delete
            .HandleAsync(Arg.Any<DeleteMarginCommand>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        // Act
        var result = await _sut.Delete(1, CancellationToken.None);

        // Assert
        Assert.That(result, Is.InstanceOf<NoContentResult>());
    }

    [Test]
    public async Task Delete_ValidId_Returns204StatusCode()
    {
        // Arrange
        _delete
            .HandleAsync(Arg.Any<DeleteMarginCommand>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        // Act
        var result = (NoContentResult)await _sut.Delete(1, CancellationToken.None);

        // Assert
        Assert.That(result.StatusCode, Is.EqualTo(204));
    }

    [Test]
    public async Task Delete_PassesCorrectIdToCommand()
    {
        // Arrange
        const int marginId = 7;

        _delete
            .HandleAsync(Arg.Any<DeleteMarginCommand>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        // Act
        await _sut.Delete(marginId, CancellationToken.None);

        // Assert
        await _delete
            .Received(1)
            .HandleAsync(
                Arg.Is<DeleteMarginCommand>(c => c.Id == marginId),
                Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Delete_ForwardsCancellationTokenToHandler()
    {
        // Arrange
        using var cts = new CancellationTokenSource();

        _delete
            .HandleAsync(Arg.Any<DeleteMarginCommand>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        // Act
        await _sut.Delete(1, cts.Token);

        // Assert
        await _delete
            .Received(1)
            .HandleAsync(Arg.Any<DeleteMarginCommand>(), cts.Token);
    }

    [Test]
    public async Task Delete_CallsHandlerExactlyOnce()
    {
        // Arrange
        _delete
            .HandleAsync(Arg.Any<DeleteMarginCommand>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        // Act
        await _sut.Delete(1, CancellationToken.None);

        // Assert
        await _delete
            .Received(1)
            .HandleAsync(Arg.Any<DeleteMarginCommand>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public void Delete_HandlerThrowsException_PropagatesException()
    {
        // Arrange
        _delete
            .HandleAsync(Arg.Any<DeleteMarginCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new KeyNotFoundException("Margin not found."));

        // Act & Assert
        Assert.ThrowsAsync<KeyNotFoundException>(
            () => _sut.Delete(99, CancellationToken.None));
    }

    [Test]
    public void Delete_CancellationRequested_ThrowsOperationCanceledException()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        _delete
            .HandleAsync(Arg.Any<DeleteMarginCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        Assert.ThrowsAsync<OperationCanceledException>(
            () => _sut.Delete(1, cts.Token));
    }

    [TestCase(1)]
    [TestCase(100)]
    [TestCase(int.MaxValue)]
    public async Task Delete_VariousValidIds_CallsHandlerWithCorrectId(int id)
    {
        // Arrange
        _delete
            .HandleAsync(Arg.Any<DeleteMarginCommand>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        // Act
        await _sut.Delete(id, CancellationToken.None);

        // Assert
        await _delete
            .Received(1)
            .HandleAsync(
                Arg.Is<DeleteMarginCommand>(c => c.Id == id),
                Arg.Any<CancellationToken>());
    }
}