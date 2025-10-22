namespace Lending.Core.Domain.Models.Implementation
{
    public class LoanLimits
    {
        public bool IsValid { get; set; }
        public string? ErrorMessage { get; set; }
    }
}
