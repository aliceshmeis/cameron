using Lending.Core.Domain.Entities;
using Lending.Core.Domain.Models.Dtos.Loan;

namespace Lending.Core.Business.Helpers
{
    public static class LoanDailySummaryHelper
    {
        public static LoanDailySummary LoanSummaryApplyCalculation(LoanDailySummary todaysLoanSummary, LoanSummaryCalculationDto values)
        {
            // Daily increments
            todaysLoanSummary.DailyNumberOfLoans += 1;
            todaysLoanSummary.DailyLendingAmount += values.DailyLendingAmount;
            todaysLoanSummary.DailyInterestAmount += (decimal)values.Interests;
            todaysLoanSummary.DailyFeeAmount += values.FeeAmount;
            todaysLoanSummary.DailyExpectedRecoveryAmount +=
                todaysLoanSummary.DailyNumberOfLoans + todaysLoanSummary.DailyLendingAmount + todaysLoanSummary.DailyInterestAmount + todaysLoanSummary.DailyFeeAmount;

            // Totals (cumulative)
            todaysLoanSummary.TotalNumberOfLoans += 1;
            todaysLoanSummary.TotalLendingAmount += values.DailyLendingAmount;
            todaysLoanSummary.TotalInterestAmount += (decimal)values.Interests;
            todaysLoanSummary.TotalFeeAmount += values.FeeAmount;
            todaysLoanSummary.TotalExpectedRecoveryAmount += todaysLoanSummary.DailyExpectedRecoveryAmount;


            return todaysLoanSummary;
        }
        public static LoanDailySummary LoanSummaryCollectCalculation(LoanDailySummary todaysLoanSummary, LoanSummaryCalculationDto values)
        {
            // Daily increments
            todaysLoanSummary.DailyLendingCollected += values.DailyLendingCollected;
            todaysLoanSummary.DailyInterestCollected += (decimal)values.DailyInterestCollected;
            todaysLoanSummary.DailyFeeCollected += (decimal)values.DailyFeeCollected;
            todaysLoanSummary.DailyPenaltyCollected += values.DailyPenaltyCollected;
            todaysLoanSummary.DailyRecoveryAmount +=
                (todaysLoanSummary.DailyLendingCollected +
                 todaysLoanSummary.DailyInterestCollected +
                 todaysLoanSummary.DailyFeeCollected +
                 todaysLoanSummary.DailyPenaltyCollected);

            // Totals (cumulative)
            todaysLoanSummary.TotalLendingCollected += todaysLoanSummary.DailyLendingCollected;
            todaysLoanSummary.TotalInterestCollected += todaysLoanSummary.DailyInterestCollected;
            todaysLoanSummary.TotalFeeCollected += todaysLoanSummary.DailyFeeCollected;
            todaysLoanSummary.TotalPenaltyCollected += todaysLoanSummary.DailyPenaltyCollected;
            todaysLoanSummary.TotalRecoveryAmount += todaysLoanSummary.DailyRecoveryAmount;


            return todaysLoanSummary;
        }
        public static LoanDailySummary LoanSummaryPenaltyCalculation(LoanDailySummary todaysLoanSummary, LoanSummaryCalculationDto values)
        {
            todaysLoanSummary.DailyPenaltyAmount += values.Penalty;

            todaysLoanSummary.DailyExpectedRecoveryAmount += values.Penalty;

            todaysLoanSummary.TotalExpectedRecoveryAmount += values.Penalty;

            return todaysLoanSummary;

        }

    }
}
