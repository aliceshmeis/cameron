namespace Lending.Core.Domain.Models.Request.Loan
{
    public class GetLedgerTenantAccountsProfitCollectedRequest
    {
        public long? dateFrom { get; set; }
        public long? dateTo { get; set; }
    }
}
