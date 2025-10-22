using Lending.Core.Domain.Models.Dtos;
using MontyMobile.SI.Data.Entities.Catalog;
using MontyMobile.SI.Data.Entities.Member;

namespace Lending.Core.Business.Mappings
{
    public class LoanMappingProfile : AutoMapper.Profile
    {
        public LoanMappingProfile()
        {

            CreateMap<Class, ClassDto>().ReverseMap();
            CreateMap<Item, LoanDto>().ReverseMap();
        }

    }
}
