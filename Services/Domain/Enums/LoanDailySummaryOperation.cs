using MontyMobile.SI.Enums.Attributes;

namespace Lending.Core.Domain.Enums
{
    public enum LoanDailySummaryOperation
    {
        [Tag("APPLY")]
        Apply = 0,
        [Tag("COLLECTED")]
        Collected = 1,
        [Tag("PENALTY")]
        Penalty = 2
    }
}
