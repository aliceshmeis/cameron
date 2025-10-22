using Lending.Core.Persistence.UnitOfWork;
using Microsoft.Extensions.DependencyInjection;
using MontyMobile.SI.Base.Exceptions.Tenant;
using MontyMobile.SI.Base.Model;
using MontyMobile.SI.Data.Entities.Configuration;
using MontyMobile.SI.Data.Entities.Infrastructure;
using MontyMobile.SI.Data.IService;
using MontyMobile.SI.Data.Quartz;
using Quartz;

namespace Lending.Core.Business.Jobs
{
    public abstract class BaseJob : IJob
    {
        protected readonly IRequestService _requestService;
        protected readonly ICoreUnitOfWork _unitOfWork;
        protected readonly Dictionary<Type, JobSchedule> _jobSchedules;
        protected readonly ScopeDataCarrier _scopeDataCarrier;
        protected abstract Task Action();
        public BaseJob(IServiceProvider serviceProvider)
        {
            //var assembly = typeof(MontyMobile.SI.Data.Models.Dtos.ScheduleDto).Assembly;
            //Console.WriteLine(assembly.Location);
            _requestService = serviceProvider.GetRequiredService<IRequestService>();
            _unitOfWork = serviceProvider.GetRequiredService<ICoreUnitOfWork>();
            _jobSchedules = serviceProvider.GetRequiredService<Dictionary<Type, JobSchedule>>();

            _scopeDataCarrier = serviceProvider.GetRequiredService<ScopeDataCarrier>();
            _scopeDataCarrier.LoginId = 2;
        }

        public Task Execute(IJobExecutionContext context)
        {
            // Access the JobSchedule based on the job's Type
            _jobSchedules.TryGetValue(GetType(), out var jobSchedule);

            Action().Wait();

            return Task.CompletedTask;
        }

        protected long GetTenantId()
        {
            Console.Write("Getting tenant Id.");
            var response = _unitOfWork.GetRepository<Tenant>().GetAsQueryable(x => x.TenantKey == "mtn_cameroon").FirstOrDefault();

            if (response == null)
                throw new TenantNotFoundException(message: "Tenant not found!");

            Console.Write("Getting tenant Id succeeded.");
            return response.Id;
        }
        protected long GetOperationId(string tag)
        {
            var operation = _unitOfWork.GetRepository<Operation>().GetAsQueryable(x => x.Tag == tag.ToUpper()).FirstOrDefault();

            if (operation == null)
                throw new Exception(message: "Operation not found!");

            return operation.Id;
        }
    }
}
