using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;
using QuoteClean.Application.Abstractions;
using QuoteClean.Application.DTOs;
using QuoteClean.Application.Features.MasterComponents;
using Quote.Server.Controllers;

namespace QuoteClean.Server.API.Tests.Controllers;

[TestFixture]
public sealed class MasterComponentsControllerTests
{
    private IQueryHandler<GetMasterComponentsQuery, List<MasterComponentDto>> _getAll;
    private ICommandHandler<CreateMasterComponentCommand, MasterComponentDto> _create;
    private ICommandHandler<UpdateMasterComponentCommand, MasterComponentDto> _update;
    private MasterComponentsController _sut;

    // ──────────────────────────────────────────────
    // Shared test data
    // ──────────────────────────────────────────────
    private const int CurrentUserId = 99;
    private const string ComponentType = "Labour";
    private const string ComponentName = "Senior Engineer";
    private const string ComponentDesc = "Senior engineering services";
    private const decimal DefaultCost = 150.00m;

    private static readonly List<MasterComponentDto> StubComponents =
    [
        new(Id: 1, ComponentType: "Labour",   Name: "Junior Engineer",  Description: "Junior eng",   DefaultCost: 80.00m,  IsActive: true),
        new(Id: 2, ComponentType: "Material", Name: "Steel Beam",        Description: "Structural",   DefaultCost: 200.00m, IsActive: true),
        new(Id: 3, ComponentType: "Labour",   Name: "Senior Engineer",   Description: "Senior eng",   DefaultCost: 150.00m, IsActive: false),
    ];

    private static readonly MasterComponentDto StubCreatedComponent =
        new(Id: 10, ComponentType: ComponentType, Name: ComponentName,
            Description: ComponentDesc, DefaultCost: DefaultCost, IsActive: true);

    private static readonly MasterComponentDto StubUpdatedComponent =
        new(Id: 5, ComponentType: "Material", Name: "Updated Name",
            Description: "Updated desc", DefaultCost: 300.00m, IsActive: false);

    // ──────────────────────────────────────────────
    // Helper – injects a ClaimsPrincipal so CurrentUserId resolves correctly
    // ──────────────────────────────────────────────
    private static ControllerContext BuildControllerContext(int userId)
    {
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, userId.ToString()) };
        var identity = new ClaimsIdentity(claims, "Test");
        var principal = new ClaimsPrincipal(identity);

        return new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = principal }
        };
    }

    [SetUp]
    public void SetUp()
    {
        _getAll = Substitute.For<IQueryHandler<GetMasterComponentsQuery, List<MasterComponentDto>>>();
        _create = Substitute.For<ICommandHandler<CreateMasterComponentCommand, MasterComponentDto>>();
        _update = Substitute.For<ICommandHandler<UpdateMasterComponentCommand, MasterComponentDto>>();

        _sut = new MasterComponentsController(_getAll, _create, _update)
        {
            ControllerContext = BuildControllerContext(CurrentUserId)
        };
    }

    // ──────────────────────────────────────────────
    // Constructor
    // ──────────────────────────────────────────────

    [Test]
    public void Constructor_WithValidHandlers_DoesNotThrow()
    {
        Assert.DoesNotThrow(
            () => new MasterComponentsController(_getAll, _create, _update));
    }

    // ══════════════════════════════════════════════
    // GET /api/mastercomponents
    // ══════════════════════════════════════════════

    [Test]
    public async Task GetAll_ReturnsOkObjectResult()
    {
        // Arrange
        _getAll
            .HandleAsync(Arg.Any<GetMasterComponentsQuery>(), Arg.Any<CancellationToken>())
            .Returns(StubComponents);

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
            .HandleAsync(Arg.Any<GetMasterComponentsQuery>(), Arg.Any<CancellationToken>())
            .Returns(StubComponents);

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
            .HandleAsync(Arg.Any<GetMasterComponentsQuery>(), Arg.Any<CancellationToken>())
            .Returns(StubComponents);

        // Act
        var ok = (OkObjectResult)await _sut.GetAll(CancellationToken.None);

        // Assert
        Assert.That(ok.Value, Is.EqualTo(StubComponents));
    }

    [Test]
    public async Task GetAll_ReturnsExpectedCount()
    {
        // Arrange
        _getAll
            .HandleAsync(Arg.Any<GetMasterComponentsQuery>(), Arg.Any<CancellationToken>())
            .Returns(StubComponents);

        // Act
        var ok = (OkObjectResult)await _sut.GetAll(CancellationToken.None);
        var result = (List<MasterComponentDto>)ok.Value!;

        // Assert
        Assert.That(result, Has.Count.EqualTo(StubComponents.Count));
    }

    [Test]
    public async Task GetAll_HandlerReturnsEmptyList_ReturnsOkWithEmptyList()
    {
        // Arrange
        _getAll
            .HandleAsync(Arg.Any<GetMasterComponentsQuery>(), Arg.Any<CancellationToken>())
            .Returns([]);

        // Act
        var ok = (OkObjectResult)await _sut.GetAll(CancellationToken.None);
        var result = (List<MasterComponentDto>)ok.Value!;

        // Assert
        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task GetAll_ForwardsCancellationTokenToHandler()
    {
        // Arrange
        using var cts = new CancellationTokenSource();

        _getAll
            .HandleAsync(Arg.Any<GetMasterComponentsQuery>(), Arg.Any<CancellationToken>())
            .Returns(StubComponents);

        // Act
        await _sut.GetAll(cts.Token);

        // Assert
        await _getAll
            .Received(1)
            .HandleAsync(Arg.Any<GetMasterComponentsQuery>(), cts.Token);
    }

    [Test]
    public async Task GetAll_CallsHandlerExactlyOnce()
    {
        // Arrange
        _getAll
            .HandleAsync(Arg.Any<GetMasterComponentsQuery>(), Arg.Any<CancellationToken>())
            .Returns(StubComponents);

        // Act
        await _sut.GetAll(CancellationToken.None);

        // Assert
        await _getAll
            .Received(1)
            .HandleAsync(Arg.Any<GetMasterComponentsQuery>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public void GetAll_HandlerThrowsException_PropagatesException()
    {
        // Arrange
        _getAll
            .HandleAsync(Arg.Any<GetMasterComponentsQuery>(), Arg.Any<CancellationToken>())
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
            .HandleAsync(Arg.Any<GetMasterComponentsQuery>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        Assert.ThrowsAsync<OperationCanceledException>(
            () => _sut.GetAll(cts.Token));
    }

    // ══════════════════════════════════════════════
    // POST /api/mastercomponents
    // ══════════════════════════════════════════════

    [Test]
    public async Task Create_ValidRequest_ReturnsCreatedAtActionResult()
    {
        // Arrange
        var req = new CreateMasterComponentRequest(ComponentType, ComponentName, ComponentDesc, DefaultCost);

        _create
            .HandleAsync(Arg.Any<CreateMasterComponentCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubCreatedComponent);

        // Act
        var result = await _sut.Create(req, CancellationToken.None);

        // Assert
        Assert.That(result, Is.InstanceOf<CreatedAtActionResult>());
    }

    [Test]
    public async Task Create_ValidRequest_Returns201StatusCode()
    {
        // Arrange
        var req = new CreateMasterComponentRequest(ComponentType, ComponentName, ComponentDesc, DefaultCost);

        _create
            .HandleAsync(Arg.Any<CreateMasterComponentCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubCreatedComponent);

        // Act
        var created = (CreatedAtActionResult)await _sut.Create(req, CancellationToken.None);

        // Assert
        Assert.That(created.StatusCode, Is.EqualTo(201));
    }

    [Test]
    public async Task Create_ValidRequest_ReturnsSameComponentFromHandler()
    {
        // Arrange
        var req = new CreateMasterComponentRequest(ComponentType, ComponentName, ComponentDesc, DefaultCost);

        _create
            .HandleAsync(Arg.Any<CreateMasterComponentCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubCreatedComponent);

        // Act
        var created = (CreatedAtActionResult)await _sut.Create(req, CancellationToken.None);

        // Assert
        Assert.That(created.Value, Is.EqualTo(StubCreatedComponent));
    }

    [Test]
    public async Task Create_ValidRequest_RouteValueContainsNewId()
    {
        // Arrange
        var req = new CreateMasterComponentRequest(ComponentType, ComponentName, ComponentDesc, DefaultCost);

        _create
            .HandleAsync(Arg.Any<CreateMasterComponentCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubCreatedComponent);

        // Act
        var created = (CreatedAtActionResult)await _sut.Create(req, CancellationToken.None);

        // Assert
        Assert.That(created.RouteValues!["id"], Is.EqualTo(StubCreatedComponent.Id));
    }

    [Test]
    public async Task Create_ValidRequest_ActionNamePointsToGetAll()
    {
        // Arrange
        var req = new CreateMasterComponentRequest(ComponentType, ComponentName, ComponentDesc, DefaultCost);

        _create
            .HandleAsync(Arg.Any<CreateMasterComponentCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubCreatedComponent);

        // Act
        var created = (CreatedAtActionResult)await _sut.Create(req, CancellationToken.None);

        // Assert
        Assert.That(created.ActionName, Is.EqualTo(nameof(_sut.GetAll)));
    }

    [Test]
    public async Task Create_MapsComponentTypeToCommand()
    {
        // Arrange
        var req = new CreateMasterComponentRequest(ComponentType, ComponentName, ComponentDesc, DefaultCost);

        _create
            .HandleAsync(Arg.Any<CreateMasterComponentCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubCreatedComponent);

        // Act
        await _sut.Create(req, CancellationToken.None);

        // Assert
        await _create
            .Received(1)
            .HandleAsync(
                Arg.Is<CreateMasterComponentCommand>(c => c.ComponentType == ComponentType),
                Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Create_MapsNameToCommand()
    {
        // Arrange
        var req = new CreateMasterComponentRequest(ComponentType, ComponentName, ComponentDesc, DefaultCost);

        _create
            .HandleAsync(Arg.Any<CreateMasterComponentCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubCreatedComponent);

        // Act
        await _sut.Create(req, CancellationToken.None);

        // Assert
        await _create
            .Received(1)
            .HandleAsync(
                Arg.Is<CreateMasterComponentCommand>(c => c.Name == ComponentName),
                Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Create_MapsDescriptionToCommand()
    {
        // Arrange
        var req = new CreateMasterComponentRequest(ComponentType, ComponentName, ComponentDesc, DefaultCost);

        _create
            .HandleAsync(Arg.Any<CreateMasterComponentCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubCreatedComponent);

        // Act
        await _sut.Create(req, CancellationToken.None);

        // Assert
        await _create
            .Received(1)
            .HandleAsync(
                Arg.Is<CreateMasterComponentCommand>(c => c.Description == ComponentDesc),
                Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Create_MapsDefaultCostToCommand()
    {
        // Arrange
        var req = new CreateMasterComponentRequest(ComponentType, ComponentName, ComponentDesc, DefaultCost);

        _create
            .HandleAsync(Arg.Any<CreateMasterComponentCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubCreatedComponent);

        // Act
        await _sut.Create(req, CancellationToken.None);

        // Assert
        await _create
            .Received(1)
            .HandleAsync(
                Arg.Is<CreateMasterComponentCommand>(c => c.DefaultCost == DefaultCost),
                Arg.Any<CancellationToken>());
    }

   
    [Test]
    public async Task Create_ForwardsCancellationTokenToHandler()
    {
        // Arrange
        var req = new CreateMasterComponentRequest(ComponentType, ComponentName, ComponentDesc, DefaultCost);
        using var cts = new CancellationTokenSource();

        _create
            .HandleAsync(Arg.Any<CreateMasterComponentCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubCreatedComponent);

        // Act
        await _sut.Create(req, cts.Token);

        // Assert
        await _create
            .Received(1)
            .HandleAsync(Arg.Any<CreateMasterComponentCommand>(), cts.Token);
    }

    [Test]
    public async Task Create_CallsHandlerExactlyOnce()
    {
        // Arrange
        var req = new CreateMasterComponentRequest(ComponentType, ComponentName, ComponentDesc, DefaultCost);

        _create
            .HandleAsync(Arg.Any<CreateMasterComponentCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubCreatedComponent);

        // Act
        await _sut.Create(req, CancellationToken.None);

        // Assert
        await _create
            .Received(1)
            .HandleAsync(Arg.Any<CreateMasterComponentCommand>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public void Create_HandlerThrowsException_PropagatesException()
    {
        // Arrange
        var req = new CreateMasterComponentRequest(ComponentType, ComponentName, ComponentDesc, DefaultCost);

        _create
            .HandleAsync(Arg.Any<CreateMasterComponentCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Create failed."));

        // Act & Assert
        Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.Create(req, CancellationToken.None));
    }

    [Test]
    public void Create_CancellationRequested_ThrowsOperationCanceledException()
    {
        // Arrange
        var req = new CreateMasterComponentRequest(ComponentType, ComponentName, ComponentDesc, DefaultCost);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        _create
            .HandleAsync(Arg.Any<CreateMasterComponentCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        Assert.ThrowsAsync<OperationCanceledException>(
            () => _sut.Create(req, cts.Token));
    }

    // ══════════════════════════════════════════════
    // PUT /api/mastercomponents/{id}
    // ══════════════════════════════════════════════

    [Test]
    public async Task Update_ValidRequest_ReturnsOkObjectResult()
    {
        // Arrange
        var req = new UpdateMasterComponentRequest("Updated Name", "Updated desc", 300.00m, false);

        _update
            .HandleAsync(Arg.Any<UpdateMasterComponentCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubUpdatedComponent);

        // Act
        var result = await _sut.Update(5, req, CancellationToken.None);

        // Assert
        Assert.That(result, Is.InstanceOf<OkObjectResult>());
    }

    [Test]
    public async Task Update_ValidRequest_Returns200StatusCode()
    {
        // Arrange
        var req = new UpdateMasterComponentRequest("Updated Name", "Updated desc", 300.00m, false);

        _update
            .HandleAsync(Arg.Any<UpdateMasterComponentCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubUpdatedComponent);

        // Act
        var ok = (OkObjectResult)await _sut.Update(5, req, CancellationToken.None);

        // Assert
        Assert.That(ok.StatusCode, Is.EqualTo(200));
    }

    [Test]
    public async Task Update_ValidRequest_ReturnsSameComponentFromHandler()
    {
        // Arrange
        var req = new UpdateMasterComponentRequest("Updated Name", "Updated desc", 300.00m, false);

        _update
            .HandleAsync(Arg.Any<UpdateMasterComponentCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubUpdatedComponent);

        // Act
        var ok = (OkObjectResult)await _sut.Update(5, req, CancellationToken.None);

        // Assert
        Assert.That(ok.Value, Is.EqualTo(StubUpdatedComponent));
    }

    [Test]
    public async Task Update_PassesRouteIdToCommand()
    {
        // Arrange
        const int componentId = 5;
        var req = new UpdateMasterComponentRequest("Updated Name", "Updated desc", 300.00m, false);

        _update
            .HandleAsync(Arg.Any<UpdateMasterComponentCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubUpdatedComponent);

        // Act
        await _sut.Update(componentId, req, CancellationToken.None);

        // Assert
        await _update
            .Received(1)
            .HandleAsync(
                Arg.Is<UpdateMasterComponentCommand>(c => c.Id == componentId),
                Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Update_MapsNameToCommand()
    {
        // Arrange
        var req = new UpdateMasterComponentRequest("Updated Name", "Updated desc", 300.00m, false);

        _update
            .HandleAsync(Arg.Any<UpdateMasterComponentCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubUpdatedComponent);

        // Act
        await _sut.Update(5, req, CancellationToken.None);

        // Assert
        await _update
            .Received(1)
            .HandleAsync(
                Arg.Is<UpdateMasterComponentCommand>(c => c.Name == "Updated Name"),
                Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Update_MapsDescriptionToCommand()
    {
        // Arrange
        var req = new UpdateMasterComponentRequest("Updated Name", "Updated desc", 300.00m, false);

        _update
            .HandleAsync(Arg.Any<UpdateMasterComponentCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubUpdatedComponent);

        // Act
        await _sut.Update(5, req, CancellationToken.None);

        // Assert
        await _update
            .Received(1)
            .HandleAsync(
                Arg.Is<UpdateMasterComponentCommand>(c => c.Description == "Updated desc"),
                Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Update_MapsDefaultCostToCommand()
    {
        // Arrange
        var req = new UpdateMasterComponentRequest("Updated Name", "Updated desc", 300.00m, false);

        _update
            .HandleAsync(Arg.Any<UpdateMasterComponentCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubUpdatedComponent);

        // Act
        await _sut.Update(5, req, CancellationToken.None);

        // Assert
        await _update
            .Received(1)
            .HandleAsync(
                Arg.Is<UpdateMasterComponentCommand>(c => c.DefaultCost == 300.00m),
                Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Update_MapsIsActiveToCommand()
    {
        // Arrange
        var req = new UpdateMasterComponentRequest("Updated Name", "Updated desc", 300.00m, false);

        _update
            .HandleAsync(Arg.Any<UpdateMasterComponentCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubUpdatedComponent);

        // Act
        await _sut.Update(5, req, CancellationToken.None);

        // Assert
        await _update
            .Received(1)
            .HandleAsync(
                Arg.Is<UpdateMasterComponentCommand>(c => c.IsActive == false),
                Arg.Any<CancellationToken>());
    }

    

    [Test]
    public async Task Update_ForwardsCancellationTokenToHandler()
    {
        // Arrange
        var req = new UpdateMasterComponentRequest("Updated Name", "Updated desc", 300.00m, true);
        using var cts = new CancellationTokenSource();

        _update
            .HandleAsync(Arg.Any<UpdateMasterComponentCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubUpdatedComponent);

        // Act
        await _sut.Update(5, req, cts.Token);

        // Assert
        await _update
            .Received(1)
            .HandleAsync(Arg.Any<UpdateMasterComponentCommand>(), cts.Token);
    }

    [Test]
    public async Task Update_CallsHandlerExactlyOnce()
    {
        // Arrange
        var req = new UpdateMasterComponentRequest("Updated Name", "Updated desc", 300.00m, true);

        _update
            .HandleAsync(Arg.Any<UpdateMasterComponentCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubUpdatedComponent);

        // Act
        await _sut.Update(5, req, CancellationToken.None);

        // Assert
        await _update
            .Received(1)
            .HandleAsync(Arg.Any<UpdateMasterComponentCommand>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public void Update_HandlerThrowsException_PropagatesException()
    {
        // Arrange
        var req = new UpdateMasterComponentRequest("Updated Name", "Updated desc", 300.00m, true);

        _update
            .HandleAsync(Arg.Any<UpdateMasterComponentCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new KeyNotFoundException("Component not found."));

        // Act & Assert
        Assert.ThrowsAsync<KeyNotFoundException>(
            () => _sut.Update(99, req, CancellationToken.None));
    }

    [Test]
    public void Update_CancellationRequested_ThrowsOperationCanceledException()
    {
        // Arrange
        var req = new UpdateMasterComponentRequest("Updated Name", "Updated desc", 300.00m, true);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        _update
            .HandleAsync(Arg.Any<UpdateMasterComponentCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        Assert.ThrowsAsync<OperationCanceledException>(
            () => _sut.Update(5, req, cts.Token));
    }

    [TestCase(1)]
    [TestCase(50)]
    [TestCase(int.MaxValue)]
    public async Task Update_VariousValidIds_PassesCorrectIdToCommand(int id)
    {
        // Arrange
        var req = new UpdateMasterComponentRequest("Name", "Desc", 100.00m, true);

        _update
            .HandleAsync(Arg.Any<UpdateMasterComponentCommand>(), Arg.Any<CancellationToken>())
            .Returns(StubUpdatedComponent);

        // Act
        await _sut.Update(id, req, CancellationToken.None);

        // Assert
        await _update
            .Received(1)
            .HandleAsync(
                Arg.Is<UpdateMasterComponentCommand>(c => c.Id == id),
                Arg.Any<CancellationToken>());
    }
}