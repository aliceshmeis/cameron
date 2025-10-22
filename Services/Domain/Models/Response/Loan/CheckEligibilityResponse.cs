namespace Lending.Core.Domain.Models.Response.Loan
{
    public class CheckEligibilityResponse
    {
        public decimal? EligibleAmount { get; set; }
        public Guid TransactionHeaderGuid { get; set; }
    }
}
