namespace Lending.Core.Domain.Models.Dtos.Loan
{
    public class DailyLoanSummaryDto
    {
        public DateTime Date { get; set; }
        public decimal TotalLendingAmount { get; set; } = 0;
        public decimal AverageLendingAmount { get; set; } = 0;
        public long TotalLoans { get; set; } = 0;
    }
}
