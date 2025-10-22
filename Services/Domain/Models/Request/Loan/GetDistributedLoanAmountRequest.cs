using MontyMobile.SI.Base.Model;

namespace Lending.Core.Domain.Models.Request.Loan
{
    public class GetDistributedLoanAmountRequest : BasePagingRequest
    {
        public long? DateFrom { get; set; }
        public long? DateTo { get; set; }
    }
}
