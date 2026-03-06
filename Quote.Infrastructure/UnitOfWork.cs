using QuoteClean.Domain.Interfaces;
using QuoteClean.Infrastructure.Persistence.Repositories;

namespace QuoteClean.Infrastructure.Persistence;

internal sealed class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _db;

    private IUserRepository? _users;
    private IQuoteRepository? _quotes;
    private ICustomerRepository? _customers;
    private IMasterComponentRepository? _masterComponents;
    private IMarginConfigRepository? _marginConfigs;
    private IAuditLogRepository? _auditLogs;

    public UnitOfWork(AppDbContext db) => _db = db;

    public IUserRepository Users
        => _users ??= new UserRepository(_db);

    public IQuoteRepository Quotes
        => _quotes ??= new QuoteRepository(_db);

    public ICustomerRepository Customers
        => _customers ??= new CustomerRepository(_db);

    public IMasterComponentRepository MasterComponents
        => _masterComponents ??= new MasterComponentRepository(_db);

    public IMarginConfigRepository MarginConfigs
        => _marginConfigs ??= new MarginConfigRepository(_db);

    public IAuditLogRepository AuditLogs
        => _auditLogs ??= new AuditLogRepository(_db);

    public async Task<int> CommitAsync(CancellationToken ct = default)
        => await _db.SaveChangesAsync(ct);

    public void Dispose() => _db.Dispose();
}
