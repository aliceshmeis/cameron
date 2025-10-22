using Lending.Core.Domain.Models.Dtos.Dashboard;
using Lending.Core.Domain.Models.Dtos.Loan;
using MontyMobile.SI.Base.Model;

namespace Lending.Core.Domain.Models.Response.Loan.LoanSummary
{
    public class GetLoanSummaryReportResponse
    {
        public List<LoanSummaryReportDto> Data { get; set; } = new List<LoanSummaryReportDto>();

    }
}
 