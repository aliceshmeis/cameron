using Lending.Core.Domain.Models.Request;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Threading.Channels;

namespace Lending.Core.Business.Services.BackgroundWorkers
{
    public class LoanRequestWorker : BackgroundService
    {
        private readonly Channel<QueuedLoanRequest> _channel;
        private readonly IServiceProvider _serviceProvider;

        public LoanRequestWorker(Channel<QueuedLoanRequest> channel, IServiceProvider serviceProvider)
        {
            _channel = channel;
            _serviceProvider = serviceProvider;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var reader = _channel.Reader;

            while (await reader.WaitToReadAsync(stoppingToken))
            {
                while (reader.TryRead(out var request))
                {
                    try
                    {
                        using var scope = _serviceProvider.CreateScope();
                        var result = await request.Handler(scope.ServiceProvider);
                        request.CompletionSource.SetResult(result);
                    }
                    catch (Exception ex)
                    {
                        request.CompletionSource.SetException(ex);
                    }
                }
            }
        }
    }
}
