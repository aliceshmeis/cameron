using MontyMobile.SI.Data.Models.Dtos;
using MontyMobile.SI.Data.Models.Response.Currency;

namespace Lending.Core.Domain.Models.Dtos.Dashboard
{
    public class LoanSummaryReportDto
    {
        public string Date { get; set; }
        public decimal TotalLendingAmount { get; set; } = 0;
        public decimal AverageLendingAmount { get; set; } = 0;
        public decimal ExpectedRecoveryAmount { get; set; } = 0;
        public decimal RecoveryAmountAmount { get; set; } = 0;
        public decimal Profit { get; set; } = 0;
        public decimal RecoveryPercentage { get; set; } = 0;
        public long TotalLoans { get; set; } = 0;
        public CurrencyDto? Currency { get; set; }
    }
}
