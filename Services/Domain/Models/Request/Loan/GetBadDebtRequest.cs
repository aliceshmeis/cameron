namespace Lending.Core.Domain.Models.Request.Loan
{
    public class GetBadDebtRequest
    {
        public long? DateFrom { get; set; }
        public long? DateTo { get; set; }
    }
}
