using API.Controllers;
using API.Enums;
using Lending.Core.Business.IServices;
using Lending.Core.Domain.Models.Request.Loan;
using Lending.Core.Domain.Models.Request.Loan.LoanSummary;
using Microsoft.AspNetCore.Authorization;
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
    public class DashboardController : MainController
    {
        private readonly ILoanService _loanService;
        /// <summary>
        /// Initializes a new instance of the <see cref="DashboardController"/> class.
        /// </summary>
        /// <param name="serviceProvider">Service provider for resolving dependencies.</param>
        /// <param name="loanService">Loan service used to process loan operations.</param> 
        public DashboardController(IServiceProvider serviceProvider, ILoanService loanService) : base(serviceProvider)
        {
            _loanService = loanService;
            _controllerCode = (int)ControllerCodeEnum.Dashboard_Admin;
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

        /// <summary>
        /// Loan daily summary.
        /// </summary>
        /// <param name="request"></param>
        /// <returns>Returns daily summary for loans</returns>
        [AuthorizeScope]
        [HttpPost("loan-summary-report")]
        public async Task<IActionResult> LoanSummaryReport([FromBody] GetLoanDailySummaryRequest request)
        {
            return await ExecuteOperation(async () => await _loanService.GetLoanSummaryReport(request));
        }



        /// <summary>
        /// Loan daily summary.
        /// </summary>
        /// <param name="request"></param>
        /// <returns>Returns daily summary for loans</returns>
        [AuthorizeScope]
        [HttpGet("periods")]
        public async Task<IActionResult> GetLoanSummaryReportPeriods()
        {
            return await ExecuteOperation(async () => await _loanService.GetLoanSummaryReportPeriods());
        }

    }
}
