using Lending.Core.Domain.Models.Dtos;

namespace Lending.Core.Domain.Models.Response.Loan
{
    public class GetCollectedAmountReportResponse
    {
        public List<CollectedLoanAmount> CollectedLoanAmount { get; set; }
    }
}
