using Lending.Core.Domain.Models.Dtos;
using MontyMobile.SI.Base.Model;

namespace Lending.Core.Domain.Models.Response.Loan
{
    public class GetLoanResponse : BasePagingResponse
    {
        public List<LoanDto> Loan { get; set; }
    }
}
