using Lending.Core.Persistence.Context;
using Lending.Core.Persistence.IRepository;
using Microsoft.Extensions.DependencyInjection;
using MontyMobile.SI.Data.UnitOfWork;

namespace Lending.Core.Persistence.UnitOfWork
{
    public class CoreUnitOfWork : CommonUnitOfWork, ICoreUnitOfWork
    {
        #region Repositories

        public IClientRepository ClientRepository { get; }
        public IClientCategoryRepository ClientCategoryRepository { get; }
        public IItemRepository ItemRepository { get; }
        public IItemTypeRepository ItemTypeRepository { get; }
        public IItemCategoryRepository ItemCategoryRepository { get; }
        public ILoanRepository LoanRepository { get; }

        #endregion

        public CoreUnitOfWork(IServiceProvider serviceProvider, CoreDbContext dbContext) : base(serviceProvider, dbContext)
        {
            #region Repositories Init

            ClientRepository = serviceProvider.GetRequiredService<IClientRepository>();
            ClientCategoryRepository = serviceProvider.GetRequiredService<IClientCategoryRepository>();
            ItemRepository = serviceProvider.GetRequiredService<IItemRepository>();
            ItemTypeRepository = serviceProvider.GetRequiredService<IItemTypeRepository>();
            ItemCategoryRepository = serviceProvider.GetRequiredService<IItemCategoryRepository>();
            LoanRepository = serviceProvider.GetRequiredService<ILoanRepository>();

            #endregion
        }

    }
}
