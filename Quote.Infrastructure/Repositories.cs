using Microsoft.EntityFrameworkCore;
using QuoteClean.Domain.Entities;
using QuoteClean.Domain.Enums;
using QuoteClean.Domain.Interfaces;
using QuoteClean.Infrastructure.Persistence;

namespace QuoteClean.Infrastructure.Persistence.Repositories;


// ── Generic base ──────────────────────────────────────────────────────────────
internal abstract class Repository<T> : IRepository<T>
    where T : BaseEntity
{
    protected readonly AppDbContext Db;
    protected Repository(AppDbContext db) => Db = db;

    public virtual async Task<T?> GetByIdAsync(int id, CancellationToken ct = default)
        => await Db.Set<T>().FindAsync(new object[] { id }, ct);

    public virtual async Task<List<T>> GetAllAsync(CancellationToken ct = default)
        => await Db.Set<T>().ToListAsync(ct);

    public async Task AddAsync(T entity, CancellationToken ct = default)
        => await Db.Set<T>().AddAsync(entity, ct);

    public void Update(T entity) => Db.Set<T>().Update(entity);

    public void Remove(T entity) => Db.Set<T>().Remove(entity);
}

// ── User repository ───────────────────────────────────────────────────────────
internal sealed class UserRepository : Repository<User>, IUserRepository
{
    public UserRepository(AppDbContext db) : base(db) { }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken ct = default)
        => await Db.Users
            .FirstOrDefaultAsync(u => u.Email == email.ToLowerInvariant(), ct);

    public async Task<bool> EmailExistsAsync(string email, int? excludeId = null,
        CancellationToken ct = default)
        => await Db.Users.AnyAsync(u =>
            u.Email == email.ToLowerInvariant() &&
            (excludeId == null || u.Id != excludeId), ct);
}

// ── Quote repository ──────────────────────────────────────────────────────────
internal sealed class QuoteRepository : Repository<QuoteClean.Domain.Entities.Quote>, IQuoteRepository
{
    private static readonly SemaphoreSlim _idLock = new(1, 1);

    public QuoteRepository(AppDbContext db) : base(db) { }

    private IQueryable<QuoteClean.Domain.Entities.Quote> WithDetails() =>
        Db.Quotes
          .Include(q => q.Customer)
          .Include(q => q.CreatedBy)
          .Include(q => q.ApprovedBy)
          .Include(q => q.LineItems)
              .ThenInclude(li => li.MasterComponent);

    public async Task<QuoteClean.Domain.Entities.Quote?> GetWithDetailsAsync(int id, CancellationToken ct = default)
        => await WithDetails().FirstOrDefaultAsync(q => q.Id == id, ct);

    public async Task<List<QuoteClean.Domain.Entities.Quote>> GetAllWithDetailsAsync(
        int? forUserId = null, CancellationToken ct = default)
    {
        var q = WithDetails().AsQueryable();
        if (forUserId.HasValue)
            q = q.Where(x => x.CreatedByUserId == forUserId.Value);
        return await q.OrderByDescending(x => x.CreatedAt).ToListAsync(ct);
    }

    public async Task<List<QuoteClean.Domain.Entities.Quote>> GetVersionFamilyAsync(int rootId, CancellationToken ct = default)
        => await WithDetails()
            .Where(q => q.Id == rootId || q.ParentQuoteId == rootId)
            .OrderBy(q => q.VersionNumber)
            .ToListAsync(ct);

    public async Task<int> GetMaxVersionInFamilyAsync(int rootId, CancellationToken ct = default)
        => await Db.Quotes
            .Where(q => q.Id == rootId || q.ParentQuoteId == rootId)
            .MaxAsync(q => q.VersionNumber, ct);

    public async Task<string> GenerateQuoteIdAsync(CancellationToken ct = default)
    {
        await _idLock.WaitAsync(ct);
        try
        {
            var year = DateTime.UtcNow.Year;
            var count = await Db.Quotes
                .CountAsync(q => q.QuoteId.StartsWith($"QT-{year}-"), ct) + 1;
            return $"QT-{year}-{count:D4}";
        }
        finally { _idLock.Release(); }
    }
}

// ── Customer repository ───────────────────────────────────────────────────────
internal sealed class CustomerRepository : Repository<Customer>, ICustomerRepository
{
    public CustomerRepository(AppDbContext db) : base(db) { }

    public async Task<List<Customer>> SearchAsync(string? term, CancellationToken ct = default)
    {
        var q = Db.Customers.AsQueryable();
        if (!string.IsNullOrWhiteSpace(term))
            q = q.Where(c => c.Name.Contains(term) || c.ContactNo.Contains(term));
        return await q.OrderBy(c => c.Name).ToListAsync(ct);
    }
}

// ── MasterComponent repository ────────────────────────────────────────────────
internal sealed class MasterComponentRepository
    : Repository<MasterComponent>, IMasterComponentRepository
{
    public MasterComponentRepository(AppDbContext db) : base(db) { }

    public async Task<List<MasterComponent>> GetActiveAsync(CancellationToken ct = default)
        => await Db.MasterComponents.Where(m => m.IsActive).ToListAsync(ct);
}

// ── MarginConfig repository ───────────────────────────────────────────────────
internal sealed class MarginConfigRepository
    : Repository<MarginConfig>, IMarginConfigRepository
{
    public MarginConfigRepository(AppDbContext db) : base(db) { }

    public async Task<MarginConfig?> GetGlobalAsync(CancellationToken ct = default)
        => await Db.MarginConfigs
            .FirstOrDefaultAsync(m => m.Level == MarginLevel.Global, ct);

    public async Task<MarginConfig?> GetByGroupAsync(string groupId, CancellationToken ct = default)
        => await Db.MarginConfigs
            .FirstOrDefaultAsync(m => m.Level == MarginLevel.Group && m.GroupId == groupId, ct);

    public async Task<MarginConfig?> GetByUserIdAsync(int userId, CancellationToken ct = default)
        => await Db.MarginConfigs
            .FirstOrDefaultAsync(m => m.Level == MarginLevel.Individual && m.UserId == userId, ct);
}

// ── AuditLog repository ───────────────────────────────────────────────────────
internal sealed class AuditLogRepository : Repository<AuditLog>, IAuditLogRepository
{
    public AuditLogRepository(AppDbContext db) : base(db) { }
}


