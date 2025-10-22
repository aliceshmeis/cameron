using Lending.Core.Domain.Enums;

namespace Lending.Core.Domain.Models.Dtos.Loan
{
    public class LoanDailySummarySortTagDto
    {  
        public string Name { get; set; } = string.Empty;
   
        public LoanDailySummaryOrderEnum Value { get; set; }
        public string Tag { get; set; } = string.Empty;
    }
}
