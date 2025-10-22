using AutoMapper;
using Lending.Core.Persistence.UnitOfWork;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using MontyMobile.Media.Entities;
using MontyMobile.Media.IServices;
using MontyMobile.Media.Manager.Providers.Minio;
using MontyMobile.Media.Models;
using MontyMobile.Provider.Localization.Manager;
using MontyMobile.SI.Base.Adapters;
using MontyMobile.SI.Base.Model;
using MontyMobile.SI.Base.Provider;
using MontyMobile.SI.Data.IRepository;
using MontyMobile.SI.Data.IService;
using Moq;

public class BaseTests
{
    protected readonly Mock<ICoreUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<IGlobalConfigurationRepository> _globalConfigurationRepository = new();
    private readonly Mock<IGlobalConfigurationService> _globalConfigurationService = new();
    protected readonly Mock<ILocalizationManager> _localizationManagerMock = new();
    private readonly Mock<IFileService> _fileService = new();
    private readonly Mock<AppSettings> _appSettings = new();
    protected readonly ScopeDataCarrier _scopeDataCarrier = new();
    private readonly Mock<IMapper> _mapperMock = new();
    private readonly Mock<ILogAdapter> _loggerMock = new();
    private readonly Mock<MediaConfig> _mediaConfig = new();
    private readonly Mock<IJsonAdapter> _jsonAdapterMock = new();
    private readonly Mock<IHttpContextAccessor> _httpContextAccessorMock = new();
    protected readonly Mock<IServiceProvider> _serviceProviderMock = new();
    private readonly Mock<ICacheProvider> _cacheProviderMock = new();

    public BaseTests()
    {
        _serviceProviderMock.Setup(x => x.GetService(typeof(ICoreUnitOfWork))).Returns(_unitOfWorkMock.Object);
        _serviceProviderMock.Setup(x => x.GetService(typeof(ILocalizationManager))).Returns(_localizationManagerMock.Object);
        _serviceProviderMock.Setup(x => x.GetService(typeof(IGlobalConfigurationRepository))).Returns(_globalConfigurationRepository.Object);
        _serviceProviderMock.Setup(x => x.GetService(typeof(AppSettings))).Returns(_appSettings.Object);
        _serviceProviderMock.Setup(x => x.GetService(typeof(MediaConfig))).Returns(_mediaConfig.Object);
        _serviceProviderMock.Setup(x => x.GetService(typeof(ILogAdapter))).Returns(_loggerMock.Object);
        _serviceProviderMock.Setup(x => x.GetService(typeof(IGlobalConfigurationService))).Returns(_globalConfigurationService.Object);
        _serviceProviderMock.Setup(x => x.GetService(typeof(IFileService))).Returns(_fileService.Object);
        var dummyMinioManager = new MinioManager(
            new MediaConfig
            {
                Endpoint = "localhost",
                AccessKey = "test",
                SecretKey = "test",
                WithSsl = false
            },
            new Mock<IWebHostEnvironment>().Object,
            _serviceProviderMock.Object
        );
        _serviceProviderMock.Setup(x => x.GetService(typeof(MinioManager))).Returns(dummyMinioManager);
        _serviceProviderMock.Setup(x => x.GetService(typeof(ScopeDataCarrier))).Returns(_scopeDataCarrier);
        _serviceProviderMock.Setup(x => x.GetService(typeof(IJsonAdapter))).Returns(_jsonAdapterMock.Object);
        _serviceProviderMock.Setup(x => x.GetService(typeof(IHttpContextAccessor))).Returns(_httpContextAccessorMock.Object);
        _serviceProviderMock.Setup(x => x.GetService(typeof(ICacheProvider))).Returns(_cacheProviderMock.Object);
        _serviceProviderMock.Setup(x => x.GetService(typeof(IMapper))).Returns(_mapperMock.Object);
    }
}

