using API.Filters;
using Billing.Core.Business;
using Lending.Core;
using Lending.Core.Business.Services.BackgroundWorkers;
using Lending.Core.Domain.Models.Request;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;
using MontyMobile.Provider.Localization;
using MontyMobile.SI.Base;
using MontyMobile.SI.Base.Configurations;
using MontyMobile.SI.Base.Model;
using MontyMobile.SI.Data;
using MontyMobile.SI.Data.Helper;
using Newtonsoft.Json;
using System.Reflection;
using System.Threading.Channels;

namespace API
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection RegisterAllServices(this IServiceCollection services, IConfiguration configuration, IWebHostEnvironment environment)
        {
            configuration = BuildConfigurations(environment);

            // Add services to the container.

            services.AddControllersWithOptions();
            services.AddEndpointsApiExplorer();
            services.AddSwagger();

            services.AddApiVersioning(config =>
            {
                config.DefaultApiVersion = new ApiVersion(1, 0);
                config.AssumeDefaultVersionWhenUnspecified = true;
                config.ReportApiVersions = true;
            });

            services.RegisterBase(configuration);

            var connectionString = configuration.GetConnectionString("DefaultConnection");
            if (connectionString == null)
                throw new Exception("The Connection String cannot be empty.");

            ApplicationConfiguration.DefaultConnection = connectionString;

            services.RegisterSIData(configuration, connectionString);

            services.AddHttpContextAccessor();

            services.RegisterLendingCore(configuration);

            services.RegisterBillingBusiness(configuration, connectionString);

            services.RegisterProviderLocalization();

            services.AddSingleton(Channel.CreateUnbounded<QueuedLoanRequest>());

            services.AddHostedService<LoanRequestWorker>();

            return services;
        }

        private static IServiceCollection AddControllersWithOptions(this IServiceCollection services)
        {
            services.AddControllers()
                .AddNewtonsoftJson(options =>
                {
                    options.SerializerSettings.ReferenceLoopHandling = ReferenceLoopHandling.Ignore;
                })
                //.AddJsonOptions(options =>
                //{
                //    options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
                //})
                .AddXmlSerializerFormatters()
                .ConfigureApiBehaviorOptions(options =>
                {
                    options.SuppressModelStateInvalidFilter = true;
                });

            return services;
        }

        private static IServiceCollection AddSwagger(this IServiceCollection services)
        {
            services.AddVersionedApiExplorer(o =>
            {
                o.GroupNameFormat = "'v'VVV";
                o.SubstituteApiVersionInUrl = true;
                o.DefaultApiVersion = new ApiVersion(1, 0);
            });

            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo { Title = "{{Service}} APIs V1", Version = "v1" });
                c.SwaggerDoc("v1.1", new OpenApiInfo { Title = "{{Service}} APIs V1.1", Version = "v1.1" });
                c.SwaggerDoc("v1.2", new OpenApiInfo { Title = "{{Service}} APIs V1.2", Version = "v1.2" });
                // Configure Swagger to include the JWT token in the request header
                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Description = "JWT Authorization header using the Bearer scheme",
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer"
                });
                c.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            }
                        },
                        new string[] { }
                    }
                });
                c.OperationFilter<HeaderSwaggerAttribute>();
                c.OperationFilter<SwaggerProducesOperationFilter>();
                var xmlFilename = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
                c.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFilename));
            });

            return services;
        }

        private static IConfigurationRoot BuildConfigurations(IWebHostEnvironment environment)
        {
            return new ConfigurationBuilder()
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .AddJsonFile($"appsettings.{environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
                .AddEnvironmentVariables()
                .Build();
        }

        public static WebApplication ConfigurePipeline(this WebApplication app)
        {
            app.UseRouting();

            var baseSettings = app.Configuration.GetSection("BaseSettings").Get<BaseSettingsConfig>();

            // Configure the HTTP request pipeline.
            if (baseSettings != null && baseSettings.EnableSwagger)
            {
                app.UseSwagger();
                app.UseSwaggerUI(c =>
                {
                    c.SwaggerEndpoint("/swagger/v1/swagger.json", "V1");
                });
            }

            app.UseBaseMiddlewares();

            app.UseCommonMiddlewares();

            app.UseAuthentication();

            app.UseHttpsRedirection();

            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
                endpoints.MapEndpointSIData();
            });

            app.MapControllers();

            app.GenerateScopesAsync("LENDING_CORE");

            return app;
        }
    }
}
