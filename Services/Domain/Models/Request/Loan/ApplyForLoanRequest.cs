namespace Lending.Core.Domain.Models.Request.Loan
{
    public class ApplyForLoanRequest
    {
        public Guid TransactionHeaderGuid { get; set; }
        public decimal LoanAmount { get; set; }
        public string MSISDN { get; set; }
    }
}
