using Lending.Core.Domain.Enums;
using Lending.Core.Domain.Models.Dtos.Jobs;
using Lending.Core.Domain.Models.Dtos.Loan;
using Lending.Core.Domain.Models.Request.Loan;
using Lending.Core.Domain.Models.Request.Loan.LoanSummary;
using Lending.Core.Domain.Models.Response.Loan;
using Lending.Core.Domain.Models.Response.Loan.LoanSummary;
using MontyMobile.SI.Base.Model;
using MontyMobile.SI.Data.Models.Dtos;

namespace Lending.Core.Business.IServices
{
    public interface ILoanService
    {
        Task<ApiResponse<CheckEligibilityResponse>> CheckEligibility(CheckEligibilityRequest request, string loanTag, bool isAdmin);
        Task<ApiResponse<ApplyForLoanResponse>> ApplyForLoan(ApplyForLoanRequest request, string loanTag, bool isAdmin);
        Task<ApiResponse<CreateLoanResponse>> CreateLoan(CreateLoanRequest request, bool isAdmin);
        Task<ApiResponse<UpdateLoanResponse>> UpdateLoan(UpdateLoanRequest request, bool isAdmin);
        Task<ProcessRequestDto> SendLowBudgetEmail(AccountLowBudgetDto dto, long requestId);
        Task<ApiResponse<RepayPrincipalResponse>> RepayPrincipal(RepayPrincipalRequest request, string loanTag, bool isAdmin);
        Task<ApiResponse<ChargePenaltyResponse>> ChargePenalty(ChargePenaltyRequest request, string loanTag);
        Task<ApiResponse<UpdateLitigationResponse>> InitiateLitigation(UpdateLitigationRequest request);
        Task<ApiResponse<UpdateLitigationResponse>> RemoveLitigation(UpdateLitigationRequest request);
        Task<ApiResponse<CloseLoanResponse>> CloseLoan(CloseLoanRequest request);
        Task<ApiResponse<GetLoanRequestsResponse>> GetLoanRequests(string loanTag, GetLoanRequestsRequest request);
        Task<ApiResponse<GetLoanRequestsCountByStatusResponse>> GetLoanRequestsCountByStatus(string loanTag, GetLoanRequestsCountByStatusRequest request);
        Task<ApiResponse<GetTenantMonitoringByAccountTypeResponse>> GetTenantMonitoringByAccountType(string loanTag, GetTenantMonitoringByAccountTypeRequest request);
        Task<ApiResponse<GetLedgerAccountBalanceByTagsResponse>> GetLedgerAccountBalanceByTags(string loanTag, GetLedgerAccountBalanceByTagsRequest request);
        Task<ApiResponse<GetLedgerTenantAccountsReceivablesResponse>> GetLedgerTenantAccountsReceivables(string loanTag, GetLedgerTenantAccountsReceivablesRequest request);
        Task<ApiResponse<GetLedgerTenantAccountsProfitCollectedResponse>> GetLedgerTenantAccountsProfitCollected(string loanTag, GetLedgerTenantAccountsProfitCollectedRequest request);
        Task<ApiResponse<GetLedgerLoanAmountCollectedResponse>> GetLedgerLoanAmountCollected(string loanTag, GetLedgerLoanAmountCollectedRequest request);
        Task<ApiResponse<GetLoansTotalAmountPerClassResponse>> GetLoansTotalAmountPerClass(string loanTag, GetLoansTotalAmountPerClassRequest request);
        Task<ApiResponse<GetLoansRecoveryRatePerClassResponse>> GetLoansRecoveryRatePerClass(string loanTag, GetLoansRecoveryRatePerClassRequest request);
        Task<ApiResponse<GetBadDebtResponse>> GetBadDebt(string loanTag, GetBadDebtRequest request);
        Task<ApiResponse<GetLedgerStatusByAccountTypeTagResponse>> GetLedgerStatusByAccountTypeTag(string loanTag, GetLedgerStatusByAccountTypeTagRequest request);
        Task<ApiResponse<GetDistributedLoanAmountResponse>> GetDistributedLoanAmount(string loanTag, GetDistributedLoanAmountRequest request);
        Task<ApiResponse<GetCollectedAmountReportResponse>> GetCollectedAmountReport(string loanTag, GetCollectedAmountReportRequest request);
        Task<ApiResponse<GetTenantLentAmountResponse>> GetTenantLentAmount(string loanTag, GetTenantLentAmountRequest request);
        Task<ApiResponse<GetProfitReportResponse>> GetProfitReport(string loanTag, GetProfitReportRequest request);
        Task<ApiResponse<UpdateLoanConfigurationResponse>> UpdateLoanConfiguration(string loanTag, UpdateLoanConfigurationRequest request);
        Task<ApiResponse<GetSegmentsResponse>> GetSegments(string loanTag, GetSegmentsRequest request);
        Task<ApiResponse<UpdateSegmentResponse>> UpdateSegments(string loanTag, UpdateSegmentRequest request);
        Task<ApiResponse<GetLoanResponse>> GetLoans(GetLoanRequest request);
        Task<ApiResponse<UpdateLoanInterestRateResponse>> UpdateLoanInterestRate(UpdateLoanInterestRateRequest request);
        Task<ApiResponse<GetLoanConfigurationResponse>> GetLoanConfiguration(string loanTag, GetLoanConfigurationRequest request);
        Task<ApiResponse<GetDefaultLoanResponse>> GetDefaultLoan(GetDefaultLoanRequest request);
        Task<ApiResponse<TransferTenantAccountsResponse>> TransferTenantAccounts(TransferTenantAccountsRequest request);
        Task<ApiResponse<TransferClientAccountsResponse>> TransferClientAccounts(TransferClientAccountsRequest request);
        Task<ApiResponse<GetLoanDailySummaryResponse>> GetLoanDailySummary(GetLoanDailySummaryRequest request);
        Task<ApiResponse<GetLoanDailySummarySortTagsResponse>> GetLoanDailySummarySortTags(GetLoanDailySummarySortTagsRequest request);
        Task<ApiResponse<GetLoanSummaryReportResponse>> GetLoanSummaryReport(GetLoanDailySummaryRequest request);
        Task<ApiResponse<List<string>>> GetLoanSummaryReportPeriods();

        Task DailyLoanSummaryUpdate(LoanSummaryCalculationDto loanValues, LoanDailySummaryOperation operation);
    }
}
