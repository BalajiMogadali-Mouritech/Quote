using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuoteClean.Application.Abstractions;
using QuoteClean.Application.DTOs;
using QuoteClean.Application.Features.Customers.Queries;
using QuoteClean.Application.Features.Quotes.Commands;
using QuoteClean.Application.Features.Quotes.Queries;

namespace Quote.Server.Controllers;

[Authorize]
[Route("api/customers")]
public sealed class CustomersController : ApiControllerBase
{
    private readonly IQueryHandler<GetCustomersQuery, List<CustomerDto>> _search;
    public CustomersController(IQueryHandler<GetCustomersQuery, List<CustomerDto>> search)
        => _search = search;

    [HttpGet]
    public async Task<IActionResult> Search(
        [FromQuery] string? search, CancellationToken ct)
        => Ok(await _search.HandleAsync(new GetCustomersQuery(search), ct));
}
