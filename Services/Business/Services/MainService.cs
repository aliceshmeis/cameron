using Lending.Core.Persistence.UnitOfWork;
using Microsoft.Extensions.DependencyInjection;
using MontyMobile.Provider.Localization.Manager;
using MontyMobile.SI.Base.Service;

namespace Lending.Core.Business.Services
{
    public class MainService : BaseService<ICoreUnitOfWork>
    {
        protected readonly ILocalizationManager _localizationManager;

        public MainService(IServiceProvider serviceProvider) : base(serviceProvider)
        {
            _localizationManager = serviceProvider.GetRequiredService<ILocalizationManager>();
        }
    }
}
