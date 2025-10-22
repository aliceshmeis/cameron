namespace Lending.Core.Domain.Models.Response.Loan
{
    public class GetLoanConfigurationResponse
    {
        public decimal? DailyLimit { get; set; }
        public decimal? MonthlyLimit { get; set; }
        public int? DailyMaxCount { get; set; }
        public int? MonthlyMaxCount { get; set; }
    }
}
