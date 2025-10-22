using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Lending.Core.Domain.Entities
{
    [Table("loan_daily_summary", Schema = "reporting")]
    public class LoanDailySummary
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public long Id { get; set; }

        [Column("day")]
        public int Day { get; set; }

        [Column("month")]
        public int Month { get; set; }

        [Column("year")]
        public int Year { get; set; }

        [Column("date")]
        public DateTime Date { get; set; }

        // Daily values
        [Column("daily_lending_amount")]
        public decimal DailyLendingAmount { get; set; }

        [Column("daily_number_of_loans")]
        public long DailyNumberOfLoans { get; set; }

        [Column("daily_interest_amount")]
        public decimal DailyInterestAmount { get; set; }

        [Column("daily_fee_amount")]
        public decimal DailyFeeAmount { get; set; }

        [Column("daily_penalty_amount")]
        public decimal DailyPenaltyAmount { get; set; }

        [Column("daily_expected_recovery_amount")]
        public decimal DailyExpectedRecoveryAmount { get; set; }

        [Column("daily_lending_collected")]
        public decimal DailyLendingCollected { get; set; }

        [Column("daily_interest_collected")]
        public decimal DailyInterestCollected { get; set; }

        [Column("daily_fee_collected")]
        public decimal DailyFeeCollected { get; set; }

        [Column("daily_penalty_collected")]
        public decimal DailyPenaltyCollected { get; set; }

        [Column("daily_recovery_amount")]
        public decimal DailyRecoveryAmount { get; set; }

        // Totals (cumulative)
        [Column("total_lending_amount")]
        public decimal TotalLendingAmount { get; set; }

        [Column("total_number_of_loans")]
        public long TotalNumberOfLoans { get; set; }

        [Column("total_interest_amount")]
        public decimal TotalInterestAmount { get; set; }

        [Column("total_fee_amount")]
        public decimal TotalFeeAmount { get; set; }

        [Column("total_penalty_amount")]
        public decimal TotalPenaltyAmount { get; set; }

        [Column("total_expected_recovery_amount")]
        public decimal TotalExpectedRecoveryAmount { get; set; }

        [Column("total_lending_collected")]
        public decimal TotalLendingCollected { get; set; }

        [Column("total_interest_collected")]
        public decimal TotalInterestCollected { get; set; }

        [Column("total_fee_collected")]
        public decimal TotalFeeCollected { get; set; }

        [Column("total_penalty_collected")]
        public decimal TotalPenaltyCollected { get; set; }

        [Column("total_recovery_amount")]
        public decimal TotalRecoveryAmount { get; set; }

        [Column("daily_litigated_accounts")]
        public decimal DailyLitigatedAccounts { get; set; }

        [Column("total_litigated_accounts")]
        public decimal TotalLitigatedAccounts { get; set; }
    }
}
