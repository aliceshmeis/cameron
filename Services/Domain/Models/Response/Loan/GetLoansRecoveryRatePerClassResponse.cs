using Lending.Core.Domain.Models.Dtos.FN_SP;

namespace Lending.Core.Domain.Models.Response.Loan
{
    public class GetLoansRecoveryRatePerClassResponse
    {
        public List<LoansRecoveryRatePerClass> LoansTotalAmountPerClass { get; set; }
    }
}
