using QuoteClean.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuoteClean.Domain.Interfaces
{
    public interface IMarginConfigRepository : IRepository<MarginConfig>
    {
        Task<MarginConfig?> GetGlobalAsync(CancellationToken ct = default);
        Task<MarginConfig?> GetByGroupAsync(string groupId, CancellationToken ct = default);
        Task<MarginConfig?> GetByUserIdAsync(int userId, CancellationToken ct = default);
    }
}
