using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuoteClean.Domain.Entities
{
    public class QuoteLineItem : BaseEntity
    {
        public int QuoteId { get; private set; }
        public string ComponentType { get; private set; } = string.Empty;
        public string Description { get; private set; } = string.Empty;
        public decimal Cost { get; private set; }
        public int? MasterComponentId { get; private set; }

        public Quote Quote { get; private set; } = null!;
        public MasterComponent? MasterComponent { get; private set; }

        private QuoteLineItem() { }

        public static QuoteLineItem Create(int quoteId, string componentType,
            string description, decimal cost, int? masterComponentId = null)
        {
            return new QuoteLineItem
            {
                QuoteId = quoteId,
                ComponentType = componentType,
                Description = description,
                Cost = cost,
                MasterComponentId = masterComponentId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
        }
    }
}
