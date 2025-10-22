using Lending.Core.Persistence.IRepository;
using MontyMobile.SI.Data.IUnitOfWork;

namespace Lending.Core.Persistence.UnitOfWork
{
    public interface ICoreUnitOfWork : ICommonUnitOfWork
    {
        #region Repositories

        IClientRepository ClientRepository { get; }
        IClientCategoryRepository ClientCategoryRepository { get; }
        IItemRepository ItemRepository { get; }
        IItemTypeRepository ItemTypeRepository { get; }
        IItemCategoryRepository ItemCategoryRepository { get; }
        ILoanRepository LoanRepository { get; }

        #endregion
    }
}
