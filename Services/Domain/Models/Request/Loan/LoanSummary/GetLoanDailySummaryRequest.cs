using MontyMobile.SI.Base.Model;

namespace Lending.Core.Domain.Models.Request.Loan.LoanSummary
{
    public class GetLoanDailySummaryRequest : BasePagingRequest
    {
        public long? FromDate { get; set; }
        public long? ToDate { get; set; }
        public string? Period { get; set; } = "MONTHLY";
        public string? SortTag { get; set; } 
        public string? SortDirection { get; set; } 
    }
}
