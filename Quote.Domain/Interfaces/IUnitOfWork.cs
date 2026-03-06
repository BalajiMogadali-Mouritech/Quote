using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuoteClean.Domain.Interfaces
{
    public interface IUnitOfWork : IDisposable
    {
        IUserRepository Users { get; }
        IQuoteRepository Quotes { get; }
        ICustomerRepository Customers { get; }
        IMasterComponentRepository MasterComponents { get; }
        IMarginConfigRepository MarginConfigs { get; }
        IAuditLogRepository AuditLogs { get; }
        Task<int> CommitAsync(CancellationToken ct = default);
    }
}
