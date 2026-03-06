using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuoteClean.Domain.Enums
{
    public enum UserRole
    {
        SalesRep, SalesManager, Admin,
        Sales
    }
    public enum QuoteStatus { Draft, Submitted, Approved, Rejected, Finalized }
    public enum MarginLevel
    {
        Global, Group, Individual, None,
        Standard
    }
    public enum ComponentType { Equipment, Labour }
}
