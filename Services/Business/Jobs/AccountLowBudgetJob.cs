using Lending.Core.Business.IServices;
using Lending.Core.Domain.Models.Dtos.Jobs;
using Microsoft.Extensions.DependencyInjection;
using MontyMobile.SI.Data.Models.Request;
using Quartz;

namespace Lending.Core.Business.Jobs
{
    [DisallowConcurrentExecution]
    public class AccountLowBudgetJob : BaseJob
    {
        private readonly ILoanService _loanService;
        public AccountLowBudgetJob(IServiceProvider serviceProvider) : base(serviceProvider)
        {
            _loanService = serviceProvider.GetService<ILoanService>();
        }

        protected async override Task Action()
        {
            Console.WriteLine("Start sending email to low budget accounts: " + DateTime.UtcNow);

            var request = new ProcessRequest<AccountLowBudgetDto>
            {
                TenantId = GetTenantId(),
                OperationTag = "ACCOUNT_LOW_BUDGET",
                InstanceId = 80,
                Limit = 500,
                ExecutionFunction = _loanService.SendLowBudgetEmail
            };

            await _requestService.ProcessAsync(request);

            Console.WriteLine("End sending email to low budget accounts: " + DateTime.UtcNow);
        }
    }
}
