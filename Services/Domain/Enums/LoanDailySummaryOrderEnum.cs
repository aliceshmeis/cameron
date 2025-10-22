using MontyMobile.SI.Enums.Attributes;

namespace Lending.Core.Domain.Enums
{
    public enum LoanDailySummaryOrderEnum
    {
        [Tag("DATE")]
        Date = 1,
        [Tag("TOTAL_LENDING_AMOUNT")]
        TotalLendingAmount = 2,
        [Tag("NUMBER_OF_LOANS")]
        NumberOfLoans = 3,
    }
}
