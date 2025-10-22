using Dapper;
using Lending.Core.Domain.Models;
using Lending.Core.Domain.Models.Dtos;
using Lending.Core.Domain.Models.Dtos.FN_SP;
using Lending.Core.Persistence.Context;
using Lending.Core.Persistence.IRepository;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MontyMobile.SI.Base.Helpers;
using MontyMobile.SI.Base.Model;
using MontyMobile.SI.Base.Repository;
using MontyMobile.SI.Data.Entities.Catalog;

namespace Lending.Core.Persistence.Repository
{
    public class LoanRepository : GenericRepository<Item>, ILoanRepository
    {
        private readonly IDbHelper _dbHelper;
        private readonly string? _dbAccessKey;
        private readonly ScopeDataCarrier _scopeDataCarrier;

        //DB functions and stored procedures parameters:
        private readonly string _dbAccessKeyDBParam = "p_db_access_key";
        private readonly string _userIDDBParam = "p_user_id";
        private readonly string _tenantIdDBParam = "p_tenant_id";
        private readonly string _loanTagDBParam = "p_loan_tag";
        private readonly string _dateFromDBParam = "p_date_from";
        private readonly string _dateToDBParam = "p_date_to";
        private readonly string _msisdnDBParam = "p_msisdn";
        private readonly string _classIdDbParam = "p_class_id";
        private readonly string _pageIndexDbParam = "p_page_index";
        private readonly string _pageSizeDbParam = "p_page_size";
        //-------------------------------------------------------------------------- 

        public LoanRepository(IDbHelper dbHelper, IConfiguration configuration, IServiceProvider serviceProvider, CoreDbContext dbContext) : base(serviceProvider, dbContext)
        {
            _dbHelper = dbHelper;
            _dbAccessKey = configuration.GetValue<string>("DbAccessKey");
            _scopeDataCarrier = serviceProvider.GetRequiredService<ScopeDataCarrier>();
        }
        public async Task<ProcedureResult<long>> GetOrCreateClient(string MSISDN)
        {
            var parameters = new DynamicParameters();

            parameters.Add(_msisdnDBParam, MSISDN);

            return await _dbHelper.ExecuteProcedureWithTransactionAsync<long>(Procedures.USP_GetOrCreateClientByMSISDN, parameters, (long)_scopeDataCarrier.TenantId!, _dbAccessKey, (long)_scopeDataCarrier.LoginId!);
        }
        public async Task<int> GenerateJvId(string year)
        {
            var parameters = new DynamicParameters();
            parameters.Add(_dbAccessKeyDBParam, _dbAccessKey);
            parameters.Add(_userIDDBParam, _scopeDataCarrier.LoginId);
            parameters.Add(_tenantIdDBParam, (long)_scopeDataCarrier.TenantId!);
            parameters.Add("p_year", year);

            var result = (await GetListAsync<int>(Procedures.FN_GenerateJvId, parameters)).ToList();

            return result[0];
        }
        public async Task<LoanMSISDNHistoryData> GetLoanMSISDNHistoryData(string MSISDN)
        {
            var parameters = new DynamicParameters();
            parameters.Add(_dbAccessKeyDBParam, _dbAccessKey);
            parameters.Add(_userIDDBParam, _scopeDataCarrier.LoginId);
            parameters.Add(_tenantIdDBParam, (long)_scopeDataCarrier.TenantId!);
            parameters.Add(_msisdnDBParam, MSISDN);

            var result = (await GetListAsync<LoanMSISDNHistoryData>(Procedures.FN_GetLoanSummary, parameters)).ToList();

            return result[0];
        }
        public async Task<List<RequestsReport>> GetRequestsReport(string loanTag, int pageIndex, int pageSize, string? requestId, string? MSISDN, DateTime? dateFrom, DateTime? dateTo)
        {
            var parameters = new DynamicParameters();
            parameters.Add(_dbAccessKeyDBParam, _dbAccessKey);
            parameters.Add(_userIDDBParam, _scopeDataCarrier.LoginId);
            parameters.Add(_tenantIdDBParam, (long)_scopeDataCarrier.TenantId!);
            parameters.Add(_loanTagDBParam, loanTag);
            parameters.Add("p_request_id", requestId);
            parameters.Add(_msisdnDBParam, MSISDN);
            parameters.Add(_dateFromDBParam, dateFrom);
            parameters.Add(_dateToDBParam, dateTo);
            parameters.Add(_pageIndexDbParam, pageIndex);
            parameters.Add(_pageSizeDbParam, pageSize);

            var result = (await GetListAsync<RequestsReport>(Procedures.FN_GetRequestsReport, parameters)).ToList();

            return result;
        }
        public async Task<long> GetLoanRequestsCountByStatus(string loanTag, DateTime? dateFrom, DateTime? dateTo, string? statusTags)
        {
            var parameters = new DynamicParameters();
            parameters.Add(_dbAccessKeyDBParam, _dbAccessKey);
            parameters.Add(_userIDDBParam, _scopeDataCarrier.LoginId);
            parameters.Add(_tenantIdDBParam, (long)_scopeDataCarrier.TenantId!);
            parameters.Add(_loanTagDBParam, loanTag);
            parameters.Add(_dateFromDBParam, dateFrom);
            parameters.Add(_dateToDBParam, dateTo);
            parameters.Add("p_status_tags", statusTags);

            var result = (await GetListAsync<long>(Procedures.FN_GetRequestsCountByStatus, parameters)).ToList();

            return result[0];
        }
        public async Task<List<LedgerMonitoring>> GetTenantMonitoringByAccountType(string loanTag, DateTime? dateFrom, DateTime? dateTo, string account_type_tag)
        {

            var parameters = new DynamicParameters();
            parameters.Add(_dbAccessKeyDBParam, _dbAccessKey);
            parameters.Add(_userIDDBParam, _scopeDataCarrier.LoginId);
            parameters.Add(_tenantIdDBParam, (long)_scopeDataCarrier.TenantId!);
            parameters.Add(_loanTagDBParam, loanTag);
            parameters.Add(_dateFromDBParam, dateFrom);
            parameters.Add(_dateToDBParam, dateTo);
            parameters.Add("account_type_tag", account_type_tag);

            var result = (await GetListAsync<LedgerMonitoring>(Procedures.FN_GetTenantMonitoringByAccountType, parameters)).ToList();

            return result;
        }
        public async Task<decimal> GetLedgerAccountBalanceByTags(string loanTag, DateTime? dateFrom, DateTime? dateTo, string? account_type_tags)
        {
            var parameters = new DynamicParameters();
            parameters.Add(_dbAccessKeyDBParam, _dbAccessKey);
            parameters.Add(_userIDDBParam, _scopeDataCarrier.LoginId);
            parameters.Add(_tenantIdDBParam, (long)_scopeDataCarrier.TenantId!);
            parameters.Add(_loanTagDBParam, loanTag);
            parameters.Add(_dateFromDBParam, dateFrom);
            parameters.Add(_dateToDBParam, dateTo);
            parameters.Add("account_type_tags", account_type_tags);

            var result = (await GetListAsync<decimal>(Procedures.FN_GetLedgerAccountBalanceByTags, parameters)).ToList();

            return result[0];
        }
        public async Task<decimal> GetLedgerLoanAmountCollected(string loanTag, DateTime? dateFrom, DateTime? dateTo)
        {
            var parameters = new DynamicParameters();
            parameters.Add(_dbAccessKeyDBParam, _dbAccessKey);
            parameters.Add(_userIDDBParam, _scopeDataCarrier.LoginId);
            parameters.Add(_tenantIdDBParam, (long)_scopeDataCarrier.TenantId!);
            parameters.Add(_loanTagDBParam, loanTag);
            parameters.Add(_dateFromDBParam, dateFrom);
            parameters.Add(_dateToDBParam, dateTo);

            var result = (await GetListAsync<decimal>(Procedures.FN_GetLedgerLoanAmountCollected, parameters)).ToList();

            return result[0];
        }
        public async Task<List<LoansTotalAmountPerClass>> GetLoansTotalAmountPerClass(string loanTag, DateTime? dateFrom, DateTime? dateTo, long? classId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(_dbAccessKeyDBParam, _dbAccessKey);
            parameters.Add(_userIDDBParam, _scopeDataCarrier.LoginId);
            parameters.Add(_tenantIdDBParam, (long)_scopeDataCarrier.TenantId!);
            parameters.Add(_loanTagDBParam, loanTag);
            parameters.Add(_dateFromDBParam, dateFrom);
            parameters.Add(_dateToDBParam, dateTo);
            parameters.Add(_classIdDbParam, classId);

            var result = (await GetListAsync<LoansTotalAmountPerClass>(Procedures.FN_GetLoansTotalAmountPerClass, parameters)).ToList();

            return result;
        }
        public async Task<List<LoansRecoveryRatePerClass>> GetLoansRecoveryRatePerClass(string loanTag, DateTime? dateFrom, DateTime? dateTo, long? classId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(_dbAccessKeyDBParam, _dbAccessKey);
            parameters.Add(_userIDDBParam, _scopeDataCarrier.LoginId);
            parameters.Add(_tenantIdDBParam, (long)_scopeDataCarrier.TenantId!);
            parameters.Add(_loanTagDBParam, loanTag);
            parameters.Add(_dateFromDBParam, dateFrom);
            parameters.Add(_dateToDBParam, dateTo);
            parameters.Add(_classIdDbParam, classId);

            var result = (await GetListAsync<LoansRecoveryRatePerClass>(Procedures.FN_GetLoansRecoveryRatePerClass, parameters)).ToList();

            return result;
        }
        public async Task<decimal> GetBadDebt(string loanTag, DateTime? dateFrom, DateTime? dateTo)
        {
            var parameters = new DynamicParameters();
            parameters.Add(_dbAccessKeyDBParam, _dbAccessKey);
            parameters.Add(_userIDDBParam, _scopeDataCarrier.LoginId);
            parameters.Add(_tenantIdDBParam, (long)_scopeDataCarrier.TenantId!);
            parameters.Add(_loanTagDBParam, loanTag);
            parameters.Add(_dateFromDBParam, dateFrom);
            parameters.Add(_dateToDBParam, dateTo);

            var result = (await GetListAsync<decimal>(Procedures.FN_GetBadDebt, parameters)).ToList();

            return result[0];
        }
        public async Task<LedgerStatusByAccountTypeTag> GetLedgerStatusByAccountTypeTag(string loanTag, string account_type_tag, DateTime? dateFrom, DateTime? dateTo)
        {
            var parameters = new DynamicParameters();
            parameters.Add(_dbAccessKeyDBParam, _dbAccessKey);
            parameters.Add(_userIDDBParam, _scopeDataCarrier.LoginId);
            parameters.Add(_tenantIdDBParam, (long)_scopeDataCarrier.TenantId!);
            parameters.Add(_loanTagDBParam, loanTag);
            parameters.Add("p_account_type_tag", account_type_tag);
            parameters.Add(_dateFromDBParam, dateFrom);
            parameters.Add(_dateToDBParam, dateTo);

            var result = (await GetListAsync<LedgerStatusByAccountTypeTag>(Procedures.FN_GetLedgerStatusByAccountType, parameters)).ToList();

            return result[0];
        }
        public async Task<List<DistributedLoanAmount>> GetDistributedLoanAmount(string loanTag, int pageIndex, int pageSize, DateTime? dateFrom, DateTime? dateTo)
        {
            var parameters = new DynamicParameters();
            parameters.Add(_dbAccessKeyDBParam, _dbAccessKey);
            parameters.Add(_userIDDBParam, _scopeDataCarrier.LoginId);
            parameters.Add(_tenantIdDBParam, (long)_scopeDataCarrier.TenantId!);
            parameters.Add(_loanTagDBParam, loanTag);
            parameters.Add(_dateFromDBParam, dateFrom);
            parameters.Add(_dateToDBParam, dateTo);
            parameters.Add(_pageIndexDbParam, pageIndex);
            parameters.Add(_pageSizeDbParam, pageSize);

            var result = (await GetListAsync<DistributedLoanAmount>(Procedures.FN_GetDistributedLoanAmount, parameters)).ToList();

            return result;
        }
        public async Task<List<CollectedLoanAmount>> GetCollectedLoanAmount(string loanTag, int pageIndex, int pageSize, DateTime? dateFrom, DateTime? dateTo)
        {
            var parameters = new DynamicParameters();
            parameters.Add(_dbAccessKeyDBParam, _dbAccessKey);
            parameters.Add(_userIDDBParam, _scopeDataCarrier.LoginId);
            parameters.Add(_tenantIdDBParam, (long)_scopeDataCarrier.TenantId!);
            parameters.Add(_loanTagDBParam, loanTag);
            parameters.Add(_dateFromDBParam, dateFrom);
            parameters.Add(_dateToDBParam, dateTo);
            parameters.Add(_pageIndexDbParam, pageIndex);
            parameters.Add(_pageSizeDbParam, pageSize);

            var result = (await GetListAsync<CollectedLoanAmount>(Procedures.FN_GetColllectedLoanAmount, parameters)).ToList();

            return result;
        }
        public async Task<decimal> GetTenantLentAmount(string loanTag, DateTime? dateFrom, DateTime? dateTo)
        {
            var parameters = new DynamicParameters();
            parameters.Add(_dbAccessKeyDBParam, _dbAccessKey);
            parameters.Add(_userIDDBParam, _scopeDataCarrier.LoginId);
            parameters.Add(_tenantIdDBParam, (long)_scopeDataCarrier.TenantId!);
            parameters.Add(_loanTagDBParam, loanTag);
            parameters.Add(_dateFromDBParam, dateFrom);
            parameters.Add(_dateToDBParam, dateTo);

            var result = (await GetListAsync<decimal>(Procedures.FN_GetTenantLentAmount, parameters)).ToList();

            return result[0];
        }

        public async Task<ProfitReport> GetProfitReport(string loanTag, DateTime? dateFrom, DateTime? dateTo)
        {
            var parameters = new DynamicParameters();
            parameters.Add(_dbAccessKeyDBParam, _dbAccessKey);
            parameters.Add(_userIDDBParam, _scopeDataCarrier.LoginId);
            parameters.Add(_tenantIdDBParam, (long)_scopeDataCarrier.TenantId!);
            parameters.Add(_loanTagDBParam, loanTag);
            parameters.Add(_dateFromDBParam, dateFrom);
            parameters.Add(_dateToDBParam, dateTo);

            var result = (await GetListAsync<ProfitReport>(Procedures.FN_GetProfit, parameters)).ToList();

            return result[0];
        }


        public async Task<bool> HasMSISDNPendingLoan(string MSISDN)
        {
            var parameters = new DynamicParameters();
            parameters.Add(_msisdnDBParam, MSISDN);

            var result = (await GetListAsync<string>(Procedures.FN_HasPendingLoan, parameters)).ToList();

            return result.Count > 0;
        }


        public async Task<bool> HasMSISDNLitigationLoan(string MSISDN)
        {
            var parameters = new DynamicParameters();
            parameters.Add(_msisdnDBParam, MSISDN);

            var result = (await GetListAsync<string>(Procedures.FN_HasLitigatedLoan, parameters)).ToList();

            return result.Count > 0;
        }
        
    }
}
