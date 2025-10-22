using Lending.Core.Domain.Models.Dtos;
using MontyMobile.SI.Base.Model;

namespace Lending.Core.Domain.Models.Response.Loan
{
    public class GetSegmentsResponse : BasePagingResponse
    {
        public List<ClassDto> Segments { get; set; }

    }
}
