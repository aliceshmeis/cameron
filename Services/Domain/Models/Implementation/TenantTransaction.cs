using MontyMobile.SI.Data.Entities.Billing;

namespace Lending.Core.Domain.Models.Implementation
{
    public class TenantTransaction
    {
        public TenantAccount TenantAccount { get; set; }
        public LedgerEntry TenantLedgerEntry { get; set; }
    }
}
