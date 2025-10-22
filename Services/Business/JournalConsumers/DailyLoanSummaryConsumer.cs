using Lending.Core.Business.IServices;
using Lending.Core.Business.JournalChannel;
using Lending.Core.Domain.Enums;
using Lending.Core.Domain.Models.Dtos.Loan;
using Microsoft.Extensions.Hosting;

namespace Lending.Core.Business.JournalConsumers
{
    public sealed class DailyLoanSummaryConsumer : BackgroundService
    {
        private readonly IJournalQueue<LoanSummaryCalculationDto, LoanDailySummaryOperation> _journalQueue;

        private readonly ILoanService _loanService;

        public DailyLoanSummaryConsumer(IJournalQueue<LoanSummaryCalculationDto, LoanDailySummaryOperation> journalQueue, ILoanService loanService)
        {
            _journalQueue = journalQueue;
            _loanService = loanService;
        }
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var message = await _journalQueue.Consume(stoppingToken);

                if (isMessageValid(message))
                {
                    await _loanService.DailyLoanSummaryUpdate(message.Values, message.Operation);
                }
            }
        }


        private bool isMessageValid(JournalItem<LoanSummaryCalculationDto, LoanDailySummaryOperation> message)
        {
            var isValid = true;

            if (message == null)
            {
                isValid = false;
                return isValid;
            }

            if (message.Values == null)
                isValid = false;


            return isValid;
        }
    }
}
