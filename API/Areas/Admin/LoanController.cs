using API.Controllers;
using API.Enums;
using Lending.Core.Business.IServices;
using Lending.Core.Domain.Models.Request.Loan;
using Lending.Core.Domain.Models.Request.Loan.LoanSummary;
using Microsoft.AspNetCore.Mvc;
using MontyMobile.SI.Data.Attributes.Authorize;
using AuthorizeAttribute = MontyMobile.SI.Data.Attributes.Authorize.AuthorizeAttribute;

namespace API.Areas.Admin
{
    /// <summary>
    /// Controller for handling loan-related admin API requests.
    /// </summary>
    [ApiController]
    [ApiVersion("1.0")]
    [Route("api/admin/v{version:apiVersion}/[controller]")]
    [Authorize]
    public class LoanController : MainController
    {
        private readonly ILoanService _loanService;
        /// <summary>
        /// Initializes a new instance of the <see cref="LoanController"/> class.
        /// </summary>
        /// <param name="serviceProvider">Service provider for resolving dependencies.</param>
        /// <param name="loanService">Loan service used to process loan operations.</param> 
        public LoanController(IServiceProvider serviceProvider, ILoanService loanService) : base(serviceProvider)
        {
            _loanService = loanService;
            _controllerCode = (int)ControllerCodeEnum.Loan_Admin;
        }
        /// <summary>
        /// Update Loan Configuration.
        /// </summary>
        /// <param name="request">The request payload containing loan configurations.</param>
        /// <returns>Returns the result of updating loan configuration.</returns>
        [AuthorizeScope]
        [HttpPost("update-loan-configuration/{loanTag}")]
        public async Task<IActionResult> UpdateLoanConfiguration(string loanTag, [FromBody] UpdateLoanConfigurationRequest request)
        {
            return await ExecuteOperation(async () => await _loanService.UpdateLoanConfiguration(loanTag, request));
        }

        /// <summary>
        /// Get Loan Configuration.
        /// </summary>
        /// <param name="request">The request payload.</param>
        /// <returns>Returns loan configurations.</returns>
        [AuthorizeScope]
        [HttpGet("get-loan-configuration/{loanTag}")]
        public async Task<IActionResult> GetLoanConfiguration(string loanTag, [FromQuery] GetLoanConfigurationRequest request)
        {
            return await ExecuteOperation(async () => await _loanService.GetLoanConfiguration(loanTag, request));
        }

        /// <summary>
        /// Creates a new loan request.
        /// </summary>
        /// <param name="request">The request payload.</param>
        /// <returns>Returns list of segments.</returns>
        [AuthorizeScope]
        [HttpGet("get-segments/{loanTag}")]
        public async Task<IActionResult> GetSegments(string loanTag, [FromQuery] GetSegmentsRequest request)
        {
            return await ExecuteOperation(async () => await _loanService.GetSegments(loanTag, request));
        }
        /// <summary>
        /// Update Segment.
        /// </summary>
        /// <param name="request">The request payload.</param>
        /// <returns>Returns the result of updating segment.</returns>
        [AuthorizeScope]
        [HttpPost("update-segments/{loanTag}")]
        public async Task<IActionResult> UpdateSegments(string loanTag, [FromBody] UpdateSegmentRequest request)
        {
            return await ExecuteOperation(async () => await _loanService.UpdateSegments(loanTag, request));
        }
        /// <summary>
        /// Get Loans.
        /// </summary>
        /// <param name="request">The request payload containing loan criterias.</param>
        /// <returns>Returns the list of loans.</returns>
        [AuthorizeScope]
        [HttpGet("get-loans")]
        public async Task<IActionResult> GetLoans([FromQuery] GetLoanRequest request)
        {
            return await ExecuteOperation(async () => await _loanService.GetLoans(request));
        }

        /// <summary>
        /// Update Loan Interest Rate.
        /// </summary>
        /// <param name="request">The request payload containing interest rate.</param>
        /// <returns>Returns the result of updating loan.</returns>
        [AuthorizeScope]
        [HttpPost("update-loan-interest-rate-percentage")]
        public async Task<IActionResult> UpdateLoanInterestRate([FromBody] UpdateLoanInterestRateRequest request)
        {
            return await ExecuteOperation(async () => await _loanService.UpdateLoanInterestRate(request));
        }

        /// <summary>
        /// Get Default Loan
        /// </summary>
        /// <param name="request">The request payload.</param>
        /// <returns>Returns the default loan.</returns>
        [AuthorizeScope]
        [HttpGet("get-default-loan")]
        public async Task<IActionResult> GetDefaultLoan([FromQuery] GetDefaultLoanRequest request)
        {
            return await ExecuteOperation(async () => await _loanService.GetDefaultLoan(request));
        }

        /// <summary>
        /// Transfers funds between two tenant accounts within the system.
        /// </summary>
        /// <param name="request">The transfer request containing source and destination tenant account details, and the amount.</param>
        /// <returns>Returns the status of the transfer operation.</returns>
        [AuthorizeScope]
        [HttpPost("transfer-tenant-accounts")]
        public async Task<IActionResult> TransferTenantAccounts([FromBody] TransferTenantAccountsRequest request)
        {
            return await ExecuteOperation(async () => await _loanService.TransferTenantAccounts(request));
        }

        /// <summary>
        /// Loan daily summary.
        /// </summary>
        /// <param name="request"></param>
        /// <returns>Returns daily summary for loans</returns>
        [AuthorizeScope]
        [HttpPost("daily-loan-summary")]
        public async Task<IActionResult> DailyLoanSummary([FromBody] GetLoanDailySummaryRequest request)
        {
            return await ExecuteOperation(async () => await _loanService.GetLoanDailySummary(request));
        }



        /// <summary>
        /// Loan daily summary.
        /// </summary>
        /// <param name="request"></param>
        /// <returns>Returns daily summary for loans</returns>
        [AuthorizeScope]
        [HttpGet("loan-summary-sort")]
        public async Task<IActionResult> LoanSummarySort([FromQuery] GetLoanDailySummarySortTagsRequest request)
        {
            return await ExecuteOperation(async () => await _loanService.GetLoanDailySummarySortTags(request));
        }
        
        ///// <summary>
        ///// Transfers funds between two client accounts associated with the same or different tenants.
        ///// </summary>
        ///// <param name="request">The transfer request containing source and destination client account details, and the amount.</param>
        ///// <returns>Returns the status of the transfer operation.</returns>
        //[AuthorizeScope]
        //[HttpPost("transfer-client-accounts")]
        //public async Task<IActionResult> TransferClientAccounts([FromBody] TransferClientAccountsRequest request)
        //{
        //    return await ExecuteOperation(async () => await _loanService.TransferClientAccounts(request));
        //}

    }
}
