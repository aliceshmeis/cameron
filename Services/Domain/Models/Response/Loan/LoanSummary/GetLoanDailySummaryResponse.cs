using Lending.Core.Domain.Models.Dtos.Loan;
using MontyMobile.SI.Base.Model;

namespace Lending.Core.Domain.Models.Response.Loan.LoanSummary
{
    public class GetLoanDailySummaryResponse : BasePagingResponse
    {
        public List<DailyLoanSummaryDto> Data { get; set; } = new List<DailyLoanSummaryDto>();

    }
}
 