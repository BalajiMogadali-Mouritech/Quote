using QuoteClean.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuoteClean.Domain.Interfaces
{
    public interface IQuoteRepository : IRepository<Quote>
    {
        Task<Quote?> GetWithDetailsAsync(int id, CancellationToken ct = default);
        Task<List<Quote>> GetAllWithDetailsAsync(int? forUserId = null, CancellationToken ct = default);
        Task<List<Quote>> GetVersionFamilyAsync(int rootId, CancellationToken ct = default);
        Task<int> GetMaxVersionInFamilyAsync(int rootId, CancellationToken ct = default);
        Task<string> GenerateQuoteIdAsync(CancellationToken ct = default);
    }
}
