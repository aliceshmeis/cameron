using Lending.Core.Domain.Models.Request;
using System.Threading.Channels;

namespace API.BackgroundTasks
{
    public class LoanRequestProcessor : BackgroundService
    {
        private readonly Channel<QueuedLoanRequest> _channel;
        private readonly IServiceProvider _serviceProvider;

        public LoanRequestProcessor(Channel<QueuedLoanRequest> channel, IServiceProvider serviceProvider)
        {
            _channel = channel;
            _serviceProvider = serviceProvider;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await foreach (var queuedRequest in _channel.Reader.ReadAllAsync(stoppingToken))
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var result = await queuedRequest.Handler(scope.ServiceProvider);
                    queuedRequest.CompletionSource.SetResult(result);
                }
                catch (Exception ex)
                {
                    queuedRequest.CompletionSource.SetException(ex);
                }
            }
        }
    }

}
