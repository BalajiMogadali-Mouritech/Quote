using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuoteClean.Domain.Entities
{
    public class MasterComponent : BaseEntity
    {
        public string ComponentType { get; private set; } = string.Empty;
        public string Name { get; private set; } = string.Empty;
        public string Description { get; private set; } = string.Empty;
        public decimal DefaultCost { get; private set; }
        public bool IsActive { get; private set; } = true;
        public int UpdatedByUserId { get; private set; }

        private MasterComponent() { }

        public static MasterComponent Create(string componentType, string name,
            string description, decimal defaultCost, int updatedByUserId)
        {
            return new MasterComponent
            {
                ComponentType = componentType,
                Name = name,
                Description = description,
                DefaultCost = defaultCost,
                IsActive = true,
                UpdatedByUserId = updatedByUserId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
        }

        public void Update(string name, string description, decimal defaultCost,
            bool isActive, int updatedByUserId)
        {
            Name = name; Description = description; DefaultCost = defaultCost;
            IsActive = isActive; UpdatedByUserId = updatedByUserId;
            Touch();
        }
    }
}
