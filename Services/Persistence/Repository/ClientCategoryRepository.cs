using Lending.Core.Persistence.Context;
using Lending.Core.Persistence.IRepository;
using MontyMobile.SI.Base.Repository;
using MontyMobile.SI.Data.Entities.Member;

namespace Lending.Core.Persistence.Repository
{
    public class ClientCategoryRepository : GenericRepository<ClientCategory>, IClientCategoryRepository
    {
        private readonly CoreDbContext _dbContext;
        public ClientCategoryRepository(IServiceProvider serviceProvider, CoreDbContext dbContext) : base(serviceProvider, dbContext)
        {
            _dbContext = dbContext;
        }
    }
}
