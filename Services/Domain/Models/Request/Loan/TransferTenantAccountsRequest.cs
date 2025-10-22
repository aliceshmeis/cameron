namespace Lending.Core.Domain.Models.Request.Loan
{
    public class TransferTenantAccountsRequest
    {
        public Guid SourceAccountGuid { get; set; }
        public Guid DestinationAccountGuid { get; set; }
        public decimal Amount { get; set; }
    }
}
