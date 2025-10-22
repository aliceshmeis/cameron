using Lending.Core.Persistence.Context;
using Lending.Core.Persistence.IRepository;
using MontyMobile.SI.Base.Repository;
using MontyMobile.SI.Data.Entities.Catalog;

namespace Lending.Core.Persistence.Repository
{
    public class ItemRepository : GenericRepository<Item>, IItemRepository
    {
        private readonly CoreDbContext _dbContext;
        public ItemRepository(IServiceProvider serviceProvider, CoreDbContext dbContext) : base(serviceProvider, dbContext)
        {
            _dbContext = dbContext;
        }
    }
}
