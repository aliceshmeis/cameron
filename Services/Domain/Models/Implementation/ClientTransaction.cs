using MontyMobile.SI.Data.Entities.Billing;

namespace Lending.Core.Domain.Models.Implementation
{
    public class ClientTransaction
    {
        public ClientAccount ClientAccount { get; set; }
        public LedgerEntry ClientLedgerEntry { get; set; }
    }
}
