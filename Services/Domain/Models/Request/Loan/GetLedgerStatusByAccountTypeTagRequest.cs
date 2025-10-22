namespace Lending.Core.Domain.Models.Request.Loan
{
    public class GetLedgerStatusByAccountTypeTagRequest
    {
        public long? DateFrom { get; set; }
        public long? DateTo { get; set; }
        public string AccountTypeTag { get; set; }
    }
}
