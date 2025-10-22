using FluentValidation.AspNetCore;
using Lending.Core.Business.IServices;
using Lending.Core.Business.JournalChannel;
using Lending.Core.Business.JournalConsumers;
using Lending.Core.Business.Mappings;
using Lending.Core.Business.Services;
using Lending.Core.Domain.Enums;
using Lending.Core.Domain.Models.Dtos.Loan;
using Lending.Core.Persistence.Context;
using Lending.Core.Persistence.IRepository;
using Lending.Core.Persistence.Repository;
using Lending.Core.Persistence.UnitOfWork;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MontyMobile.SI.Base.Exceptions;
using MontyMobile.SI.Data;
using Transaction.Core;

namespace Lending.Core
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection RegisterLendingCore(this IServiceCollection services, IConfiguration configuration)
        {
            services.RegisterConnection(configuration);

            services.RegisterRepositories();

            services.RegisterCommonServices();

            services.RegisterTransactionCore(configuration);

            services.RegisterServices();

            return services;

        }

        private static IServiceCollection RegisterServices(this IServiceCollection services)
        {
            #region Services

            services.AddScoped<ILoanService, LoanService>();
            services.AddScoped<IScoringService, ScoringService>();

            services.AddSingleton<IJournalQueue<LoanSummaryCalculationDto, LoanDailySummaryOperation>, JournalQueue<LoanSummaryCalculationDto, LoanDailySummaryOperation>>();
            services.AddHostedService<DailyLoanSummaryConsumer>();
            services.RegisterQuartzJobs(20);

            #endregion

            return services;

        }

        private static IServiceCollection RegisterCommonServices(this IServiceCollection services)
        {
            services.RegisterAutoMapper();
            services.RegisterValidators();
            return services;
        }

        private static IServiceCollection RegisterAutoMapper(this IServiceCollection services)
        {
            #region Mapper

            services.AddAutoMapper(typeof(LoanMappingProfile));

            #endregion

            return services;
        }

        private static IServiceCollection RegisterValidators(this IServiceCollection services)
        {
            services.AddFluentValidationAutoValidation().AddFluentValidationClientsideAdapters();

            #region Validators


            #endregion

            return services;

        }

        private static IServiceCollection RegisterConnection(this IServiceCollection services, IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            if (connectionString == null)
                throw new NullException("The Connection String cannot be empty.");

            services.AddEntityFrameworkNpgsql().AddDbContext<CoreDbContext>(options =>
            {
                options.UseNpgsql(connectionString, builder =>
                {
                    builder.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null);
                });
            });

            AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

            return services;
        }


        private static IServiceCollection RegisterRepositories(this IServiceCollection services)
        {
            services.AddScoped<ICoreUnitOfWork, CoreUnitOfWork>();

            #region Repositories

            services.AddScoped<IClientRepository, ClientRepository>();
            services.AddScoped<IClientCategoryRepository, ClientCategoryRepository>();
            services.AddScoped<IItemRepository, ItemRepository>();
            services.AddScoped<IItemTypeRepository, ItemTypeRepository>();
            services.AddScoped<IItemCategoryRepository, ItemCategoryRepository>();
            services.AddScoped<ILoanRepository, LoanRepository>();



            #endregion

            return services;
        }
    }
}
