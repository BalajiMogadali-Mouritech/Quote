using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;
using QuoteClean.Application.Abstractions;
using QuoteClean.Application.DTOs;
using QuoteClean.Application.Features.Customers.Queries;
using Quote.Server.Controllers;

namespace QuoteClean.Server.API.Tests.Controllers;

[TestFixture]
public sealed class CustomersControllerTests
{
    private IQueryHandler<GetCustomersQuery, List<CustomerDto>> _searchHandler;
    private CustomersController _sut;

    // ──────────────────────────────────────────────
    // Shared test data
    // ──────────────────────────────────────────────
    private static readonly List<CustomerDto> StubCustomers =
    [
        new(Id: 1, Name: "Acme Corp",    Address: "123 Main St",  ContactNo: "555-0001", IsExisting: true,  ContractDetails: "Annual contract"),
        new(Id: 2, Name: "Beta Ltd",     Address: "456 Oak Ave",  ContactNo: "555-0002", IsExisting: false, ContractDetails: null),
        new(Id: 3, Name: "Gamma Inc",    Address: "789 Pine Rd",  ContactNo: "555-0003", IsExisting: true,  ContractDetails: "Monthly contract"),
    ];

    [SetUp]
    public void SetUp()
    {
        _searchHandler = Substitute.For<IQueryHandler<GetCustomersQuery, List<CustomerDto>>>();
        _sut = new CustomersController(_searchHandler);
    }

    // ──────────────────────────────────────────────
    // Constructor
    // ──────────────────────────────────────────────

    [Test]
    public void Constructor_WithValidHandler_DoesNotThrow()
    {
        Assert.DoesNotThrow(() => new CustomersController(_searchHandler));
    }

    // ──────────────────────────────────────────────
    // Happy path – no filter
    // ──────────────────────────────────────────────

    [Test]
    public async Task Search_NullFilter_ReturnsOkObjectResult()
    {
        // Arrange
        _searchHandler
            .HandleAsync(Arg.Any<GetCustomersQuery>(), Arg.Any<CancellationToken>())
            .Returns(StubCustomers);

        // Act
        var result = await _sut.Search(search: null, CancellationToken.None);

        // Assert
        Assert.That(result, Is.InstanceOf<OkObjectResult>());
    }

    [Test]
    public async Task Search_NullFilter_Returns200StatusCode()
    {
        // Arrange
        _searchHandler
            .HandleAsync(Arg.Any<GetCustomersQuery>(), Arg.Any<CancellationToken>())
            .Returns(StubCustomers);

        // Act
        var ok = (OkObjectResult)await _sut.Search(search: null, CancellationToken.None);

        // Assert
        Assert.That(ok.StatusCode, Is.EqualTo(200));
    }

    [Test]
    public async Task Search_NullFilter_ReturnsAllCustomersFromHandler()
    {
        // Arrange
        _searchHandler
            .HandleAsync(Arg.Any<GetCustomersQuery>(), Arg.Any<CancellationToken>())
            .Returns(StubCustomers);

        // Act
        var ok = (OkObjectResult)await _sut.Search(search: null, CancellationToken.None);
        var result = (List<CustomerDto>)ok.Value!;

        // Assert
        Assert.That(result, Has.Count.EqualTo(StubCustomers.Count));
    }

    [Test]
    public async Task Search_NullFilter_ReturnsSameReferenceFromHandler()
    {
        // Arrange
        _searchHandler
            .HandleAsync(Arg.Any<GetCustomersQuery>(), Arg.Any<CancellationToken>())
            .Returns(StubCustomers);

        // Act
        var ok = (OkObjectResult)await _sut.Search(search: null, CancellationToken.None);

        // Assert
        Assert.That(ok.Value, Is.EqualTo(StubCustomers));
    }

    // ──────────────────────────────────────────────
    // Happy path – with search filter
    // ──────────────────────────────────────────────

    [Test]
    public async Task Search_WithFilter_ReturnsOkObjectResult()
    {
        // Arrange
        var filtered = StubCustomers.Where(c => c.Name.Contains("Acme")).ToList();

        _searchHandler
            .HandleAsync(Arg.Any<GetCustomersQuery>(), Arg.Any<CancellationToken>())
            .Returns(filtered);

        // Act
        var result = await _sut.Search(search: "Acme", CancellationToken.None);

        // Assert
        Assert.That(result, Is.InstanceOf<OkObjectResult>());
    }

    [Test]
    public async Task Search_WithFilter_ReturnsFilteredCustomers()
    {
        // Arrange
        var filtered = StubCustomers.Take(1).ToList();

        _searchHandler
            .HandleAsync(Arg.Any<GetCustomersQuery>(), Arg.Any<CancellationToken>())
            .Returns(filtered);

        // Act
        var ok = (OkObjectResult)await _sut.Search(search: "Acme", CancellationToken.None);
        var result = (List<CustomerDto>)ok.Value!;

        // Assert
        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].Name, Is.EqualTo("Acme Corp"));
    }

    [Test]
    public async Task Search_HandlerReturnsEmptyList_ReturnsOkWithEmptyList()
    {
        // Arrange
        _searchHandler
            .HandleAsync(Arg.Any<GetCustomersQuery>(), Arg.Any<CancellationToken>())
            .Returns([]);

        // Act
        var ok = (OkObjectResult)await _sut.Search(search: "nonexistent", CancellationToken.None);
        var result = (List<CustomerDto>)ok.Value!;

        // Assert
        Assert.That(result, Is.Empty);
    }

    // ──────────────────────────────────────────────
    // Query construction – param → query mapping
    // ──────────────────────────────────────────────

    [Test]
    public async Task Search_NullFilter_PassesNullSearchTermToQuery()
    {
        // Arrange
        _searchHandler
            .HandleAsync(Arg.Any<GetCustomersQuery>(), Arg.Any<CancellationToken>())
            .Returns(StubCustomers);

        // Act
        await _sut.Search(search: null, CancellationToken.None);

        // Assert
        await _searchHandler
            .Received(1)
            .HandleAsync(
                Arg.Is<GetCustomersQuery>(q => q.SearchTerm == null),
                Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Search_WithFilter_PassesSearchTermToQuery()
    {
        // Arrange
        const string term = "Acme";

        _searchHandler
            .HandleAsync(Arg.Any<GetCustomersQuery>(), Arg.Any<CancellationToken>())
            .Returns(StubCustomers);

        // Act
        await _sut.Search(search: term, CancellationToken.None);

        // Assert
        await _searchHandler
            .Received(1)
            .HandleAsync(
                Arg.Is<GetCustomersQuery>(q => q.SearchTerm == term),
                Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Search_ForwardsCancellationTokenToHandler()
    {
        // Arrange
        using var cts = new CancellationTokenSource();

        _searchHandler
            .HandleAsync(Arg.Any<GetCustomersQuery>(), Arg.Any<CancellationToken>())
            .Returns(StubCustomers);

        // Act
        await _sut.Search(search: null, cts.Token);

        // Assert
        await _searchHandler
            .Received(1)
            .HandleAsync(Arg.Any<GetCustomersQuery>(), cts.Token);
    }

    [Test]
    public async Task Search_CallsHandlerExactlyOnce()
    {
        // Arrange
        _searchHandler
            .HandleAsync(Arg.Any<GetCustomersQuery>(), Arg.Any<CancellationToken>())
            .Returns(StubCustomers);

        // Act
        await _sut.Search(search: null, CancellationToken.None);

        // Assert
        await _searchHandler
            .Received(1)
            .HandleAsync(Arg.Any<GetCustomersQuery>(), Arg.Any<CancellationToken>());
    }

    // ──────────────────────────────────────────────
    // CustomerDto field integrity
    // ──────────────────────────────────────────────

    [Test]
    public async Task Search_ReturnedCustomer_HasExpectedFields()
    {
        // Arrange
        var single = new List<CustomerDto>
        {
            new(Id: 10, Name: "Delta Co", Address: "1 Test Lane",
                ContactNo: "555-9999", IsExisting: true, ContractDetails: "Yearly")
        };

        _searchHandler
            .HandleAsync(Arg.Any<GetCustomersQuery>(), Arg.Any<CancellationToken>())
            .Returns(single);

        // Act
        var ok = (OkObjectResult)await _sut.Search(search: null, CancellationToken.None);
        var customer = ((List<CustomerDto>)ok.Value!)[0];

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(customer.Id, Is.EqualTo(10));
            Assert.That(customer.Name, Is.EqualTo("Delta Co"));
            Assert.That(customer.Address, Is.EqualTo("1 Test Lane"));
            Assert.That(customer.ContactNo, Is.EqualTo("555-9999"));
            Assert.That(customer.IsExisting, Is.True);
            Assert.That(customer.ContractDetails, Is.EqualTo("Yearly"));
        });
    }

    [Test]
    public async Task Search_CustomerWithNullContractDetails_ReturnsNullContractDetails()
    {
        // Arrange
        var customers = new List<CustomerDto>
        {
            new(Id: 2, Name: "Beta Ltd", Address: "456 Oak Ave",
                ContactNo: "555-0002", IsExisting: false, ContractDetails: null)
        };

        _searchHandler
            .HandleAsync(Arg.Any<GetCustomersQuery>(), Arg.Any<CancellationToken>())
            .Returns(customers);

        // Act
        var ok = (OkObjectResult)await _sut.Search(search: null, CancellationToken.None);
        var customer = ((List<CustomerDto>)ok.Value!)[0];

        // Assert
        Assert.That(customer.ContractDetails, Is.Null);
    }

    // ──────────────────────────────────────────────
    // Error / exception propagation
    // ──────────────────────────────────────────────

    [Test]
    public void Search_HandlerThrowsException_PropagatesException()
    {
        // Arrange
        _searchHandler
            .HandleAsync(Arg.Any<GetCustomersQuery>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Database error."));

        // Act & Assert
        Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.Search(search: null, CancellationToken.None));
    }

    [Test]
    public void Search_CancellationRequested_ThrowsOperationCanceledException()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        _searchHandler
            .HandleAsync(Arg.Any<GetCustomersQuery>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        Assert.ThrowsAsync<OperationCanceledException>(
            () => _sut.Search(search: null, cts.Token));
    }

    // ──────────────────────────────────────────────
    // Edge cases
    // ──────────────────────────────────────────────

    [TestCase("")]
    [TestCase("   ")]
    [TestCase("a")]
    public async Task Search_VariousSearchTerms_DelegatesToHandler(string term)
    {
        // Arrange
        _searchHandler
            .HandleAsync(Arg.Any<GetCustomersQuery>(), Arg.Any<CancellationToken>())
            .Returns(StubCustomers);

        // Act
        var result = await _sut.Search(search: term, CancellationToken.None);

        // Assert
        Assert.That(result, Is.InstanceOf<OkObjectResult>());

        await _searchHandler
            .Received(1)
            .HandleAsync(
                Arg.Is<GetCustomersQuery>(q => q.SearchTerm == term),
                Arg.Any<CancellationToken>());
    }
}