namespace Lending.Core.Domain.Models.Request.Loan
{
    public class UpdateLoanConfigurationRequest
    {
        public int DailyMaxCount { get; set; }
        public int MonthlyMaxCount { get; set; }
        public decimal DailyLimit { get; set; }
        public decimal MonthlyLimit { get; set; }
    }
}
