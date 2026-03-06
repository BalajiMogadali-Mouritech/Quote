using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;
using QuoteClean.Application.Abstractions;
using QuoteClean.Application.DTOs;
using QuoteClean.Application.Features.Quotes.Commands;
using QuoteClean.Application.Features.Quotes.Queries;
using Quote.Server.Controllers;

namespace QuoteClean.Server.API.Tests.Controllers;

[TestFixture]
public sealed class QuotesControllerTests
{
    // ── Handlers ──────────────────────────────────────────────────────────────
    private IQueryHandler<GetAllQuotesQuery, List<QuoteSummaryDto>> _getAll;
    private IQueryHandler<GetQuoteByIdQuery, QuoteDto> _getById;
    private IQueryHandler<GetVersionsQuery, VersionCompareDto> _getVersions;
    private IQueryHandler<GetQuoteMarginQuery, MarginInfoDto> _getMargin;
    private ICommandHandler<CreateQuoteCommand, QuoteDto> _create;
    private ICommandHandler<AddLineItemCommand, QuoteDto> _addItem;
    private ICommandHandler<RemoveLineItemCommand, QuoteDto> _removeItem;
    private ICommandHandler<CreateVersionCommand, QuoteDto> _createVersion;
    private ICommandHandler<FinalizeQuoteCommand, QuoteDto> _finalize;
    private ICommandHandler<SubmitQuoteCommand, QuoteDto> _submit;
    private ICommandHandler<ApproveQuoteCommand, QuoteDto> _approve;
    private ICommandHandler<ExportQuoteCommand, byte[]> _export;

    private QuotesController _sut;

    // ── Shared test data ──────────────────────────────────────────────────────
    private const int CurrentUserId = 99;
    private const string CurrentRole = "Salesperson";
    private const int QuoteId = 7;
    private const int ItemId = 3;

    private static readonly CustomerDto StubCustomer =
        new(Id: 1, Name: "Acme Corp", Address: "1 Main St",
            ContactNo: "555-0001", IsExisting: true, ContractDetails: null);

    private static readonly QuoteDto StubQuote = new(
        Id: QuoteId, QuoteId: "Q-0007", QuoteName: "Test Quote",
        Customer: StubCustomer, CreatedByName: "John",
        QuoteDate: new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        VersionNumber: 1, IsFinal: false,
        TotalCost: 1000m, MarginPercent: 20m, MarginLevel: "Standard",
        FinalPrice: 1200m, Status: "Draft",
        ApprovalNotes: null, ApprovedByName: null, ApprovedAt: null,
        LineItems: [], CreatedAt: new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc));

    private static readonly List<QuoteSummaryDto> StubQuoteSummaries =
    [
        new(Id: 1, QuoteId: "Q-0001", QuoteName: "Quote A", CustomerName: "Acme",
            VersionNumber: 1, IsFinal: false, TotalCost: 500m,
            MarginPercent: 10m, FinalPrice: 550m, Status: "Draft",
            CreatedByName: "Alice", CreatedAt: DateTime.UtcNow),
        new(Id: 2, QuoteId: "Q-0002", QuoteName: "Quote B", CustomerName: "Beta",
            VersionNumber: 2, IsFinal: true, TotalCost: 800m,
            MarginPercent: 15m, FinalPrice: 920m, Status: "Approved",
            CreatedByName: "Bob", CreatedAt: DateTime.UtcNow),
    ];

    private static readonly VersionCompareDto StubVersions = new(
        Versions:
        [
            new(Id: 1, QuoteId: "Q-0007", VersionNumber: 1, TotalCost: 1000m,
                MarginPercent: 20m, MarginLevel: "Standard", FinalPrice: 1200m,
                IsFinal: false, Status: "Draft"),
            new(Id: 2, QuoteId: "Q-0007", VersionNumber: 2, TotalCost: 1100m,
                MarginPercent: 22m, MarginLevel: "Premium",  FinalPrice: 1342m,
                IsFinal: true,  Status: "Approved"),
        ]);

    private static readonly MarginInfoDto StubMargin =
        new(MarginPercent: 20m, Level: "Standard", FinalPrice: 1200m);

    private static readonly byte[] StubExportBytes = [0x50, 0x4B, 0x03, 0x04];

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
        _getAll = Substitute.For<IQueryHandler<GetAllQuotesQuery, List<QuoteSummaryDto>>>();
        _getById = Substitute.For<IQueryHandler<GetQuoteByIdQuery, QuoteDto>>();
        _getVersions = Substitute.For<IQueryHandler<GetVersionsQuery, VersionCompareDto>>();
        _getMargin = Substitute.For<IQueryHandler<GetQuoteMarginQuery, MarginInfoDto>>();
        _create = Substitute.For<ICommandHandler<CreateQuoteCommand, QuoteDto>>();
        _addItem = Substitute.For<ICommandHandler<AddLineItemCommand, QuoteDto>>();
        _removeItem = Substitute.For<ICommandHandler<RemoveLineItemCommand, QuoteDto>>();
        _createVersion = Substitute.For<ICommandHandler<CreateVersionCommand, QuoteDto>>();
        _finalize = Substitute.For<ICommandHandler<FinalizeQuoteCommand, QuoteDto>>();
        _submit = Substitute.For<ICommandHandler<SubmitQuoteCommand, QuoteDto>>();
        _approve = Substitute.For<ICommandHandler<ApproveQuoteCommand, QuoteDto>>();
        _export = Substitute.For<ICommandHandler<ExportQuoteCommand, byte[]>>();

        _sut = new QuotesController(
            _getAll, _getById, _getVersions, _getMargin,
            _create, _addItem, _removeItem, _createVersion,
            _finalize, _submit, _approve, _export)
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
        Assert.DoesNotThrow(() => new QuotesController(
            _getAll, _getById, _getVersions, _getMargin,
            _create, _addItem, _removeItem, _createVersion,
            _finalize, _submit, _approve, _export));
    }

    // ══════════════════════════════════════════════
    // GET /api/quotes
    // ══════════════════════════════════════════════

    [Test]
    public async Task GetAll_ReturnsOkObjectResult()
    {
        _getAll.HandleAsync(Arg.Any<GetAllQuotesQuery>(), Arg.Any<CancellationToken>())
               .Returns(StubQuoteSummaries);

        var result = await _sut.GetAll(CancellationToken.None);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
    }

    [Test]
    public async Task GetAll_Returns200StatusCode()
    {
        _getAll.HandleAsync(Arg.Any<GetAllQuotesQuery>(), Arg.Any<CancellationToken>())
               .Returns(StubQuoteSummaries);

        var ok = (OkObjectResult)await _sut.GetAll(CancellationToken.None);

        Assert.That(ok.StatusCode, Is.EqualTo(200));
    }

    [Test]
    public async Task GetAll_ReturnsSameListFromHandler()
    {
        _getAll.HandleAsync(Arg.Any<GetAllQuotesQuery>(), Arg.Any<CancellationToken>())
               .Returns(StubQuoteSummaries);

        var ok = (OkObjectResult)await _sut.GetAll(CancellationToken.None);

        Assert.That(ok.Value, Is.EqualTo(StubQuoteSummaries));
    }

    

    [Test]
    public async Task GetAll_ForwardsCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        _getAll.HandleAsync(Arg.Any<GetAllQuotesQuery>(), Arg.Any<CancellationToken>())
               .Returns(StubQuoteSummaries);

        await _sut.GetAll(cts.Token);

        await _getAll.Received(1).HandleAsync(Arg.Any<GetAllQuotesQuery>(), cts.Token);
    }

    [Test]
    public void GetAll_HandlerThrows_PropagatesException()
    {
        _getAll.HandleAsync(Arg.Any<GetAllQuotesQuery>(), Arg.Any<CancellationToken>())
               .ThrowsAsync(new InvalidOperationException("DB error."));

        Assert.ThrowsAsync<InvalidOperationException>(() => _sut.GetAll(CancellationToken.None));
    }

    // ══════════════════════════════════════════════
    // GET /api/quotes/{id}
    // ══════════════════════════════════════════════

    [Test]
    public async Task GetById_ReturnsOkObjectResult()
    {
        _getById.HandleAsync(Arg.Any<GetQuoteByIdQuery>(), Arg.Any<CancellationToken>())
                .Returns(StubQuote);

        var result = await _sut.GetById(QuoteId, CancellationToken.None);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
    }

    [Test]
    public async Task GetById_ReturnsSameQuoteFromHandler()
    {
        _getById.HandleAsync(Arg.Any<GetQuoteByIdQuery>(), Arg.Any<CancellationToken>())
                .Returns(StubQuote);

        var ok = (OkObjectResult)await _sut.GetById(QuoteId, CancellationToken.None);

        Assert.That(ok.Value, Is.EqualTo(StubQuote));
    }

    

    [Test]
    public async Task GetById_ForwardsCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        _getById.HandleAsync(Arg.Any<GetQuoteByIdQuery>(), Arg.Any<CancellationToken>())
                .Returns(StubQuote);

        await _sut.GetById(QuoteId, cts.Token);

        await _getById.Received(1).HandleAsync(Arg.Any<GetQuoteByIdQuery>(), cts.Token);
    }

    [Test]
    public void GetById_HandlerThrows_PropagatesException()
    {
        _getById.HandleAsync(Arg.Any<GetQuoteByIdQuery>(), Arg.Any<CancellationToken>())
                .ThrowsAsync(new KeyNotFoundException("Quote not found."));

        Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.GetById(QuoteId, CancellationToken.None));
    }

    // ══════════════════════════════════════════════
    // GET /api/quotes/{id}/versions
    // ══════════════════════════════════════════════

    [Test]
    public async Task GetVersions_ReturnsOkObjectResult()
    {
        _getVersions.HandleAsync(Arg.Any<GetVersionsQuery>(), Arg.Any<CancellationToken>())
                    .Returns(StubVersions);

        var result = await _sut.GetVersions(QuoteId, CancellationToken.None);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
    }

    [Test]
    public async Task GetVersions_ReturnsSameVersionCompareFromHandler()
    {
        _getVersions.HandleAsync(Arg.Any<GetVersionsQuery>(), Arg.Any<CancellationToken>())
                    .Returns(StubVersions);

        var ok = (OkObjectResult)await _sut.GetVersions(QuoteId, CancellationToken.None);

        Assert.That(ok.Value, Is.EqualTo(StubVersions));
    }

    [Test]
    public async Task GetVersions_PassesCorrectIdToQuery()
    {
        _getVersions.HandleAsync(Arg.Any<GetVersionsQuery>(), Arg.Any<CancellationToken>())
                    .Returns(StubVersions);

        await _sut.GetVersions(QuoteId, CancellationToken.None);

        await _getVersions.Received(1).HandleAsync(
            Arg.Is<GetVersionsQuery>(q => q.QuoteId == QuoteId),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GetVersions_ForwardsCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        _getVersions.HandleAsync(Arg.Any<GetVersionsQuery>(), Arg.Any<CancellationToken>())
                    .Returns(StubVersions);

        await _sut.GetVersions(QuoteId, cts.Token);

        await _getVersions.Received(1).HandleAsync(Arg.Any<GetVersionsQuery>(), cts.Token);
    }

    // ══════════════════════════════════════════════
    // GET /api/quotes/{id}/margin
    // ══════════════════════════════════════════════

    [Test]
    public async Task GetMargin_ReturnsOkObjectResult()
    {
        _getMargin.HandleAsync(Arg.Any<GetQuoteMarginQuery>(), Arg.Any<CancellationToken>())
                  .Returns(StubMargin);

        var result = await _sut.GetMargin(QuoteId, CancellationToken.None);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
    }

    [Test]
    public async Task GetMargin_ReturnsSameMarginInfoFromHandler()
    {
        _getMargin.HandleAsync(Arg.Any<GetQuoteMarginQuery>(), Arg.Any<CancellationToken>())
                  .Returns(StubMargin);

        var ok = (OkObjectResult)await _sut.GetMargin(QuoteId, CancellationToken.None);

        Assert.That(ok.Value, Is.EqualTo(StubMargin));
    }

    [Test]
    public async Task GetMargin_PassesCorrectIdToQuery()
    {
        _getMargin.HandleAsync(Arg.Any<GetQuoteMarginQuery>(), Arg.Any<CancellationToken>())
                  .Returns(StubMargin);

        await _sut.GetMargin(QuoteId, CancellationToken.None);

        await _getMargin.Received(1).HandleAsync(
            Arg.Is<GetQuoteMarginQuery>(q => q.QuoteId == QuoteId),
            Arg.Any<CancellationToken>());
    }

    // ══════════════════════════════════════════════
    // POST /api/quotes
    // ══════════════════════════════════════════════

    [Test]
    public async Task Create_ValidRequest_ReturnsCreatedAtActionResult()
    {
        var req = new CreateQuoteRequest("Test Quote",
            new DateTime(2025, 6, 1, 0, 0, 0, DateTimeKind.Utc), 1, null);

        _create.HandleAsync(Arg.Any<CreateQuoteCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubQuote);

        var result = await _sut.Create(req, CancellationToken.None);

        Assert.That(result, Is.InstanceOf<CreatedAtActionResult>());
    }

    [Test]
    public async Task Create_ValidRequest_Returns201StatusCode()
    {
        var req = new CreateQuoteRequest("Test Quote",
            new DateTime(2025, 6, 1, 0, 0, 0, DateTimeKind.Utc), 1, null);

        _create.HandleAsync(Arg.Any<CreateQuoteCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubQuote);

        var created = (CreatedAtActionResult)await _sut.Create(req, CancellationToken.None);

        Assert.That(created.StatusCode, Is.EqualTo(201));
    }

    [Test]
    public async Task Create_ValidRequest_ReturnsSameQuoteFromHandler()
    {
        var req = new CreateQuoteRequest("Test Quote",
            new DateTime(2025, 6, 1, 0, 0, 0, DateTimeKind.Utc), 1, null);

        _create.HandleAsync(Arg.Any<CreateQuoteCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubQuote);

        var created = (CreatedAtActionResult)await _sut.Create(req, CancellationToken.None);

        Assert.That(created.Value, Is.EqualTo(StubQuote));
    }

    [Test]
    public async Task Create_RouteValueContainsNewQuoteId()
    {
        var req = new CreateQuoteRequest("Test Quote",
            new DateTime(2025, 6, 1, 0, 0, 0, DateTimeKind.Utc), 1, null);

        _create.HandleAsync(Arg.Any<CreateQuoteCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubQuote);

        var created = (CreatedAtActionResult)await _sut.Create(req, CancellationToken.None);

        Assert.That(created.RouteValues!["id"], Is.EqualTo(StubQuote.Id));
    }

    [Test]
    public async Task Create_ActionNamePointsToGetById()
    {
        var req = new CreateQuoteRequest("Test Quote",
            new DateTime(2025, 6, 1, 0, 0, 0, DateTimeKind.Utc), 1, null);

        _create.HandleAsync(Arg.Any<CreateQuoteCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubQuote);

        var created = (CreatedAtActionResult)await _sut.Create(req, CancellationToken.None);

        Assert.That(created.ActionName, Is.EqualTo(nameof(_sut.GetById)));
    }

   

    [Test]
    public async Task Create_WithNewCustomer_MapsNewCustomerToCommand()
    {
        var newCustomer = new CreateCustomerRequest("New Co", "1 St", "555", false, null);
        var req = new CreateQuoteRequest("New Quote",
            DateTime.UtcNow, 0, newCustomer);

        _create.HandleAsync(Arg.Any<CreateQuoteCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubQuote);

        await _sut.Create(req, CancellationToken.None);

        await _create.Received(1).HandleAsync(
            Arg.Is<CreateQuoteCommand>(c => c.NewCustomer == newCustomer),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Create_ForwardsCancellationToken()
    {
        var req = new CreateQuoteRequest("Test Quote", DateTime.UtcNow, 1, null);
        using var cts = new CancellationTokenSource();

        _create.HandleAsync(Arg.Any<CreateQuoteCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubQuote);

        await _sut.Create(req, cts.Token);

        await _create.Received(1).HandleAsync(Arg.Any<CreateQuoteCommand>(), cts.Token);
    }

    [Test]
    public void Create_HandlerThrows_PropagatesException()
    {
        var req = new CreateQuoteRequest("Test Quote", DateTime.UtcNow, 1, null);

        _create.HandleAsync(Arg.Any<CreateQuoteCommand>(), Arg.Any<CancellationToken>())
               .ThrowsAsync(new InvalidOperationException("Create failed."));

        Assert.ThrowsAsync<InvalidOperationException>(() => _sut.Create(req, CancellationToken.None));
    }

    // ══════════════════════════════════════════════
    // POST /api/quotes/{id}/line-items
    // ══════════════════════════════════════════════

    [Test]
    public async Task AddLineItem_ReturnsOkObjectResult()
    {
        var req = new AddLineItemRequest("Labour", "Description", 100m, null);

        _addItem.HandleAsync(Arg.Any<AddLineItemCommand>(), Arg.Any<CancellationToken>())
                .Returns(StubQuote);

        var result = await _sut.AddLineItem(QuoteId, req, CancellationToken.None);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
    }

    [Test]
    public async Task AddLineItem_ReturnsSameQuoteFromHandler()
    {
        var req = new AddLineItemRequest("Labour", "Description", 100m, null);

        _addItem.HandleAsync(Arg.Any<AddLineItemCommand>(), Arg.Any<CancellationToken>())
                .Returns(StubQuote);

        var ok = (OkObjectResult)await _sut.AddLineItem(QuoteId, req, CancellationToken.None);

        Assert.That(ok.Value, Is.EqualTo(StubQuote));
    }

    

    [Test]
    public async Task AddLineItem_ForwardsCancellationToken()
    {
        var req = new AddLineItemRequest("Labour", "Desc", 100m, null);
        using var cts = new CancellationTokenSource();

        _addItem.HandleAsync(Arg.Any<AddLineItemCommand>(), Arg.Any<CancellationToken>())
                .Returns(StubQuote);

        await _sut.AddLineItem(QuoteId, req, cts.Token);

        await _addItem.Received(1).HandleAsync(Arg.Any<AddLineItemCommand>(), cts.Token);
    }

    [Test]
    public void AddLineItem_HandlerThrows_PropagatesException()
    {
        var req = new AddLineItemRequest("Labour", "Desc", 100m, null);

        _addItem.HandleAsync(Arg.Any<AddLineItemCommand>(), Arg.Any<CancellationToken>())
                .ThrowsAsync(new InvalidOperationException("Add failed."));

        Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.AddLineItem(QuoteId, req, CancellationToken.None));
    }

    // ══════════════════════════════════════════════
    // DELETE /api/quotes/{id}/line-items/{itemId}
    // ══════════════════════════════════════════════

    [Test]
    public async Task RemoveLineItem_ReturnsOkObjectResult()
    {
        _removeItem.HandleAsync(Arg.Any<RemoveLineItemCommand>(), Arg.Any<CancellationToken>())
                   .Returns(StubQuote);

        var result = await _sut.RemoveLineItem(QuoteId, ItemId, CancellationToken.None);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
    }

    [Test]
    public async Task RemoveLineItem_ReturnsSameQuoteFromHandler()
    {
        _removeItem.HandleAsync(Arg.Any<RemoveLineItemCommand>(), Arg.Any<CancellationToken>())
                   .Returns(StubQuote);

        var ok = (OkObjectResult)await _sut.RemoveLineItem(QuoteId, ItemId, CancellationToken.None);

        Assert.That(ok.Value, Is.EqualTo(StubQuote));
    }

    

    [Test]
    public async Task RemoveLineItem_ForwardsCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        _removeItem.HandleAsync(Arg.Any<RemoveLineItemCommand>(), Arg.Any<CancellationToken>())
                   .Returns(StubQuote);

        await _sut.RemoveLineItem(QuoteId, ItemId, cts.Token);

        await _removeItem.Received(1).HandleAsync(Arg.Any<RemoveLineItemCommand>(), cts.Token);
    }

    [Test]
    public void RemoveLineItem_HandlerThrows_PropagatesException()
    {
        _removeItem.HandleAsync(Arg.Any<RemoveLineItemCommand>(), Arg.Any<CancellationToken>())
                   .ThrowsAsync(new KeyNotFoundException("Line item not found."));

        Assert.ThrowsAsync<KeyNotFoundException>(
            () => _sut.RemoveLineItem(QuoteId, ItemId, CancellationToken.None));
    }

    // ══════════════════════════════════════════════
    // POST /api/quotes/{id}/versions
    // ══════════════════════════════════════════════

    [Test]
    public async Task CreateVersion_ReturnsCreatedAtActionResult()
    {
        _createVersion.HandleAsync(Arg.Any<CreateVersionCommand>(), Arg.Any<CancellationToken>())
                      .Returns(StubQuote);

        var result = await _sut.CreateVersion(QuoteId, CancellationToken.None);

        Assert.That(result, Is.InstanceOf<CreatedAtActionResult>());
    }

    [Test]
    public async Task CreateVersion_Returns201StatusCode()
    {
        _createVersion.HandleAsync(Arg.Any<CreateVersionCommand>(), Arg.Any<CancellationToken>())
                      .Returns(StubQuote);

        var created = (CreatedAtActionResult)await _sut.CreateVersion(QuoteId, CancellationToken.None);

        Assert.That(created.StatusCode, Is.EqualTo(201));
    }

    [Test]
    public async Task CreateVersion_RouteValueContainsNewQuoteId()
    {
        _createVersion.HandleAsync(Arg.Any<CreateVersionCommand>(), Arg.Any<CancellationToken>())
                      .Returns(StubQuote);

        var created = (CreatedAtActionResult)await _sut.CreateVersion(QuoteId, CancellationToken.None);

        Assert.That(created.RouteValues!["id"], Is.EqualTo(StubQuote.Id));
    }

    [Test]
    public async Task CreateVersion_ActionNamePointsToGetById()
    {
        _createVersion.HandleAsync(Arg.Any<CreateVersionCommand>(), Arg.Any<CancellationToken>())
                      .Returns(StubQuote);

        var created = (CreatedAtActionResult)await _sut.CreateVersion(QuoteId, CancellationToken.None);

        Assert.That(created.ActionName, Is.EqualTo(nameof(_sut.GetById)));
    }

    

    [Test]
    public async Task CreateVersion_ForwardsCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        _createVersion.HandleAsync(Arg.Any<CreateVersionCommand>(), Arg.Any<CancellationToken>())
                      .Returns(StubQuote);

        await _sut.CreateVersion(QuoteId, cts.Token);

        await _createVersion.Received(1).HandleAsync(Arg.Any<CreateVersionCommand>(), cts.Token);
    }

    // ══════════════════════════════════════════════
    // PATCH /api/quotes/{id}/finalize
    // ══════════════════════════════════════════════

    [Test]
    public async Task Finalize_ReturnsOkObjectResult()
    {
        _finalize.HandleAsync(Arg.Any<FinalizeQuoteCommand>(), Arg.Any<CancellationToken>())
                 .Returns(StubQuote);

        var result = await _sut.Finalize(QuoteId, CancellationToken.None);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
    }

    [Test]
    public async Task Finalize_ReturnsSameQuoteFromHandler()
    {
        _finalize.HandleAsync(Arg.Any<FinalizeQuoteCommand>(), Arg.Any<CancellationToken>())
                 .Returns(StubQuote);

        var ok = (OkObjectResult)await _sut.Finalize(QuoteId, CancellationToken.None);

        Assert.That(ok.Value, Is.EqualTo(StubQuote));
    }

   

    [Test]
    public async Task Finalize_ForwardsCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        _finalize.HandleAsync(Arg.Any<FinalizeQuoteCommand>(), Arg.Any<CancellationToken>())
                 .Returns(StubQuote);

        await _sut.Finalize(QuoteId, cts.Token);

        await _finalize.Received(1).HandleAsync(Arg.Any<FinalizeQuoteCommand>(), cts.Token);
    }

    [Test]
    public void Finalize_HandlerThrows_PropagatesException()
    {
        _finalize.HandleAsync(Arg.Any<FinalizeQuoteCommand>(), Arg.Any<CancellationToken>())
                 .ThrowsAsync(new InvalidOperationException("Already finalized."));

        Assert.ThrowsAsync<InvalidOperationException>(() => _sut.Finalize(QuoteId, CancellationToken.None));
    }

    // ══════════════════════════════════════════════
    // PATCH /api/quotes/{id}/submit
    // ══════════════════════════════════════════════

    [Test]
    public async Task Submit_ReturnsOkObjectResult()
    {
        _submit.HandleAsync(Arg.Any<SubmitQuoteCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubQuote);

        var result = await _sut.Submit(QuoteId, CancellationToken.None);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
    }

    [Test]
    public async Task Submit_ReturnsSameQuoteFromHandler()
    {
        _submit.HandleAsync(Arg.Any<SubmitQuoteCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubQuote);

        var ok = (OkObjectResult)await _sut.Submit(QuoteId, CancellationToken.None);

        Assert.That(ok.Value, Is.EqualTo(StubQuote));
    }

   

    [Test]
    public async Task Submit_ForwardsCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        _submit.HandleAsync(Arg.Any<SubmitQuoteCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubQuote);

        await _sut.Submit(QuoteId, cts.Token);

        await _submit.Received(1).HandleAsync(Arg.Any<SubmitQuoteCommand>(), cts.Token);
    }

    [Test]
    public void Submit_HandlerThrows_PropagatesException()
    {
        _submit.HandleAsync(Arg.Any<SubmitQuoteCommand>(), Arg.Any<CancellationToken>())
               .ThrowsAsync(new InvalidOperationException("Not finalized."));

        Assert.ThrowsAsync<InvalidOperationException>(() => _sut.Submit(QuoteId, CancellationToken.None));
    }

    // ══════════════════════════════════════════════
    // PATCH /api/quotes/{id}/approve
    // ══════════════════════════════════════════════

    [Test]
    public async Task Approve_ReturnsOkObjectResult()
    {
        var req = new ApprovalRequest("Approve", "LGTM");

        _approve.HandleAsync(Arg.Any<ApproveQuoteCommand>(), Arg.Any<CancellationToken>())
                .Returns(StubQuote);

        var result = await _sut.Approve(QuoteId, req, CancellationToken.None);

        Assert.That(result, Is.InstanceOf<OkObjectResult>());
    }

    [Test]
    public async Task Approve_ReturnsSameQuoteFromHandler()
    {
        var req = new ApprovalRequest("Approve", "LGTM");

        _approve.HandleAsync(Arg.Any<ApproveQuoteCommand>(), Arg.Any<CancellationToken>())
                .Returns(StubQuote);

        var ok = (OkObjectResult)await _sut.Approve(QuoteId, req, CancellationToken.None);

        Assert.That(ok.Value, Is.EqualTo(StubQuote));
    }

   

    [Test]
    public async Task Approve_WithNullNotes_MapsNullNotesToCommand()
    {
        var req = new ApprovalRequest("Reject", null);

        _approve.HandleAsync(Arg.Any<ApproveQuoteCommand>(), Arg.Any<CancellationToken>())
                .Returns(StubQuote);

        await _sut.Approve(QuoteId, req, CancellationToken.None);

        await _approve.Received(1).HandleAsync(
            Arg.Is<ApproveQuoteCommand>(c => c.Notes == null),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Approve_ForwardsCancellationToken()
    {
        var req = new ApprovalRequest("Approve", null);
        using var cts = new CancellationTokenSource();

        _approve.HandleAsync(Arg.Any<ApproveQuoteCommand>(), Arg.Any<CancellationToken>())
                .Returns(StubQuote);

        await _sut.Approve(QuoteId, req, cts.Token);

        await _approve.Received(1).HandleAsync(Arg.Any<ApproveQuoteCommand>(), cts.Token);
    }

    [Test]
    public void Approve_HandlerThrows_PropagatesException()
    {
        var req = new ApprovalRequest("Approve", null);

        _approve.HandleAsync(Arg.Any<ApproveQuoteCommand>(), Arg.Any<CancellationToken>())
                .ThrowsAsync(new UnauthorizedAccessException("Not a manager."));

        Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _sut.Approve(QuoteId, req, CancellationToken.None));
    }

    // ══════════════════════════════════════════════
    // GET /api/quotes/{id}/export
    // ══════════════════════════════════════════════

    [Test]
    public async Task Export_ReturnsFileContentResult()
    {
        _export.HandleAsync(Arg.Any<ExportQuoteCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubExportBytes);

        var result = await _sut.Export(QuoteId, CancellationToken.None);

        Assert.That(result, Is.InstanceOf<FileContentResult>());
    }

    [Test]
    public async Task Export_ReturnsCorrectContentType()
    {
        _export.HandleAsync(Arg.Any<ExportQuoteCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubExportBytes);

        var file = (FileContentResult)await _sut.Export(QuoteId, CancellationToken.None);

        Assert.That(file.ContentType,
            Is.EqualTo("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"));
    }

    [Test]
    public async Task Export_ReturnsCorrectFileName()
    {
        _export.HandleAsync(Arg.Any<ExportQuoteCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubExportBytes);

        var file = (FileContentResult)await _sut.Export(QuoteId, CancellationToken.None);

        Assert.That(file.FileDownloadName, Is.EqualTo($"Quote-{QuoteId}.xlsx"));
    }

    [Test]
    public async Task Export_ReturnsSameBytesFromHandler()
    {
        _export.HandleAsync(Arg.Any<ExportQuoteCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubExportBytes);

        var file = (FileContentResult)await _sut.Export(QuoteId, CancellationToken.None);

        Assert.That(file.FileContents, Is.EqualTo(StubExportBytes));
    }

   

    [Test]
    public async Task Export_ForwardsCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        _export.HandleAsync(Arg.Any<ExportQuoteCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubExportBytes);

        await _sut.Export(QuoteId, cts.Token);

        await _export.Received(1).HandleAsync(Arg.Any<ExportQuoteCommand>(), cts.Token);
    }

    [Test]
    public void Export_HandlerThrows_PropagatesException()
    {
        _export.HandleAsync(Arg.Any<ExportQuoteCommand>(), Arg.Any<CancellationToken>())
               .ThrowsAsync(new InvalidOperationException("Export failed."));

        Assert.ThrowsAsync<InvalidOperationException>(() => _sut.Export(QuoteId, CancellationToken.None));
    }

    [TestCase(1)]
    [TestCase(42)]
    [TestCase(999)]
    public async Task Export_VariousIds_FileNameContainsCorrectId(int id)
    {
        _export.HandleAsync(Arg.Any<ExportQuoteCommand>(), Arg.Any<CancellationToken>())
               .Returns(StubExportBytes);

        var file = (FileContentResult)await _sut.Export(id, CancellationToken.None);

        Assert.That(file.FileDownloadName, Is.EqualTo($"Quote-{id}.xlsx"));
    }
}