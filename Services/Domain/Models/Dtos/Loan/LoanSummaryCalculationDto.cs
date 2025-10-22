namespace Lending.Core.Domain.Models.Dtos.Loan
{
    public class LoanSummaryCalculationDto
    {
        //apply loan
        public decimal DailyLendingAmount { get; set; }
        public double Interests { get; set; }
        public decimal FeeAmount { get; set; }

        //collected
        public decimal DailyLendingCollected { get; set; }
        public double  DailyInterestCollected { get; set; }
        public double  DailyFeeCollected { get; set; }
        public decimal DailyPenaltyCollected { get; set; }


        //penalty apply
        public decimal Penalty { get; set; }

    }
}
