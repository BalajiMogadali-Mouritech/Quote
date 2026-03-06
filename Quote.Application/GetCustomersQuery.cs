using QuoteClean.Application.Abstractions;
using QuoteClean.Application.Common;
using QuoteClean.Application.DTOs;
using QuoteClean.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuoteClean.Application.Features.Customers.Queries;


public sealed record GetCustomersQuery(string? SearchTerm) : IQuery<List<CustomerDto>>;

public sealed class GetCustomersHandler
    : IQueryHandler<GetCustomersQuery, List<CustomerDto>>
{
    private readonly IUnitOfWork _uow;
    public GetCustomersHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<List<CustomerDto>> HandleAsync(
        GetCustomersQuery q, CancellationToken ct = default)
    {
        var customers = await _uow.Customers.SearchAsync(q.SearchTerm, ct);
        return customers.Select(Mapper.ToDto).ToList();
    }
}
