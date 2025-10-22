using Lending.Core.Domain.Models.Dtos;

namespace Lending.Core.Domain.Models.Response.Loan
{
    public class GetDistributedLoanAmountResponse
    {
        public List<DistributedLoanAmount>? DistributedLoanAmount { get; set; }
    }
}
