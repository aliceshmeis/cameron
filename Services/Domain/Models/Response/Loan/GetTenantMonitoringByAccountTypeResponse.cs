using Lending.Core.Domain.Models.Dtos.FN_SP;

namespace Lending.Core.Domain.Models.Response.Loan
{
    public class GetTenantMonitoringByAccountTypeResponse
    {
        public List<LedgerMonitoring> LedgerMonitoring { get; set; }
    }
}
