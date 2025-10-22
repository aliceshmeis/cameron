namespace Lending.Core.Domain.Models.Request.Loan
{
    public class UpdateLoanInterestRateRequest
    {
        public Guid LoanRecordGuid { get; set; }
        public decimal InterestRatePrecentage { get; set; }
    }
}
