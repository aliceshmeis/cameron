namespace Lending.Core.Domain.Models.Dtos
{
    public class LoanFee
    {
        public string? FeeName { get; set; }
        public decimal FeeValue { get; set; }
        public string? FeeDescription { get; set; }
        public long FeeCurrencyId { get; set; }

    }
}
