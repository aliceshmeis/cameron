using Lending.Core.Domain.Models.Dtos;

namespace Lending.Core.Domain.Models.Response.Loan
{
    public class GetLedgerStatusByAccountTypeTagResponse
    {
        public LedgerStatusByAccountTypeTag? LedgerStatus { get; set; }
    }
}
