using Lending.Core.Domain.Models.Dtos;
using Lending.Core.Domain.Models.Dtos.FN_SP;
using MontyMobile.SI.Base.Model;
using MontyMobile.SI.Base.Repository;
using MontyMobile.SI.Data.Entities.Catalog;

namespace Lending.Core.Persistence.IRepository
{
    public interface ILoanRepository : IGenericRepository<Item>
    {
        public Task<ProcedureResult<long>> GetOrCreateClient(string MSISDN);
        public Task<int> GenerateJvId(string year);
        public Task<LoanMSISDNHistoryData> GetLoanMSISDNHistoryData(string MSISDN);
        public Task<List<RequestsReport>> GetRequestsReport(string loanTag, int pageIndex, int pageSize, string? requestId, string? MSISDN, DateTime? dateFrom, DateTime? dateTo);
        public Task<long> GetLoanRequestsCountByStatus(string loanTag, DateTime? dateFrom, DateTime? dateTo, string? statusTags);
        public Task<List<LedgerMonitoring>> GetTenantMonitoringByAccountType(string loanTag, DateTime? dateFrom, DateTime? dateTo, string account_type_tag);
        public Task<decimal> GetLedgerAccountBalanceByTags(string loanTag, DateTime? dateFrom, DateTime? dateTo, string? account_type_tags);
        public Task<decimal> GetLedgerLoanAmountCollected(string loanTag, DateTime? dateFrom, DateTime? dateTo);
        public Task<List<LoansTotalAmountPerClass>> GetLoansTotalAmountPerClass(string loanTag, DateTime? dateFrom, DateTime? dateTo, long? classId);
        public Task<List<LoansRecoveryRatePerClass>> GetLoansRecoveryRatePerClass(string loanTag, DateTime? dateFrom, DateTime? dateTo, long? classId);
        public Task<decimal> GetBadDebt(string loanTag, DateTime? dateFrom, DateTime? dateTo);
        public Task<LedgerStatusByAccountTypeTag> GetLedgerStatusByAccountTypeTag(string loanTag, string account_type_tag, DateTime? dateFrom, DateTime? dateTo);
        public Task<List<DistributedLoanAmount>> GetDistributedLoanAmount(string loanTag, int pageIndex, int pageSize, DateTime? dateFrom, DateTime? dateTo);
        public Task<List<CollectedLoanAmount>> GetCollectedLoanAmount(string loanTag, int pageIndex, int pageSize, DateTime? dateFrom, DateTime? dateTo);
        public Task<decimal> GetTenantLentAmount(string loanTag, DateTime? dateFrom, DateTime? dateTo);
        public Task<ProfitReport> GetProfitReport(string loanTag, DateTime? dateFrom, DateTime? dateTo);
        public Task<bool> HasMSISDNPendingLoan(string MSISDN);
        public Task<bool> HasMSISDNLitigationLoan(string MSISDN);
    }
}
