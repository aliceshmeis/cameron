using API.Controllers;
using API.Enums;
using Lending.Core.Business.IServices;
using Lending.Core.Domain.Models.Request;
using Lending.Core.Domain.Models.Request.Loan;
using Microsoft.AspNetCore.Mvc;
using MontyMobile.SI.Data.Attributes.Authorize;
using System.Threading.Channels;

namespace API.Areas.External
{
    /// <summary>
    /// Controller for handling loan-related external API requests.
    /// </summary>
    [ApiController]
    [ApiVersion("1.0")]
    [Route("api/external/v{version:apiVersion}/[controller]")]
    [Authorize]
    public class LoanController : MainController
    {
        private readonly ILoanService _loanService;
        private readonly Channel<QueuedLoanRequest> _loanRequestChannel;
        /// <summary>
        /// Initializes a new instance of the <see cref="LoanController"/> class.
        /// </summary>
        /// <param name="serviceProvider">Service provider for resolving dependencies.</param>
        /// <param name="loanService">Loan service used to process loan operations.</param>
        /// <param name="loanRequestChannel">Channel used to queue loan requests for background processing.</param>
        public LoanController(IServiceProvider serviceProvider,
            ILoanService loanService, Channel<QueuedLoanRequest> loanRequestChannel) : base(serviceProvider)
        {
            _loanService = loanService;
            _loanRequestChannel = loanRequestChannel;
            _controllerCode = (int)ControllerCodeEnum.Loan_External;
        }
        /// <summary>
        /// Creates a new loan request.
        /// </summary>
        /// <param name="request">The request payload containing loan details.</param>
        /// <returns>Returns the result of loan creation.</returns>
        [AuthorizeScope]
        [HttpPost("create-loan")]
        public async Task<IActionResult> CreateLoan([FromBody] CreateLoanRequest request)
        {
            var tcs = new QueuedLoanRequest
            {
                Handler = async sp =>
                {
                    var result = await _loanService.CreateLoan(request, true);
                    return new OkObjectResult(result);
                }
            };

            await _loanRequestChannel.Writer.WriteAsync(tcs);
            return await tcs.CompletionSource.Task;
        }
        /// <summary>
        /// Updates an existing loan.
        /// </summary>
        /// <param name="request">The request payload with updated loan details.</param>
        /// <returns>Returns the result of the loan update.</returns>
        [AuthorizeScope]
        [HttpPost("update-loan")]
        public async Task<IActionResult> UpdateLoan([FromBody] UpdateLoanRequest request)
        {
            var tcs = new QueuedLoanRequest
            {
                Handler = async sp =>
                {
                    var result = await _loanService.UpdateLoan(request, true);
                    return new OkObjectResult(result);
                }
            };

            await _loanRequestChannel.Writer.WriteAsync(tcs);
            return await tcs.CompletionSource.Task;

        }
        /// <summary>
        /// Checks eligibility for a loan based on the provided tag.
        /// </summary>
        /// <param name="loanTag">The identifier for the loan product.</param>
        /// <param name="request">The request payload containing client information.</param>
        /// <returns>Returns eligibility result.</returns>
        [AuthorizeByKey]
        [HttpPost("check-eligibility/{loanTag}")]
        public async Task<IActionResult> CheckEligibility(string loanTag, [FromBody] CheckEligibilityRequest request)
        {
            var tcs = new QueuedLoanRequest
            {
                Handler = async sp =>
                {
                    var result = await _loanService.CheckEligibility(request, loanTag, true);
                    return new OkObjectResult(result);
                }
            };

            await _loanRequestChannel.Writer.WriteAsync(tcs);
            return await tcs.CompletionSource.Task;
        }
        /// <summary>
        /// Applies for a loan based on the specified loan tag.
        /// </summary>
        /// <param name="loanTag">The identifier for the loan product.</param>
        /// <param name="request">The application request payload.</param>
        /// <returns>Returns the result of the loan application.</returns>
        [AuthorizeByKey]
        [HttpPost("apply-for-loan/{loanTag}")]
        public async Task<IActionResult> ApplyForLoan(string loanTag, [FromBody] ApplyForLoanRequest request)
        {
            var tcs = new QueuedLoanRequest
            {
                Handler = async sp =>
                {
                    var result = await _loanService.ApplyForLoan(request, loanTag, true);
                    return new OkObjectResult(result);
                }
            };

            await _loanRequestChannel.Writer.WriteAsync(tcs);
            return await tcs.CompletionSource.Task;
        }
        /// <summary>
        /// Repays the principal amount of a loan.
        /// </summary>
        /// <param name="loanTag">The identifier for the loan product.</param>
        /// <param name="request">The principal repayment request.</param>
        /// <returns>Returns the result of the repayment operation.</returns>
        [AuthorizeByKey]
        [HttpPost("repay-principal/{loanTag}")]
        public async Task<IActionResult> RepayPrincipal(string loanTag, [FromBody] RepayPrincipalRequest request)
        {
            var tcs = new QueuedLoanRequest
            {
                Handler = async sp =>
                {
                    var result = await _loanService.RepayPrincipal(request, loanTag, true);
                    return new OkObjectResult(result);
                }
            };

            await _loanRequestChannel.Writer.WriteAsync(tcs);
            return await tcs.CompletionSource.Task;
        }
        /// <summary>
        /// Charges a penalty on a loan.
        /// </summary>
        /// <param name="loanTag">The identifier for the loan product.</param>
        /// <param name="request">The penalty charge request payload.</param>
        /// <returns>Returns the result of charging the penalty.</returns>
        [AuthorizeByKey]
        [HttpPost("charge-penalty/{loanTag}")]
        public async Task<IActionResult> ChargePenalty(string loanTag, [FromBody] ChargePenaltyRequest request)
        {
            var tcs = new QueuedLoanRequest
            {
                Handler = async sp =>
                {
                    var result = await _loanService.ChargePenalty(request, loanTag);
                    return new OkObjectResult(result);
                }
            };

            await _loanRequestChannel.Writer.WriteAsync(tcs);
            return await tcs.CompletionSource.Task;
        }
        /// <summary>
        /// Initiates litigation for a loan.
        /// </summary>
        /// <param name="request">The litigation initiation request payload.</param>
        /// <returns>Returns the result of the litigation initiation.</returns>
        [AuthorizeByKey]
        [HttpPost("initiate-litigation")]
        public async Task<IActionResult> InitiateLitigation([FromBody] UpdateLitigationRequest request)
        {
            var tcs = new QueuedLoanRequest
            {
                Handler = async sp =>
                {
                    var result = await _loanService.InitiateLitigation(request);
                    return new OkObjectResult(result);
                }
            };

            await _loanRequestChannel.Writer.WriteAsync(tcs);
            return await tcs.CompletionSource.Task;
        }
        [AuthorizeByKey]
        [HttpPost("remove-litigation")]
        public async Task<IActionResult> RemoveLitigation([FromBody] UpdateLitigationRequest request)
        {
            var tcs = new QueuedLoanRequest
            {
                Handler = async sp =>
                {
                    var result = await _loanService.RemoveLitigation(request);
                    return new OkObjectResult(result);
                }
            };

            await _loanRequestChannel.Writer.WriteAsync(tcs);
            return await tcs.CompletionSource.Task;
        }
        /// <summary>
        /// Closes a loan.
        /// </summary>
        /// <param name="request">The loan close request payload.</param>
        /// <returns>Returns the result of the close operation.</returns>
        [AuthorizeByKey]
        [HttpPost("close")]
        public async Task<IActionResult> CloseLoan([FromBody] CloseLoanRequest request)
        {
            var tcs = new QueuedLoanRequest
            {
                Handler = async sp =>
                {
                    var result = await _loanService.CloseLoan(request);
                    return new OkObjectResult(result);
                }
            };

            await _loanRequestChannel.Writer.WriteAsync(tcs);
            return await tcs.CompletionSource.Task;
        }
        /// <summary>
        /// Retrieves loan requests for the given loan tag.
        /// </summary>
        /// <param name="loanTag">The loan tag to filter requests.</param>
        /// <param name="request">The filtering request payload.</param>
        /// <returns>Returns a list of loan requests.</returns>
        [AuthorizeScope]
        [HttpGet("get-loan-requests/{loanTag}")]
        public async Task<IActionResult> GetLoanRequests(string loanTag, [FromQuery] GetLoanRequestsRequest request)
        {
            var tcs = new QueuedLoanRequest
            {
                Handler = async sp =>
                {
                    var result = await _loanService.GetLoanRequests(loanTag, request);
                    return new OkObjectResult(result);
                }
            };

            await _loanRequestChannel.Writer.WriteAsync(tcs);
            return await tcs.CompletionSource.Task;
        }
        /// <summary>
        /// Retrieves the count of loan requests by status for the specified loan tag.
        /// </summary>
        /// <param name="loanTag">The identifier for the loan product.</param>
        /// <param name="request">The request containing filter criteria.</param>
        /// <returns>Returns the count of loan requests grouped by status.</returns>
        [AuthorizeScope]
        [HttpGet("get-loan-requests-count-by-status/{loanTag}")]
        public async Task<IActionResult> GetLoanRequestsCountByStatus(string loanTag, [FromQuery] GetLoanRequestsCountByStatusRequest request)
        {
            var tcs = new QueuedLoanRequest
            {
                Handler = async sp =>
                {
                    var result = await _loanService.GetLoanRequestsCountByStatus(loanTag, request);
                    return new OkObjectResult(result);
                }
            };

            await _loanRequestChannel.Writer.WriteAsync(tcs);
            return await tcs.CompletionSource.Task;
        }
        /// <summary>
        /// Retrieves tenant monitoring information grouped by account type.
        /// </summary>
        /// <param name="loanTag">The identifier for the loan product.</param>
        /// <param name="request">The request payload containing filter options.</param>
        /// <returns>Returns monitoring data grouped by account type.</returns>
        [AuthorizeScope]
        [HttpGet("get-tenant-monitoring-by-account-type/{loanTag}")]
        public async Task<IActionResult> GetTenantMonitoringByAccountType(string loanTag, [FromQuery] GetTenantMonitoringByAccountTypeRequest request)
        {
            var tcs = new QueuedLoanRequest
            {
                Handler = async sp =>
                {
                    var result = await _loanService.GetTenantMonitoringByAccountType(loanTag, request);
                    return new OkObjectResult(result);
                }
            };

            await _loanRequestChannel.Writer.WriteAsync(tcs);
            return await tcs.CompletionSource.Task;
        }
        ///// <summary>
        ///// Retrieves the ledger account balances filtered by tag.
        ///// </summary>
        ///// <param name="loanTag">The loan tag to filter accounts.</param>
        ///// <param name="request">The request payload with filtering tags.</param>
        ///// <returns>Returns a list of ledger account balances.</returns>
        //[AuthorizeScope]
        //[HttpGet("get-ledger-account-balance-by-tag/{loanTag}")]
        //public async Task<IActionResult> GetLedgerAccountBalanceByTag(string loanTag, [FromQuery] GetLedgerAccountBalanceByTagsRequest request)
        //{
        //    var tcs = new QueuedLoanRequest
        //    {
        //        Handler = async sp =>
        //        {
        //            var result = await _loanService.GetLedgerAccountBalanceByTags(loanTag, request);
        //            return new OkObjectResult(result);
        //        }
        //    };

        //    await _loanRequestChannel.Writer.WriteAsync(tcs);
        //    return await tcs.CompletionSource.Task;
        //}
        ///// <summary>
        ///// Retrieves tenant receivable accounts from the ledger based on the specified loan tag.
        ///// </summary>
        ///// <param name="loanTag">The loan tag to filter tenant accounts.</param>
        ///// <param name="request">The request payload with filtering details.</param>
        ///// <returns>Returns a list of tenant receivable accounts.</returns>
        //[AuthorizeScope] 
        //[HttpGet("get-ledger-tenant-accounts-receivables/{loanTag}")]
        //public async Task<IActionResult> GetLedgerTenantAccountsReceivables(string loanTag, [FromQuery] GetLedgerTenantAccountsReceivablesRequest request)
        //{
        //    var tcs = new QueuedLoanRequest
        //    {
        //        Handler = async sp =>
        //        {
        //            var result = await _loanService.GetLedgerTenantAccountsReceivables(loanTag, request);
        //            return new OkObjectResult(result);
        //        }
        //    };

        //    await _loanRequestChannel.Writer.WriteAsync(tcs);
        //    return await tcs.CompletionSource.Task;
        //}
        /// <summary>
        /// Retrieves the collected profit for tenant accounts from the ledger.
        /// </summary>
        /// <param name="loanTag">The loan tag used to filter the records.</param>
        /// <param name="request">The request payload with filtering options.</param>
        /// <returns>Returns the profit collected per account.</returns>
        [AuthorizeScope]
        [HttpGet("get-ledger-tenant-accounts-profit-collected/{loanTag}")]
        public async Task<IActionResult> GetLedgerTenantAccountsProfitCollected(string loanTag, [FromQuery] GetLedgerTenantAccountsProfitCollectedRequest request)
        {
            var tcs = new QueuedLoanRequest
            {
                Handler = async sp =>
                {
                    var result = await _loanService.GetLedgerTenantAccountsProfitCollected(loanTag, request);
                    return new OkObjectResult(result);
                }
            };

            await _loanRequestChannel.Writer.WriteAsync(tcs);
            return await tcs.CompletionSource.Task;
        }
        /// <summary>
        /// Retrieves the total collected loan amount from the ledger for the specified loan tag.
        /// </summary>
        /// <param name="loanTag">The loan tag to filter data.</param>
        /// <param name="request">The request containing filter options.</param>
        /// <returns>Returns the total collected loan amount.</returns>
        [AuthorizeScope]
        [HttpGet("get-ledger-loan-amount-collected/{loanTag}")]
        public async Task<IActionResult> GetLedgerLoanAmountCollected(string loanTag, [FromQuery] GetLedgerLoanAmountCollectedRequest request)
        {
            var tcs = new QueuedLoanRequest
            {
                Handler = async sp =>
                {
                    var result = await _loanService.GetLedgerLoanAmountCollected(loanTag, request);
                    return new OkObjectResult(result);
                }
            };

            await _loanRequestChannel.Writer.WriteAsync(tcs);
            return await tcs.CompletionSource.Task;
        }
        /// <summary>
        /// Retrieves the total loan amount disbursed per class for a given loan tag.
        /// </summary>
        /// <param name="loanTag">The loan product tag.</param>
        /// <param name="request">The request payload with filters for aggregation.</param>
        /// <returns>Returns the total loan amount grouped by class.</returns>
        [AuthorizeScope]
        [HttpGet("get-loans-total-amount-per-class/{loanTag}")]
        public async Task<IActionResult> GetLoansTotalAmountPerClass(string loanTag, [FromQuery] GetLoansTotalAmountPerClassRequest request)
        {
            var tcs = new QueuedLoanRequest
            {
                Handler = async sp =>
                {
                    var result = await _loanService.GetLoansTotalAmountPerClass(loanTag, request);
                    return new OkObjectResult(result);
                }
            };

            await _loanRequestChannel.Writer.WriteAsync(tcs);
            return await tcs.CompletionSource.Task;
        }
        /// <summary>
        /// Retrieves the loan recovery rate per class for a given loan tag.
        /// </summary>
        /// <param name="loanTag">The identifier for the loan product.</param>
        /// <param name="request">The request containing filter criteria.</param>
        /// <returns>Returns the recovery rate for each class.</returns>
        [AuthorizeScope]
        [HttpGet("get-loans-recovery-rate-per-class/{loanTag}")]
        public async Task<IActionResult> GetLoansRecoveryRatePerClass(string loanTag, [FromQuery] GetLoansRecoveryRatePerClassRequest request)
        {
            var tcs = new QueuedLoanRequest
            {
                Handler = async sp =>
                {
                    var result = await _loanService.GetLoansRecoveryRatePerClass(loanTag, request);
                    return new OkObjectResult(result);
                }
            };

            await _loanRequestChannel.Writer.WriteAsync(tcs);
            return await tcs.CompletionSource.Task;
        }
        /// <summary>
        /// Retrieves bad debt information for the specified loan tag.
        /// </summary>
        /// <param name="loanTag">The loan product tag.</param>
        /// <param name="request">The request payload with filter parameters.</param>
        /// <returns>Returns bad debt figures and breakdowns.</returns>
        [AuthorizeScope]
        [HttpGet("get-bad-debt/{loanTag}")]
        public async Task<IActionResult> GetBadDebt(string loanTag, [FromQuery] GetBadDebtRequest request)
        {
            var tcs = new QueuedLoanRequest
            {
                Handler = async sp =>
                {
                    var result = await _loanService.GetBadDebt(loanTag, request);
                    return new OkObjectResult(result);
                }
            };

            await _loanRequestChannel.Writer.WriteAsync(tcs);
            return await tcs.CompletionSource.Task;
        }
        /// <summary>
        /// Retrieves ledger status information grouped by account type for the specified loan tag.
        /// </summary>
        /// <param name="loanTag">The identifier tag of the loan product.</param>
        /// <param name="request">The request payload containing filter and query parameters.</param>
        /// <returns>Returns an object containing the ledger status and breakdown by account type.</returns>
        [AuthorizeScope]
        [HttpGet("get-ledger-status-by-account-type-tag/{loanTag}")]
        public async Task<IActionResult> GetLedgerStatusByAccountTypeTag(string loanTag, [FromQuery] GetLedgerStatusByAccountTypeTagRequest request)
        {
            var tcs = new QueuedLoanRequest
            {
                Handler = async sp =>
                {
                    var result = await _loanService.GetLedgerStatusByAccountTypeTag(loanTag, request);
                    return new OkObjectResult(result);
                }
            };

            await _loanRequestChannel.Writer.WriteAsync(tcs);
            return await tcs.CompletionSource.Task;
        }
        [AuthorizeScope]
        [HttpGet("get-distributed-loan-amount/{loanTag}")]
        public async Task<IActionResult> GetDistributedLoanAmount(string loanTag, [FromQuery] GetDistributedLoanAmountRequest request)
        {
            var tcs = new QueuedLoanRequest
            {
                Handler = async sp =>
                {
                    var result = await _loanService.GetDistributedLoanAmount(loanTag, request);
                    return new OkObjectResult(result);
                }
            };

            await _loanRequestChannel.Writer.WriteAsync(tcs);
            return await tcs.CompletionSource.Task;
        }
        [AuthorizeScope]
        [HttpGet("get-collected-amount-report/{loanTag}")]
        public async Task<IActionResult> GetCollectedAmountReport(string loanTag, [FromQuery] GetCollectedAmountReportRequest request)
        {
            var tcs = new QueuedLoanRequest
            {
                Handler = async sp =>
                {
                    var result = await _loanService.GetCollectedAmountReport(loanTag, request);
                    return new OkObjectResult(result);
                }
            };

            await _loanRequestChannel.Writer.WriteAsync(tcs);
            return await tcs.CompletionSource.Task;
        }
        [AuthorizeScope]
        [HttpGet("get-tenant-lent-amount/{loanTag}")]
        public async Task<IActionResult> GetTenantLentAmount(string loanTag, [FromQuery] GetTenantLentAmountRequest request)
        {
            var tcs = new QueuedLoanRequest
            {
                Handler = async sp =>
                {
                    var result = await _loanService.GetTenantLentAmount(loanTag, request);
                    return new OkObjectResult(result);
                }
            };

            await _loanRequestChannel.Writer.WriteAsync(tcs);
            return await tcs.CompletionSource.Task;
        }
        [AuthorizeScope]
        [HttpGet("get-profit-report/{loanTag}")]
        public async Task<IActionResult> GetProfitReport(string loanTag, [FromQuery] GetProfitReportRequest request)
        {
            var tcs = new QueuedLoanRequest
            {
                Handler = async sp =>
                {
                    var result = await _loanService.GetProfitReport(loanTag, request);
                    return new OkObjectResult(result);
                }
            };

            await _loanRequestChannel.Writer.WriteAsync(tcs);
            return await tcs.CompletionSource.Task;
        }
    }
}