namespace Lending.Core.Domain.Models.Request.Loan
{
    public class GetTenantMonitoringByAccountTypeRequest
    {
        public long? dateFrom { get; set; }
        public long? dateTo { get; set; }
        public string accountTypeTag { get; set; }
    }
}
