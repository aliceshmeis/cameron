namespace Lending.Core.Domain.Models.Request.Loan
{
    public class GetLedgerAccountBalanceByTagsRequest
    {
        public long? dateFrom { get; set; }
        public long? dateTo { get; set; }
        public string? accountTypeTags { get; set; }
    }
}
