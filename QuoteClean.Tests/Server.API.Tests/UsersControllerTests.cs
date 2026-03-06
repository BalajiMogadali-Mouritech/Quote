using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;
using QuoteClean.Application.Abstractions;
using QuoteClean.Application.DTOs;
using QuoteClean.Application.Features.Users;
using Quote.Server.Controllers;

namespace QuoteClean.Server.API.Tests.Controllers;

[TestFixture]
public sealed class UsersControllerTests
{
    // ── Handlers ──────────────────────────────────────────────────────────────
    private IQueryHandler<GetAllUsersQuery, List<UserDto>> _getAll;
    private IQueryHandler<GetUserByIdQuery, UserDto> _getById;
    private ICommandHandler<CreateUserCommand, UserDto> _create;
    private ICommandHandler<UpdateUserCommand, UserDto> _update;
    private ICommandHandler<ToggleUserActiveCommand, bool> _toggle;

    private UsersController _sut;

    // ── Shared test data ──────────────────────────────────────────────────────
    private const int CurrentUserId = 99;
    private const string CurrentRole = "Admin";
    private const int TargetUserId = 5;

    private static readonly List<UserDto> StubUsers =
    [
        new(Id: 1,  Name: "Alice Admin",   Email: "alice@example.com",
            Role: "Admin",       GroupId: null,    IsActive: true,
            CreatedAt: new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
        new(Id: 2,  Name: "Bob Sales",     Email: "bob@example.com",
            Role: "Salesperson", GroupId: "GRP-1", IsActive: true,
            CreatedAt: new DateTime(2024, 2, 1, 0, 0, 0, DateTimeKind.Utc)),
        new(Id: 3,  Name: "Carol Manager", Email: "carol@example.com",
            Role: "SalesManager", GroupId: "GRP-1", IsActive: false,
            CreatedAt: new DateTime(2024, 3, 1, 0, 0, 0, DateTimeKind.Utc)),
    ];

    private static readonly UserDto StubUser =
        new(Id: TargetUserId, Name: "Dave Dev", Email: "dave@example.com",
            Role: "Salesperson", GroupId: "GRP-2", IsActive: true,
            CreatedAt: new DateTime(2024, 4, 1, 0, 0, 0, DateTimeKind.Utc));

    private static readonly UserDto StubCreatedUser =
        new(Id: 10, Name: "Eve New", Email: "eve@example.com",
            Role: "Salesperson", GroupId: null, IsActive: true,
            CreatedAt: new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc));

    private static readonly UserDto StubUpdatedUser =
        new(Id: TargetUserId, Name: "Dave Updated", Email: "dave@example.com",
            Role: "SalesManager", GroupId: "GRP-3", IsActive: false,
            CreatedAt: new DateTime(2024, 4, 1, 0, 0, 0, DateTimeKind.Utc));

    // ── Helper ────────────────────────────────────────────────────────────────
    private static ControllerContext BuildControllerContext(int userId, string role)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Role, role)
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
        return new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = principal }
        };
    }

    [SetUp]
    public void SetUp()
    {
        _getAll = Substitute.For<IQueryHandler<GetAllUsersQuery, List<UserDto>>>();
        _getById = Substitute.For<IQueryHandler<GetUserByIdQuery, UserDto>>();
        _create = Substitute.For<ICommandHandler<CreateUserCommand, UserDto>>();
        _update = Substitute.For<ICommandHandler<UpdateUserCommand, UserDto>>();
        _toggle = Substitute.For<ICommandHandler<ToggleUserActiveCommand, bool>>();

        _sut = new UsersController(_getAll, _getById, _create, _update, _toggle)
        {
            ControllerContext = BuildControllerContext(CurrentUserId, CurrentRole)
        };
    }

    // ══════════════════════════════════════════════
    // Constructor
    // ══════════════════════════════════════════════

    [Test]
    public void Constructor_WithValidHandlers_DoesNotThrow()
    {
        Assert.DoesNotThrow(
            () => new UsersController(_getAll, _getById, _create, _update, _toggle));
    }

    // ══════════════════════════════════════════════
    // GET /api/users
    // ══════════════════════════════════════════════

    [Test]
    public async Task GetAll_ReturnsOkObjectResult()
    {
        _getAll.HandleAsync(Arg.Any<GetAllUsersQuery>(), Arg.Any<CancellationToken>())
               .Returns(StubUsers);

        var result = await _sut.GetAll(CancellationToken.None);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
    }

    [Test]
    public async Task GetAll_Returns200StatusCode()
    {
        _getAll.HandleAsync(Arg.Any<GetAllUsersQuery>(), Arg.Any<CancellationToken>())
               .Returns(StubUsers);

        var ok = (OkObjectResult)await _sut.GetAll(CancellationToken.None);

        Assert.That(ok.StatusCode, Is.EqualTo(200));
    }

    [Test]
    public async Task GetAll_ReturnsSameListFromHandler()
    {
        _getAll.HandleAsync(Arg.Any<GetAllUsersQuery>(), Arg.Any<CancellationToken>())
               .Returns(StubUsers);

        var ok = (OkObjectResult)await _sut.GetAll(CancellationToken.None);

        Assert.That(ok.Value, Is.EqualTo(StubUsers));
    }

    [Test]
    public async Task GetAll_ReturnsExpectedCount()
    {
        _getAll.HandleAsync(Arg.Any<GetAllUsersQuery>(), Arg.Any<CancellationToken>())
               .Returns(StubUsers);

        var ok = (OkObjectResult)await _sut.GetAll(CancellationToken.None);
        var result = (List<UserDto>)ok.Value!;

        Assert.That(result, Has.Count.EqualTo(StubUsers.Count));
    }

    [Test]
    public async Task GetAll_HandlerReturnsEmptyList_ReturnsOkWithEmptyList()
    {
        _getAll.HandleAsync(Arg.Any<GetAllUsersQuery>(), Arg.Any<CancellationToken>())
               .Returns([]);

        var ok = (OkObjectResult)await _sut.GetAll(CancellationToken.None);
        var result = (List<UserDto>)ok.Value!;

        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task GetAll_CallsHandlerExactlyOnce()
    {
        _getAll.HandleAsync(Arg.Any<GetAllUsersQuery>(), Arg.Any<CancellationToken>())
               .Returns(StubUsers);

        await _sut.GetAll(CancellationToken.None);

        await _getAll.Received(1)
                     .HandleAsync(Arg.Any<GetAllUsersQuery>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GetAll_ForwardsCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        _getAll.HandleAsync(Arg.Any<GetAllUsersQuery>(), Arg.Any<CancellationToken>())
               .Returns(StubUsers);

        await _sut.GetAll(cts.Token);

        await _getAll.Received(1).HandleAsync(Arg.Any<GetAllUsersQuery>(), cts.Token);
    }

    [Test]
    public void GetAll_HandlerThrows_PropagatesException()
    {
        _getAll.HandleAsync(Arg.Any<GetAllUsersQuery>(), Arg.Any<CancellationToken>())
               .ThrowsAsync(new InvalidOperationException("DB error."));

        Assert.ThrowsAsync<InvalidOperationException>(() => _sut.GetAll(CancellationToken.None));
    }

    [Test]
    public void GetAll_CancellationRequested_ThrowsOperationCanceledException()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        _getAll.HandleAsync(Arg.Any<GetAllUsersQuery>(), Arg.Any<CancellationToken>())
               .ThrowsAsync(new OperationCanceledException());

        Assert.ThrowsAsync<OperationCanceledException>(() => _sut.GetAll(cts.Token));
    }

    // ══════════════════════════════════════════════
    // GET /api/users/{id}
    // ══════════════════════════════════════════════

    [Test]
    public async Task GetById_ReturnsOkObjectResult()
    {
        _getById.HandleAsync(Arg.Any<GetUserByIdQuery>(), Arg.Any<CancellationToken>())
                .Returns(StubUser);

        var result = await _sut.GetById(TargetUserId, CancellationToken.None);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
    }

    [Test]
    public async Task GetById_Returns200StatusCode()
    {
        _getById.HandleAsync(Arg.Any<GetUserByIdQuery>(), Arg.Any<CancellationToken>())
                .Returns(StubUser);

        var ok = (OkObjectResult)await _sut.GetById(TargetUserId, CancellationToken.None);

        Assert.That(ok.StatusCode, Is.EqualTo(200));
    }

    [Test]
    public async Task GetById_ReturnsSameUserFromHandler()
    {
        _getById.HandleAsync(Arg.Any<GetUserByIdQuery>(), Arg.Any<CancellationToken>())
                .Returns(StubUser);

        var ok = (OkObjectResult)await _sut.GetById(TargetUserId, CancellationToken.None);

        Assert.That(ok.Value, Is.EqualTo(StubUser));
    }

    [Test]
    public async Task GetById_PassesCorrectIdToQuery()
    {
        _getById.HandleAsync(Arg.Any<GetUserByIdQuery>(), Arg.Any<CancellationToken>())
                .Returns(StubUser);

        await _sut.GetById(TargetUserId, CancellationToken.None);

        await _getById.Received(1).HandleAsync(
            Arg.Is<GetUserByIdQuery>(q => q.Id == TargetUserId),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GetById_ForwardsCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        _getById.HandleAsync(Arg.Any<GetUserByIdQuery>(), Arg.Any<CancellationToken>())
                .Returns(StubUser);

        await _sut.GetById(TargetUserId, cts.Token);

        await _getById.Received(1).HandleAsync(Arg.Any<GetUserByIdQuery>(), cts.Token);
    }

    [Test]
    public void GetById_HandlerThrowsKeyNotFound_PropagatesException()
    {
        _getById.HandleAsync(Arg.Any<GetUserByIdQuery>(), Arg.Any<CancellationToken>())
                .ThrowsAsync(new KeyNotFoundException("User not found."));

        Assert.ThrowsAsync<KeyNotFoundException>(
            () => _sut.GetById(TargetUserId, CancellationToken.None));
    }

    [TestCase(1)]
    [TestCase(100)]
    [TestCase(int.MaxValue)]
    public async Task GetById_VariousIds_PassesCorrectIdToQuery(int id)
    {
        _getById.HandleAsync(Arg.Any<GetUserByIdQuery>(), Arg.Any<CancellationToken>())
                .Returns(StubUser);

        await _sut.GetById(id, CancellationToken.None);

        await _getById.Received(1).HandleAsync(
            Arg.Is<GetUserByIdQuery>(q => q.Id == id),
            Arg.Any<CancellationToken>());
    }

    // ══════════════════════════════════════════════
    // POST /api/users
    // ══════════════════════════════════════════════

    [Test]
    public async Task Create_ValidRequest_ReturnsCreatedAtActionResult()
    {
        var req = new CreateUserRequest("Eve New", "eve@example.com", "P@ss1!", "Salesperson", null);

        _create.HandleAsync(Arg.Any<CreateUserCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubCreatedUser);

        var result = await _sut.Create(req, CancellationToken.None);

        Assert.That(result, Is.InstanceOf<CreatedAtActionResult>());
    }

    [Test]
    public async Task Create_ValidRequest_Returns201StatusCode()
    {
        var req = new CreateUserRequest("Eve New", "eve@example.com", "P@ss1!", "Salesperson", null);

        _create.HandleAsync(Arg.Any<CreateUserCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubCreatedUser);

        var created = (CreatedAtActionResult)await _sut.Create(req, CancellationToken.None);

        Assert.That(created.StatusCode, Is.EqualTo(201));
    }

    [Test]
    public async Task Create_ValidRequest_ReturnsSameUserFromHandler()
    {
        var req = new CreateUserRequest("Eve New", "eve@example.com", "P@ss1!", "Salesperson", null);

        _create.HandleAsync(Arg.Any<CreateUserCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubCreatedUser);

        var created = (CreatedAtActionResult)await _sut.Create(req, CancellationToken.None);

        Assert.That(created.Value, Is.EqualTo(StubCreatedUser));
    }

    [Test]
    public async Task Create_RouteValueContainsNewUserId()
    {
        var req = new CreateUserRequest("Eve New", "eve@example.com", "P@ss1!", "Salesperson", null);

        _create.HandleAsync(Arg.Any<CreateUserCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubCreatedUser);

        var created = (CreatedAtActionResult)await _sut.Create(req, CancellationToken.None);

        Assert.That(created.RouteValues!["id"], Is.EqualTo(StubCreatedUser.Id));
    }

    [Test]
    public async Task Create_ActionNamePointsToGetById()
    {
        var req = new CreateUserRequest("Eve New", "eve@example.com", "P@ss1!", "Salesperson", null);

        _create.HandleAsync(Arg.Any<CreateUserCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubCreatedUser);

        var created = (CreatedAtActionResult)await _sut.Create(req, CancellationToken.None);

        Assert.That(created.ActionName, Is.EqualTo(nameof(_sut.GetById)));
    }

    [Test]
    public async Task Create_MapsAllFieldsToCommand()
    {
        var req = new CreateUserRequest("Eve New", "eve@example.com", "P@ss1!", "Salesperson", "GRP-1");

        _create.HandleAsync(Arg.Any<CreateUserCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubCreatedUser);

        await _sut.Create(req, CancellationToken.None);

        await _create.Received(1).HandleAsync(
            Arg.Is<CreateUserCommand>(c =>
                c.Name == "Eve New" &&
                c.Email == "eve@example.com" &&
                c.Password == "P@ss1!" &&
                c.Role == "Salesperson" &&
                c.GroupId == "GRP-1"),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Create_WithNullGroupId_MapsNullGroupIdToCommand()
    {
        var req = new CreateUserRequest("Eve New", "eve@example.com", "P@ss1!", "Salesperson", null);

        _create.HandleAsync(Arg.Any<CreateUserCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubCreatedUser);

        await _sut.Create(req, CancellationToken.None);

        await _create.Received(1).HandleAsync(
            Arg.Is<CreateUserCommand>(c => c.GroupId == null),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Create_ForwardsCancellationToken()
    {
        var req = new CreateUserRequest("Eve New", "eve@example.com", "P@ss1!", "Salesperson", null);
        using var cts = new CancellationTokenSource();

        _create.HandleAsync(Arg.Any<CreateUserCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubCreatedUser);

        await _sut.Create(req, cts.Token);

        await _create.Received(1).HandleAsync(Arg.Any<CreateUserCommand>(), cts.Token);
    }

    [Test]
    public async Task Create_CallsHandlerExactlyOnce()
    {
        var req = new CreateUserRequest("Eve New", "eve@example.com", "P@ss1!", "Salesperson", null);

        _create.HandleAsync(Arg.Any<CreateUserCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubCreatedUser);

        await _sut.Create(req, CancellationToken.None);

        await _create.Received(1)
                     .HandleAsync(Arg.Any<CreateUserCommand>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public void Create_HandlerThrows_PropagatesException()
    {
        var req = new CreateUserRequest("Eve New", "eve@example.com", "P@ss1!", "Salesperson", null);

        _create.HandleAsync(Arg.Any<CreateUserCommand>(), Arg.Any<CancellationToken>())
               .ThrowsAsync(new InvalidOperationException("Email already exists."));

        Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.Create(req, CancellationToken.None));
    }

    [Test]
    public void Create_CancellationRequested_ThrowsOperationCanceledException()
    {
        var req = new CreateUserRequest("Eve New", "eve@example.com", "P@ss1!", "Salesperson", null);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        _create.HandleAsync(Arg.Any<CreateUserCommand>(), Arg.Any<CancellationToken>())
               .ThrowsAsync(new OperationCanceledException());

        Assert.ThrowsAsync<OperationCanceledException>(
            () => _sut.Create(req, cts.Token));
    }

    // ══════════════════════════════════════════════
    // PUT /api/users/{id}
    // ══════════════════════════════════════════════

    [Test]
    public async Task Update_ValidRequest_ReturnsOkObjectResult()
    {
        var req = new UpdateUserRequest("Dave Updated", "SalesManager", "GRP-3", false);

        _update.HandleAsync(Arg.Any<UpdateUserCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubUpdatedUser);

        var result = await _sut.Update(TargetUserId, req, CancellationToken.None);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
    }

    [Test]
    public async Task Update_ValidRequest_Returns200StatusCode()
    {
        var req = new UpdateUserRequest("Dave Updated", "SalesManager", "GRP-3", false);

        _update.HandleAsync(Arg.Any<UpdateUserCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubUpdatedUser);

        var ok = (OkObjectResult)await _sut.Update(TargetUserId, req, CancellationToken.None);

        Assert.That(ok.StatusCode, Is.EqualTo(200));
    }

    [Test]
    public async Task Update_ValidRequest_ReturnsSameUserFromHandler()
    {
        var req = new UpdateUserRequest("Dave Updated", "SalesManager", "GRP-3", false);

        _update.HandleAsync(Arg.Any<UpdateUserCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubUpdatedUser);

        var ok = (OkObjectResult)await _sut.Update(TargetUserId, req, CancellationToken.None);

        Assert.That(ok.Value, Is.EqualTo(StubUpdatedUser));
    }

    [Test]
    public async Task Update_MapsAllFieldsToCommand()
    {
        var req = new UpdateUserRequest("Dave Updated", "SalesManager", "GRP-3", false);

        _update.HandleAsync(Arg.Any<UpdateUserCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubUpdatedUser);

        await _sut.Update(TargetUserId, req, CancellationToken.None);

        await _update.Received(1).HandleAsync(
            Arg.Is<UpdateUserCommand>(c =>
                c.Id == TargetUserId &&
                c.Name == "Dave Updated" &&
                c.Role == "SalesManager" &&
                c.GroupId == "GRP-3" &&
                c.IsActive == false),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Update_WithNullOptionalFields_MapsNullsToCommand()
    {
        var req = new UpdateUserRequest("Dave Updated", null, null, true);

        _update.HandleAsync(Arg.Any<UpdateUserCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubUpdatedUser);

        await _sut.Update(TargetUserId, req, CancellationToken.None);

        await _update.Received(1).HandleAsync(
            Arg.Is<UpdateUserCommand>(c => c.Role == null && c.GroupId == null),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Update_ForwardsCancellationToken()
    {
        var req = new UpdateUserRequest("Dave Updated", "SalesManager", "GRP-3", true);
        using var cts = new CancellationTokenSource();

        _update.HandleAsync(Arg.Any<UpdateUserCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubUpdatedUser);

        await _sut.Update(TargetUserId, req, cts.Token);

        await _update.Received(1).HandleAsync(Arg.Any<UpdateUserCommand>(), cts.Token);
    }

    [Test]
    public async Task Update_CallsHandlerExactlyOnce()
    {
        var req = new UpdateUserRequest("Dave Updated", "SalesManager", "GRP-3", true);

        _update.HandleAsync(Arg.Any<UpdateUserCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubUpdatedUser);

        await _sut.Update(TargetUserId, req, CancellationToken.None);

        await _update.Received(1)
                     .HandleAsync(Arg.Any<UpdateUserCommand>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public void Update_HandlerThrowsKeyNotFound_PropagatesException()
    {
        var req = new UpdateUserRequest("Dave Updated", "SalesManager", "GRP-3", true);

        _update.HandleAsync(Arg.Any<UpdateUserCommand>(), Arg.Any<CancellationToken>())
               .ThrowsAsync(new KeyNotFoundException("User not found."));

        Assert.ThrowsAsync<KeyNotFoundException>(
            () => _sut.Update(TargetUserId, req, CancellationToken.None));
    }

    [Test]
    public void Update_CancellationRequested_ThrowsOperationCanceledException()
    {
        var req = new UpdateUserRequest("Dave Updated", "SalesManager", "GRP-3", true);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        _update.HandleAsync(Arg.Any<UpdateUserCommand>(), Arg.Any<CancellationToken>())
               .ThrowsAsync(new OperationCanceledException());

        Assert.ThrowsAsync<OperationCanceledException>(
            () => _sut.Update(TargetUserId, req, cts.Token));
    }

    [TestCase(1)]
    [TestCase(50)]
    [TestCase(int.MaxValue)]
    public async Task Update_VariousIds_PassesCorrectIdToCommand(int id)
    {
        var req = new UpdateUserRequest("Name", "Admin", null, true);

        _update.HandleAsync(Arg.Any<UpdateUserCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubUpdatedUser);

        await _sut.Update(id, req, CancellationToken.None);

        await _update.Received(1).HandleAsync(
            Arg.Is<UpdateUserCommand>(c => c.Id == id),
            Arg.Any<CancellationToken>());
    }

    // ══════════════════════════════════════════════
    // PATCH /api/users/{id}/toggle-active
    // ══════════════════════════════════════════════

    [Test]
    public async Task ToggleActive_ReturnsOkObjectResult()
    {
        _toggle.HandleAsync(Arg.Any<ToggleUserActiveCommand>(), Arg.Any<CancellationToken>())
               .Returns(false);

        var result = await _sut.ToggleActive(TargetUserId, CancellationToken.None);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
    }

    [Test]
    public async Task ToggleActive_Returns200StatusCode()
    {
        _toggle.HandleAsync(Arg.Any<ToggleUserActiveCommand>(), Arg.Any<CancellationToken>())
               .Returns(true);

        var ok = (OkObjectResult)await _sut.ToggleActive(TargetUserId, CancellationToken.None);

        Assert.That(ok.StatusCode, Is.EqualTo(200));
    }

    [Test]
    public async Task ToggleActive_HandlerReturnsTrue_ResponseContainsTrueIsActive()
    {
        _toggle.HandleAsync(Arg.Any<ToggleUserActiveCommand>(), Arg.Any<CancellationToken>())
               .Returns(true);

        var ok = (OkObjectResult)await _sut.ToggleActive(TargetUserId, CancellationToken.None);
        var isActive = (bool)ok.Value!.GetType().GetProperty("isActive")!.GetValue(ok.Value)!;

        Assert.That(isActive, Is.True);
    }

    [Test]
    public async Task ToggleActive_HandlerReturnsFalse_ResponseContainsFalseIsActive()
    {
        _toggle.HandleAsync(Arg.Any<ToggleUserActiveCommand>(), Arg.Any<CancellationToken>())
               .Returns(false);

        var ok = (OkObjectResult)await _sut.ToggleActive(TargetUserId, CancellationToken.None);
        var isActive = (bool)ok.Value!.GetType().GetProperty("isActive")!.GetValue(ok.Value)!;

        Assert.That(isActive, Is.False);
    }

    [Test]
    public async Task ToggleActive_PassesTargetUserIdToCommand()
    {
        _toggle.HandleAsync(Arg.Any<ToggleUserActiveCommand>(), Arg.Any<CancellationToken>())
               .Returns(true);

        await _sut.ToggleActive(TargetUserId, CancellationToken.None);

        await _toggle.Received(1).HandleAsync(
            Arg.Is<ToggleUserActiveCommand>(c => c.Id == TargetUserId),
            Arg.Any<CancellationToken>());
    }

   

    [Test]
    public async Task ToggleActive_ForwardsCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        _toggle.HandleAsync(Arg.Any<ToggleUserActiveCommand>(), Arg.Any<CancellationToken>())
               .Returns(true);

        await _sut.ToggleActive(TargetUserId, cts.Token);

        await _toggle.Received(1).HandleAsync(Arg.Any<ToggleUserActiveCommand>(), cts.Token);
    }

    [Test]
    public async Task ToggleActive_CallsHandlerExactlyOnce()
    {
        _toggle.HandleAsync(Arg.Any<ToggleUserActiveCommand>(), Arg.Any<CancellationToken>())
               .Returns(true);

        await _sut.ToggleActive(TargetUserId, CancellationToken.None);

        await _toggle.Received(1)
                     .HandleAsync(Arg.Any<ToggleUserActiveCommand>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public void ToggleActive_HandlerThrows_PropagatesException()
    {
        _toggle.HandleAsync(Arg.Any<ToggleUserActiveCommand>(), Arg.Any<CancellationToken>())
               .ThrowsAsync(new KeyNotFoundException("User not found."));

        Assert.ThrowsAsync<KeyNotFoundException>(
            () => _sut.ToggleActive(TargetUserId, CancellationToken.None));
    }

    [Test]
    public void ToggleActive_CancellationRequested_ThrowsOperationCanceledException()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        _toggle.HandleAsync(Arg.Any<ToggleUserActiveCommand>(), Arg.Any<CancellationToken>())
               .ThrowsAsync(new OperationCanceledException());

        Assert.ThrowsAsync<OperationCanceledException>(
            () => _sut.ToggleActive(TargetUserId, cts.Token));
    }

    [TestCase(1)]
    [TestCase(50)]
    [TestCase(int.MaxValue)]
    public async Task ToggleActive_VariousIds_PassesCorrectTargetIdToCommand(int id)
    {
        _toggle.HandleAsync(Arg.Any<ToggleUserActiveCommand>(), Arg.Any<CancellationToken>())
               .Returns(true);

        await _sut.ToggleActive(id, CancellationToken.None);

        await _toggle.Received(1).HandleAsync(
            Arg.Is<ToggleUserActiveCommand>(c => c.Id == id),
            Arg.Any<CancellationToken>());
    }
}