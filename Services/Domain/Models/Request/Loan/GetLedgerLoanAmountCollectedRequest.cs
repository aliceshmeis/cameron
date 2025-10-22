namespace Lending.Core.Domain.Models.Request.Loan
{
    public class GetLedgerLoanAmountCollectedRequest
    {
        public long? dateFrom { get; set; }
        public long? dateTo { get; set; }
    }
}
