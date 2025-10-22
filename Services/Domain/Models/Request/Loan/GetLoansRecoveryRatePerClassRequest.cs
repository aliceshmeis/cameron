namespace Lending.Core.Domain.Models.Request.Loan
{
    public class GetLoansRecoveryRatePerClassRequest
    {
        public long? DateFrom { get; set; }
        public long? DateTo { get; set; }
        public long? ClassId { get; set; }
    }
}
