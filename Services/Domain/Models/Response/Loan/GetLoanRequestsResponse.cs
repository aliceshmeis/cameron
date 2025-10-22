using Lending.Core.Domain.Models.Dtos.FN_SP;
using MontyMobile.SI.Base.Model;

namespace Lending.Core.Domain.Models.Response.Loan
{
    public class GetLoanRequestsResponse : BasePagingResponse
    {
        public List<RequestsReport>? requestReport { get; set; }

    }
}
