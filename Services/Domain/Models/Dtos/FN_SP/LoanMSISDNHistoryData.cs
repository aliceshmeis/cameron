using NpgsqlTypes;

namespace Lending.Core.Domain.Models.Dtos.FN_SP
{
    public class LoanMSISDNHistoryData
    {
        [PgName("total_loan_amount")]
        public decimal TotalLoanAmount { get; set; }
        [PgName("total_loans")]
        public long TotalLoans { get; set; }
        [PgName("avg_days_to_repay")]
        public decimal AvgDayToRepay { get; set; }
    }
}
