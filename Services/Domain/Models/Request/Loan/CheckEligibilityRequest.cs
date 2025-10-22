namespace Lending.Core.Domain.Models.Request.Loan
{
    public class CheckEligibilityRequest
    {
        public string? MSISDN { get; set; }
        public string RequestId { get; set; }
    }
}
