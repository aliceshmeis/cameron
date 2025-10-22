using Lending.Core.Persistence.Context;
using Lending.Core.Persistence.IRepository;
using MontyMobile.SI.Base.Repository;
using MontyMobile.SI.Data.Entities.Catalog;

namespace Lending.Core.Persistence.Repository
{
    public class ItemCategoryRepository : GenericRepository<ItemCategory>, IItemCategoryRepository
    {
        private readonly CoreDbContext _dbContext;
        public ItemCategoryRepository(IServiceProvider serviceProvider, CoreDbContext dbContext) : base(serviceProvider, dbContext)
        {
            _dbContext = dbContext;
        }
    }
}
