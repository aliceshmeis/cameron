using MontyMobile.SI.Data.Entities.Billing;

namespace Lending.Core.Domain.Models.Request.Loan
{
    public class CloseLoanRequest
    {
        //public Guid ClientRecordGuid { get; set; }
        //public Guid LoanRecordGuid { get; set; }
        public string? MSISDN { get; set; }
        public List<ClientAccount>? ClientAccounts { get; set; }
    }
}
