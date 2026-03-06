using QuoteClean.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuoteClean.Domain.Interfaces
{
    public interface IMasterComponentRepository : IRepository<MasterComponent>
    {
        Task<List<MasterComponent>> GetActiveAsync(CancellationToken ct = default);
    }
}
