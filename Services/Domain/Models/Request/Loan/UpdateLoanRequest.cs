using Lending.Core.Domain.Models.Dtos;

namespace Lending.Core.Domain.Models.Request.Loan
{
    public class UpdateLoanRequest
    {
        public Guid? LoanRecordGuid { get; set; }
        public decimal LoanAmount { get; set; }
        public long CurrencyId { get; set; }
        public decimal InteresetPercentage { get; set; }
        public List<LoanFee> LoanFees { get; set; }
        public List<LoanFee> LoanPenalties { get; set; }
    }
}
