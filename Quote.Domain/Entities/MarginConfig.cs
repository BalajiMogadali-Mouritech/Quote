using QuoteClean.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuoteClean.Domain.Entities
{
    public class MarginConfig : BaseEntity
    {
        public MarginLevel Level { get; private set; }
        public string? GroupId { get; private set; }
        public int? UserId { get; private set; }
        public decimal MarginPercent { get; private set; }

        private MarginConfig() { }

        public static MarginConfig Create(MarginLevel level, decimal marginPercent,
            string? groupId = null, int? userId = null)
        {
            return new MarginConfig
            {
                Level = level,
                GroupId = groupId,
                UserId = userId,
                MarginPercent = marginPercent,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
        }

        public void UpdatePercent(decimal percent) { MarginPercent = percent; Touch(); }
    }
}
