using Lending.Core.Domain.Models.Dtos.Loan;

namespace Lending.Core.Domain.Models.Response.Loan.LoanSummary
{
    public class GetLoanDailySummarySortTagsResponse
    {

        public List<LoanDailySummarySortTagDto> Data { get; set; } = new();
    }
}
