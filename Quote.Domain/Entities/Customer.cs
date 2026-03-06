using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuoteClean.Domain.Entities
{
    public class Customer : BaseEntity
    {
        public string Name { get; private set; } = string.Empty;
        public string Address { get; private set; } = string.Empty;
        public string ContactNo { get; private set; } = string.Empty;
        public bool IsExisting { get; private set; }
        public string? ContractDetails { get; private set; }

        public ICollection<Quote> Quotes { get; private set; } = new List<Quote>();

        private Customer() { }

        public static Customer Create(string name, string address, string contactNo,
            bool isExisting, string? contractDetails = null)
        {
            return new Customer
            {
                Name = name,
                Address = address,
                ContactNo = contactNo,
                IsExisting = isExisting,
                ContractDetails = contractDetails,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
        }

        public static Customer Create(string v1, string v2, string v3)
        {
            throw new NotImplementedException();
        }

        public void UpdateDetails(string v, string address, string contactNo)
        {
            throw new NotImplementedException();
        }
    }
}
