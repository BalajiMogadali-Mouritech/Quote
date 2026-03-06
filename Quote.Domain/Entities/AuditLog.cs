using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuoteClean.Domain.Entities
{
    public class AuditLog : BaseEntity
    {
        public string EntityType { get; private set; } = string.Empty;
        public int EntityId { get; private set; }
        public string Action { get; private set; } = string.Empty;
        public string? OldValues { get; private set; }
        public string? NewValues { get; private set; }
        public int PerformedByUserId { get; private set; }
        public DateTime PerformedAt { get; private set; } = DateTime.UtcNow;

        public User PerformedBy { get; private set; } = null!;

        private AuditLog() { }

        public static AuditLog Create(string entityType, int entityId, string action,
            int performedByUserId, string? oldValues = null, string? newValues = null)
        {
            return new AuditLog
            {
                EntityType = entityType,
                EntityId = entityId,
                Action = action,
                PerformedByUserId = performedByUserId,
                OldValues = oldValues,
                NewValues = newValues,
                PerformedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
        }
    }
}
