namespace Lending.Core.Domain.Models.Request.Loan
{
    public class RepayPrincipalRequest
    {
        public string? MSISDN { get; set; }
        public decimal Amount { get; set; }
    }
}
