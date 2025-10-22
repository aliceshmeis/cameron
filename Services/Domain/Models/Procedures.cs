namespace Lending.Core.Domain.Models
{
    public class Procedures
    {
        public static readonly string USP_GetOrCreateClientByMSISDN = "member.usp_get_or_create_client_by_msisdn";
        public static readonly string FN_GenerateJvId = "billing.fn_get_latest_jv_sequence";
        public static readonly string FN_GetLoanSummary = "catalog.fn_v1_get_loan_summary";
        public static readonly string FN_GetRequestsReport = "transaction.ufn_v1_get_requests_report";

        public static readonly string FN_GetRequestsCountByStatus = "transaction.ufn_v1_get_requests_count_by_status";
        public static readonly string FN_GetTenantMonitoringByAccountType = "billing.ufn_v1_get_tenant_monitoring_by_account_type";
        public static readonly string FN_GetLedgerAccountBalanceByTags = "billing.ufn_v1_get_ledger_account_balance_by_tags";
        //public static readonly string FN_GetLedgerAccountReceivables = "billing.fn_v1_get_ledger_tenant_accounts_receivables";
        //public static readonly string FN_GetLedgerAccountProfitCollected = "billing.fn_v1_get_ledger_tenant_accounts_profit_collected";
        public static readonly string FN_GetLedgerLoanAmountCollected = "billing.ufn_v1_get_ledger_loan_amount_collected";
        public static readonly string FN_GetLoansTotalAmountPerClass = "transaction.ufn_v1_get_loans_total_amount_per_class";
        public static readonly string FN_GetLoansRecoveryRatePerClass = "transaction.ufn_v1_get_loans_recovery_rate_per_class";
        public static readonly string FN_GetBadDebt = "transaction.ufn_v1_get_bad_debt";
        public static readonly string FN_GetLedgerStatusByAccountType = "billing.ufn_v1_get_ledger_status_by_account_type_tag";
        public static readonly string FN_GetDistributedLoanAmount = "transaction.ufn_v1_get_distributed_loan_amount";
        public static readonly string FN_GetColllectedLoanAmount = "transaction.ufn_v1_get_collected_loan_amount";
        public static readonly string FN_GetTenantLentAmount = "transaction.ufn_v1_get_tenant_lent_amount";
        public static readonly string FN_GetProfit = "billing.ufn_v1_get_profit";

        public static readonly string FN_HasPendingLoan = "catalog.ufn_v1_has_pending_loan";
        public static readonly string FN_HasLitigatedLoan = "catalog.ufn_v1_has_litigated_loan";


    }
}
