using Lending.Core.Domain.Models.Dtos.FN_SP;

namespace Lending.Core.Domain.Models.Response.Loan
{
    public class GetLoansTotalAmountPerClassResponse
    {
        public List<LoansTotalAmountPerClass> LoansTotalAmountPerClass { get; set; }
    }
}
