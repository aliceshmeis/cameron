using MontyMobile.SI.Base.Model;

namespace Lending.Core.Domain.Models.Request.Loan
{
    public class GetLoanRequestsRequest : BasePagingRequest
    {
        public string? requestId { get; set; }
        public string? MSISDN { get; set; }
        public long? dateFrom { get; set; }
        public long? dateTo { get; set; }
    }
}
