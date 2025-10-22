using Microsoft.AspNetCore.Mvc;

namespace Lending.Core.Domain.Models.Request
{
    public class QueuedLoanRequest
    {
        public Func<IServiceProvider, Task<IActionResult>> Handler { get; set; }
        public TaskCompletionSource<IActionResult> CompletionSource { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    }
}
