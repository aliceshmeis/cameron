using Billing.Core.IRepository;
using Billing.Core.Persistence.IRepository;
using Catalog.Core.Persistence.IRepository;
using Lending.Core.Business.JournalChannel;
using Lending.Core.Business.Services;
using Lending.Core.Domain.Entities;
using Lending.Core.Domain.Enums;
using Lending.Core.Domain.Models.Dtos;
using Lending.Core.Domain.Models.Dtos.FN_SP;
using Lending.Core.Domain.Models.Dtos.Loan;
using Lending.Core.Domain.Models.Request.Loan;
using Lending.Core.Persistence.Context;
using Lending.Core.Persistence.IRepository;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MontyMobile.Extensions.Extras;
using MontyMobile.SI.Base.Adapters;
using MontyMobile.SI.Base.Model;
using MontyMobile.SI.Base.Provider;
using MontyMobile.SI.Data.Entities.Billing;
using MontyMobile.SI.Data.Entities.Billing.Fees;
using MontyMobile.SI.Data.Entities.Catalog;
using MontyMobile.SI.Data.Entities.Configuration;
using MontyMobile.SI.Data.Entities.Member;
using MontyMobile.SI.Data.Entities.Transaction;
using MontyMobile.SI.Data.IRepository;
using MontyMobile.SI.Data.IService;
using MontyMobile.SI.Data.Resolvers;
using MontyMobile.SI.Enums;
using Moq;
using Moq.Protected;
using System.Linq.Expressions;
using System.Reflection;
using Transaction.Core.Business.IServices;
using Transaction.Core.Domain.Enums;
using Transaction.Core.Persistence.IRepository;

namespace LendingCore.Tests
{
    public class LoanServiceTests : BaseTests
    {
        //    private readonly Mock<IServiceProvider> _serviceProviderMock;
        //    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly Mock<ILoanRepository> _loanRepositoryMock = new();
        private readonly Mock<IConfiguration> _configMock = new();

        private readonly Mock<ILogAdapter> _loggerMock;
        private readonly Mock<IClientAccountRepository> _clientAccountRepositoryMock = new();
        private readonly Mock<IFeeTypeRepository> _feeTypeRepositoryMock = new();
        private readonly Mock<IFeeRepository> _feeRepositoryMock = new();
        private readonly Mock<IAccountTypeRepository> _accountTypeRepositoryMock = new();
        private readonly Mock<IAccountStatusRepository> _accountStatusRepositoryMock = new();
        private readonly Mock<ITenantAccountRepository> _tenantAccountRepositoryMock = new();
        private readonly Mock<IWebHostEnvironment> _envMock = new();
        private readonly Mock<ITransactionHeaderRepository> _transactionHeaderRepositoryMock = new();
        private readonly Mock<ITransactionLineRepository> _transactionLineRepositoryMock = new();
        private readonly CoreDbContext _dbContext;

        private readonly Mock<ScopeDataCarrier> _scopeDataCarrierMock = new();
        private readonly Mock<IGlobalConfigurationRepository> _globalConfigurationRepoMock = new();
        private readonly Mock<ICurrencyService> _currencyServiceMock = new();
        private readonly Mock<ITransactionService> _transactionServiceMock = new();
        private readonly Mock<ICacheProvider> _cacheProviderMock = new();
        private readonly Mock<IJournalQueue<LoanSummaryCalculationDto, LoanDailySummaryOperation>> _journalQueue = new();
        private readonly LoanService _loanService;

        public LoanServiceTests()
        {
            _serviceProviderMock.Setup(x => x.GetService(typeof(IFeatureCategoryDetailsRepository))).Returns(_loanRepositoryMock.Object);
            _unitOfWorkMock.Setup(u => u.LoanRepository).Returns(_loanRepositoryMock.Object);

            _loggerMock = new Mock<ILogAdapter>();

            _serviceProviderMock.Setup(s => s.GetService(typeof(ScopeDataCarrier)))
                .Returns(_scopeDataCarrierMock.Object);
            _serviceProviderMock.Setup(s => s.GetService(typeof(IGlobalConfigurationRepository)))
                .Returns(_globalConfigurationRepoMock.Object);
            _serviceProviderMock.Setup(s => s.GetService(typeof(ICurrencyService)))
                .Returns(_currencyServiceMock.Object);
            _serviceProviderMock.Setup(s => s.GetService(typeof(ITransactionService)))
                .Returns(_transactionServiceMock.Object);


            _serviceProviderMock.Setup(s => s.GetService(typeof(IConfiguration)))
                .Returns(_configMock.Object);

            _serviceProviderMock.Setup(s => s.GetService(typeof(IJournalQueue<LoanSummaryCalculationDto, LoanDailySummaryOperation>)))
               .Returns(_journalQueue.Object);


            var options = new DbContextOptionsBuilder<CoreDbContext>()
         .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
         .Options;

            // mock ITenantResolver
            var tenantResolverMock = new Mock<ITenantResolver>();
            tenantResolverMock.Setup(t => t.GetCurrentTenantGuid()).Returns(new Guid("d269902e-616f-40d4-a8fb-60dd35ad8704")); // if needed

            // configure the mock service provider
            _serviceProviderMock.Setup(sp => sp.GetService(typeof(ITenantResolver)))
                .Returns(tenantResolverMock.Object);

            // instantiate the db context
            var configMock = new Mock<IConfiguration>();
            _serviceProviderMock
    .Setup(sp => sp.GetService(typeof(IConfiguration)))
    .Returns(configMock.Object);
            _dbContext = new CoreDbContext(options, _serviceProviderMock.Object);

            var enableHashingSection = new Mock<IConfigurationSection>();
            enableHashingSection.Setup(x => x.Value).Returns("false"); // default false

            _configMock.Setup(c => c.GetSection("EnableHashing"))
                .Returns(enableHashingSection.Object);


            _loanService = new LoanService(
                _serviceProviderMock.Object,
                _clientAccountRepositoryMock.Object,
                _feeTypeRepositoryMock.Object,
                _feeRepositoryMock.Object,
                _accountTypeRepositoryMock.Object,
                _accountStatusRepositoryMock.Object,
                _tenantAccountRepositoryMock.Object,
                _envMock.Object,
                _transactionHeaderRepositoryMock.Object,
                _transactionLineRepositoryMock.Object,
                _dbContext,
                _configMock.Object
            );

            _unitOfWorkMock.Setup(u => u.LoanRepository).Returns(_loanRepositoryMock.Object);

            typeof(MainService).GetField("_unitOfWork", BindingFlags.NonPublic | BindingFlags.Instance)
                ?.SetValue(_loanService, _unitOfWorkMock.Object);

            typeof(MainService).GetField("_logger", BindingFlags.NonPublic | BindingFlags.Instance)
                ?.SetValue(_loanService, _loggerMock.Object);
        }

        [Fact]
        public async Task ChargePenalty_ShouldSucceed_WhenValidRequestGiven()
        {
            // Arrange
            string loanTag = "loan-tag-001";
            var tenantId = 123L;

            var request = new ChargePenaltyRequest
            {
                MSISDN = "612345900"
            };

            var client = new Client
            {
                Id = 1,
                Contact = new List<Contact> { new Contact { MobileNumber = request.MSISDN } }
            };

            var clientPenaltyAccounts = new List<ClientAccount>
    {
        new ClientAccount { ClientId = client.Id, AccountType = new AccountType { Tag = "PENALTY_PAYABLE" }, AccountStatus = new AccountStatus { Tag = "ACTIVE" }, AccountStatusId = 1 },
        new ClientAccount { ClientId = client.Id, AccountType = new AccountType { Tag = "PENALTY_EXPENSE" }, AccountStatus = new AccountStatus { Tag = "ACTIVE" }, AccountStatusId = 2 }
    };

            var tenantPenaltyAccounts = new List<TenantAccount>
    {
        new TenantAccount { TenantId = tenantId, AccountType = new AccountType { Tag = "PENALTY_INCOME" }, AccountStatus = new AccountStatus { Tag = "ACTIVE" } },
        new TenantAccount { TenantId = tenantId, AccountType = new AccountType { Tag = "PENALTY_RECEIVABLE" }, AccountStatus = new AccountStatus { Tag = "ACTIVE" } }
    };

            var loan = new Item
            {
                Id = 999,
                Tag = loanTag
            };

            var penalties = new List<Fee>
    {
        new Fee { ItemId = loan.Id, FlatAmount = 100m, FeeType = new FeeType { Tag = "PENALTY" } },
        new Fee { ItemId = loan.Id, FlatAmount = 50m, FeeType = new FeeType { Tag = "PENALTY" } }
    };

            var transactionHeader = new TransactionHeader
            {
                Id = 555,
                ClientId = client.Id,
                Status = new Criteria { Tag = TransactionHeaderStatusEnum.Inprogress.GetTag() },
                TotalAmount = 0m
            };

            var currency = new Currency { Id = 1 };

            // Mock _scopeDataCarrier.TenantId (use concrete mock or interface)
            //_scopeDataCarrierMock.SetupGet(s => s.TenantId).Returns(tenantId);

            // Mock GenerateJvId protected method
            var mockLoanService = new Mock<LoanService>(
         _serviceProviderMock.Object,
         _clientAccountRepositoryMock.Object,
         _feeTypeRepositoryMock.Object,
         _feeRepositoryMock.Object,
         _accountTypeRepositoryMock.Object,
         _accountStatusRepositoryMock.Object,
         _tenantAccountRepositoryMock.Object,
         _envMock.Object,
         _transactionHeaderRepositoryMock.Object,
         _transactionLineRepositoryMock.Object,
         _dbContext,
         _configMock.Object
     )
            { CallBase = true };


            mockLoanService.Protected()
                .Setup<Task<string>>("GenerateJvId", ItExpr.IsAny<int>())
                .ReturnsAsync("JV-2025-0001");

            // Mock client repository
            _unitOfWorkMock
                .Setup(u => u.ClientRepository.GetAsync(It.IsAny<Expression<Func<Client, bool>>>(), null, "Contact", 0, 0, true, false, false, true, false))
                .ReturnsAsync(new List<Client> { client });

            // Mock client accounts repository
            _clientAccountRepositoryMock
                .Setup(r => r.GetAsync(It.IsAny<Expression<Func<ClientAccount, bool>>>(), null, "AccountType", 0, 0, true, false, false, true, false))
                .ReturnsAsync(clientPenaltyAccounts);

            // Mock tenant accounts repository
            _unitOfWorkMock
                .Setup(u => u.GetRepository<TenantAccount>().GetAsync(It.IsAny<Expression<Func<TenantAccount, bool>>>(), null, "AccountStatus,AccountType", 0, 0, true, false, false, true, false))
                .ReturnsAsync(tenantPenaltyAccounts);

            // Mock currency service
            _currencyServiceMock
                .Setup(c => c.GetDefaultCurrency())
                .ReturnsAsync(currency);

            // Mock loan repository for loan item
            _unitOfWorkMock
                .Setup(u => u.ItemRepository.GetAsync(It.IsAny<Expression<Func<Item, bool>>>(), null, "", 0, 0, true, false, false, true, false))
                .ReturnsAsync(new List<Item> { loan });

            // Mock fee repository for penalties
            _feeRepositoryMock
                .Setup(f => f.GetAsync(It.IsAny<Expression<Func<Fee, bool>>>(), null, "FeeType", 0, 0, true, false, false, true, false))
                .ReturnsAsync(penalties);

            // Mock transaction header repo
            _transactionHeaderRepositoryMock
                .Setup(r => r.GetAsync(It.IsAny<Expression<Func<TransactionHeader, bool>>>(), null, "Status", 0, 0, true, false, false, true, false))
                .ReturnsAsync(new List<TransactionHeader> { transactionHeader });

            // Mock unitOfWork repository updates
            _unitOfWorkMock
                .Setup(u => u.GetRepository<LedgerEntry>().AddBulkAsync(It.IsAny<IEnumerable<LedgerEntry>>()))
                .Returns(Task.CompletedTask);

            _unitOfWorkMock
                .Setup(u => u.GetRepository<ClientAccount>().UpdateBulkAsync(It.IsAny<IEnumerable<ClientAccount>>()))
                .Returns(Task.CompletedTask);

            _unitOfWorkMock
                .Setup(u => u.GetRepository<TenantAccount>().UpdateBulkAsync(It.IsAny<IEnumerable<TenantAccount>>()))
                .Returns(Task.CompletedTask);

            _unitOfWorkMock
          .Setup(u => u.GetRepository<TransactionHeader>().UpdateAsync(It.IsAny<TransactionHeader>()))
          .ReturnsAsync((TransactionHeader th) => th);

            _unitOfWorkMock
                .Setup(u => u.GetRepository<TransactionLine>().AddAsync(It.IsAny<TransactionLine>()))
                .ReturnsAsync((TransactionLine tl) => tl);

            _unitOfWorkMock
                .Setup(u => u.SaveAsync())
                .ReturnsAsync(1);

            // Act
            var result = await mockLoanService.Object.ChargePenalty(request, loanTag);

            // Assert
            Assert.True(result.Success);
            Assert.Equal("Penalty successfully charged and recorded.", result.Message);

            _unitOfWorkMock.Verify(u => u.SaveAsync(), Times.AtLeastOnce);
            _unitOfWorkMock.Verify(u => u.GetRepository<TransactionHeader>().UpdateAsync(It.IsAny<TransactionHeader>()), Times.Once);
            _unitOfWorkMock.Verify(u => u.GetRepository<TransactionLine>().AddAsync(It.IsAny<TransactionLine>()), Times.Once);
        }

        [Fact]
        public async Task CloseLoan_WhenClientNotFound_ShouldReturnFailure()
        {
            // Arrange
            var request = new CloseLoanRequest { MSISDN = "96170000000" };

            _accountStatusRepositoryMock
                .Setup(r => r.GetAsync(It.IsAny<Expression<Func<AccountStatus, bool>>>(), null, "", 0, 0, true, false, false, true, false))
                .ReturnsAsync(new List<AccountStatus> { new AccountStatus { Id = 1, Tag = "CLOSED" } });

            _unitOfWorkMock
                .Setup(u => u.ClientRepository.GetAsync(It.IsAny<Expression<Func<Client, bool>>>(), null, "Contact", 0, 0, true, false, false, true, false))
                .ReturnsAsync(new List<Client>()); // No client found

            // Act
            var result = await _loanService.CloseLoan(request);

            // Assert
            Assert.False(result.Success);
        }
        [Fact]
        public async Task InitiateLitigation_WithValidMSISDN_ShouldMarkAccountsAsUnderLitigationAndReturnSuccess()
        {
            // Arrange
            var request = new UpdateLitigationRequest
            {
                MSISDN = "612345900"
            };

            var underLitigationStatus = new AccountStatus { Id = 99, Tag = "UNDER_LITIGATION" };
            var client = new Client
            {
                Id = 1,
                Contact = new List<Contact> { new Contact { MobileNumber = request.MSISDN } }
            };
            var activeAccounts = new List<ClientAccount>
    {
        new ClientAccount { ClientId = client.Id, AccountStatus = new AccountStatus { Tag = "ACTIVE" }, AccountStatusId = 1 }
    };
            var transactionHeader = new TransactionHeader
            {
                ClientId = client.Id,
                Status = new Criteria { Tag = TransactionHeaderStatusEnum.Inprogress.GetTag() }
            };
            var litigatedCriteria = new Criteria { Id = 777 };

            _accountStatusRepositoryMock
                .Setup(r => r.GetAsync(It.IsAny<Expression<Func<AccountStatus, bool>>>(), null, "", 0, 0, true, false, false, true, false))
                .ReturnsAsync(new List<AccountStatus> { underLitigationStatus });

            _unitOfWorkMock
                .Setup(u => u.ClientRepository.GetAsync(It.IsAny<Expression<Func<Client, bool>>>(), null, "Contact", 0, 0, true, false, false, true, false))
                .ReturnsAsync(new List<Client> { client });

            _clientAccountRepositoryMock
                .Setup(r => r.GetAsync(It.IsAny<Expression<Func<ClientAccount, bool>>>(), null, "AccountType", 0, 0, true, false, false, true, false))
                .ReturnsAsync(activeAccounts);

            _transactionHeaderRepositoryMock
                .Setup(r => r.GetAsync(It.IsAny<Expression<Func<TransactionHeader, bool>>>(), null, "Status", 0, 0, true, false, false, true, false))
                .ReturnsAsync(new List<TransactionHeader> { transactionHeader });

            _unitOfWorkMock
                .Setup(u => u.CriteriaRepository.GetCriteriaByTag(TransactionHeaderStatusEnum.Litigated.GetTag(), CriteriaCategoryEnum.TransactionStatus))
                .ReturnsAsync(litigatedCriteria);


            _unitOfWorkMock
                .Setup(u => u.GetRepository<TransactionHeader>().UpdateAsync(It.IsAny<TransactionHeader>()))
                .ReturnsAsync(new TransactionHeader());

            _unitOfWorkMock
                .Setup(u => u.GetRepository<ClientAccount>().UpdateBulkAsync(It.IsAny<IEnumerable<ClientAccount>>()))
                .Returns(Task.CompletedTask);
            
            _unitOfWorkMock
                .Setup(u => u.GetRepository<LoanDailySummary>().GetAsync(It.IsAny<Expression<Func<LoanDailySummary, bool>>>(), null, "", 0, 0, true, false, false, true, false))
                .ReturnsAsync(new List<LoanDailySummary> {  });
            
            var lastDailySummary = new LoanDailySummary { Id = 102, Date = DateTime.UtcNow.AddDays(-1) };

            _unitOfWorkMock
                .Setup(u => u.GetRepository<LoanDailySummary>().GetAsync(It.IsAny<Expression<Func<LoanDailySummary, bool>>>(), null, "", 0, 0, true, false, false, true, false))
                .ReturnsAsync(new List<LoanDailySummary> { lastDailySummary });
            
            _unitOfWorkMock
                .Setup(u => u.GetRepository<LoanDailySummary>().AddAsync(It.IsAny<LoanDailySummary>()))
                .ReturnsAsync((LoanDailySummary tl) => tl);

            _unitOfWorkMock
                .Setup(u => u.GetRepository<LoanDailySummary>().UpdateBulkAsync(It.IsAny<IEnumerable<LoanDailySummary>>()))
                .Returns(Task.CompletedTask);

            _unitOfWorkMock
        .Setup(u => u.SaveAsync())
        .ReturnsAsync(1);

            // Act
            var result = await _loanService.InitiateLitigation(request);

            // Assert
            Assert.True(result.Success);
            //_unitOfWorkMock.Verify(u => u.SaveAsync(), Times.Once);
        }
        [Fact]
        public async Task InitiateLitigation_WhenClientNotFound_ShouldReturnFailure()
        {
            // Arrange
            var request = new UpdateLitigationRequest
            {
                MSISDN = "96170000000"
            };

            _accountStatusRepositoryMock
                .Setup(r => r.GetAsync(It.IsAny<Expression<Func<AccountStatus, bool>>>(), null, "", 0, 0, true, false, false, true, false))
                .ReturnsAsync(new List<AccountStatus> { new AccountStatus { Id = 99, Tag = "UNDER_LITIGATION" } });

            _unitOfWorkMock
                .Setup(u => u.ClientRepository.GetAsync(It.IsAny<Expression<Func<Client, bool>>>(), null, "Contact", 0, 0, true, false, false, true, false))
                .ReturnsAsync(new List<Client>()); // No client found

            // Act
            var result = await _loanService.InitiateLitigation(request);

            // Assert
            Assert.False(result.Success);
        }
        [Fact]
        public async Task GetLoanRequests_ShouldReturnSuccessResponse()
        {
            // Arrange
            var loanTag = "LOAN_TAG";
            var request = new GetLoanRequestsRequest
            {
                requestId = "REQ123",
                MSISDN = "96170000000",
                dateFrom = null,
                dateTo = null
            };

            var mockReport = new List<RequestsReport>
    {
        new RequestsReport
        {
            TransactionHeaderId = 1,
            RequestId = "REQ123",
            MSISDN = "96170000000",
            CreatedDate = DateTime.UtcNow,
            LoanAmount = 5000,
            Interest = 250,
            InterestRate = 5,
            LoanStatus = "APPROVED",
            TotalCount = 2
        },
        new RequestsReport
        {
            TransactionHeaderId = 2,
            RequestId = "REQ124",
            MSISDN = "96170000001",
            CreatedDate = DateTime.UtcNow,
            LoanAmount = 3000,
            Interest = 180,
            InterestRate = 6,
            LoanStatus = "PENDING",
            TotalCount = 2
        }
    };

            _loanRepositoryMock
                .Setup(r => r.GetRequestsReport(
                    loanTag,
                    request.GetPageIndex(),
                    request.GetPageSize(),
                    request.requestId,
                    request.MSISDN,
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>()))
                .ReturnsAsync(mockReport);

            // Act
            var result = await _loanService.GetLoanRequests(loanTag, request);

            // Assert
            Assert.True(result.Success);
            Assert.NotNull(result.Data);
            Assert.Equal(2, result.Data.requestReport.Count);
            Assert.Equal(2, result.Data.TotalRows);
            Assert.Equal(request.GetPageIndex(), result.Data.PageIndex);
            Assert.Equal("REQ123", result.Data.requestReport[0].RequestId);
            Assert.Equal("96170000000", result.Data.requestReport[0].MSISDN);
            Assert.Equal("APPROVED", result.Data.requestReport[0].LoanStatus);
        }
        [Fact]
        public async Task GetLoanRequests_WhenExceptionThrown_ShouldReturnBadRequest()
        {
            // Arrange
            var loanTag = "LOAN_TAG";
            var request = new GetLoanRequestsRequest
            {
                requestId = "REQ123",
                MSISDN = "96170000000",
                dateFrom = null,
                dateTo = null
            };

            _loanRepositoryMock
                .Setup(r => r.GetRequestsReport(
                    loanTag,
                    request.GetPageIndex(),
                    request.GetPageSize(),
                    request.requestId,
                    request.MSISDN,
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>()))
                .ThrowsAsync(new Exception("Request fetch failed"));

            // Act
            var result = await _loanService.GetLoanRequests(loanTag, request);

            // Assert
            Assert.False(result.Success);
            Assert.Contains("Request fetch failed", result.Message);
            _loggerMock.Verify(l => l.Error(It.IsAny<Exception>()), Times.Once);
        }
        [Fact]
        public async Task GetLoanRequestsCountByStatus_ShouldReturnSuccessResponse()
        {
            // Arrange
            var loanTag = "JVQRTS234";
            var request = new GetLoanRequestsCountByStatusRequest
            {
                dateFrom = null,
                dateTo = null,
                statusTags = "INPROGRESS"
            };

            _loanRepositoryMock
                .Setup(r => r.GetLoanRequestsCountByStatus(loanTag, It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), request.statusTags))
                .ReturnsAsync(3);

            // Act
            var result = await _loanService.GetLoanRequestsCountByStatus(loanTag, request);

            // Assert
            Assert.True(result.Success);
            Assert.Equal(3, result.Data.Count);
        }
        [Fact]
        public async Task GetTenantMonitoringByAccountType_ShouldReturnSuccessResponse()
        {
            // Arrange
            var loanTag = "TAG123";
            var request = new GetTenantMonitoringByAccountTypeRequest
            {
                dateFrom = null,
                dateTo = null,
                accountTypeTag = "PRINCIPAL"
            };

            var mockLedgerMonitoringList = new List<LedgerMonitoring>  {
                                                new LedgerMonitoring
                                                {
                                                    Debit = 500,
                                                    Credit = "0",
                                                    CreatedDate = DateTime.UtcNow,
                                                    Description = "Principal payment",
                                                    JVID = "JV001"
                                                },
                                                new LedgerMonitoring
                                                {
                                                    Debit = 0,
                                                    Credit = "200",
                                                    CreatedDate = DateTime.UtcNow,
                                                    Description = "Fee applied",
                                                    JVID = "JV002"
                                                } };
            _loanRepositoryMock
                  .Setup(r => r.GetTenantMonitoringByAccountType(
                      loanTag,
                      It.IsAny<DateTime?>(),
                      It.IsAny<DateTime?>(),
                      request.accountTypeTag
                  ))
                  .ReturnsAsync(mockLedgerMonitoringList);

            // Act
            var result = await _loanService.GetTenantMonitoringByAccountType(loanTag, request);

            // Assert
            Assert.True(result.Success);
            Assert.NotNull(result.Data);
            Assert.Equal(2, result.Data.LedgerMonitoring.Count);
            Assert.Equal("Principal payment", result.Data.LedgerMonitoring[0].Description);
            Assert.Equal("JV001", result.Data.LedgerMonitoring[0].JVID);
            Assert.Equal(500, result.Data.LedgerMonitoring[0].Debit);

        }
        [Fact]
        public async Task GetLedgerAccountBalanceByTags_ShouldReturnSuccessResponse()
        {
            // Arrange
            var loanTag = "LOAN123";
            var request = new GetLedgerAccountBalanceByTagsRequest
            {
                dateFrom = null,
                dateTo = null,
                accountTypeTags = "PRINCIPAL,FEES"
            };

            decimal expectedBalance = 1500.75M;

            _loanRepositoryMock
                .Setup(r => r.GetLedgerAccountBalanceByTags(
                    loanTag,
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>(),
                    request.accountTypeTags
                ))
                .ReturnsAsync(expectedBalance);

            // Act
            var result = await _loanService.GetLedgerAccountBalanceByTags(loanTag, request);

            // Assert
            Assert.True(result.Success);
            Assert.NotNull(result.Data);
            Assert.Equal(expectedBalance, result.Data.LedgerAccountBalance);
        }
        [Fact]
        public async Task GetLedgerTenantAccountsReceivables_ShouldReturnSuccessResponse()
        {
            // Arrange
            var loanTag = "LOAN123";
            var request = new GetLedgerTenantAccountsReceivablesRequest
            {
                dateFrom = null,
                dateTo = null
            };

            decimal expectedBalance = 2750.40M;

            _loanRepositoryMock
                .Setup(r => r.GetLedgerAccountBalanceByTags(
                    loanTag,
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>(),
                    "LOAN_RECEIVABLE,FEE_RECEIVABLE,INTEREST_RECEIVABLE,PENALTY_RECEIVABLE"
                ))
                .ReturnsAsync(expectedBalance);

            // Act
            var result = await _loanService.GetLedgerTenantAccountsReceivables(loanTag, request);

            // Assert
            Assert.True(result.Success);
            Assert.NotNull(result.Data);
            Assert.Equal(expectedBalance, result.Data.LedgerAccountBalance);
        }
        [Fact]
        public async Task GetLedgerTenantAccountsReceivables_WhenExceptionThrown_ShouldReturnBadRequest()
        {
            // Arrange
            var loanTag = "LOAN123";
            var request = new GetLedgerTenantAccountsReceivablesRequest
            {
                dateFrom = null,
                dateTo = null
            };

            _loanRepositoryMock
                .Setup(r => r.GetLedgerAccountBalanceByTags(
                    loanTag,
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>(),
                    "LOAN_RECEIVABLE,FEE_RECEIVABLE,INTEREST_RECEIVABLE,PENALTY_RECEIVABLE"
                ))
                .ThrowsAsync(new Exception("Simulated failure"));

            // Act
            var result = await _loanService.GetLedgerTenantAccountsReceivables(loanTag, request);

            // Assert
            Assert.False(result.Success);
            Assert.Contains("Simulated failure", result.Message);

            // Optional: verify logger was called
            _loggerMock.Verify(l => l.Error(It.IsAny<Exception>()), Times.Once);
        }
        [Fact]
        public async Task GetLedgerTenantAccountsProfitCollected_ShouldReturnSuccessResponse()
        {
            // Arrange
            var loanTag = "LOAN456";
            var request = new GetLedgerTenantAccountsProfitCollectedRequest
            {
                dateFrom = null,
                dateTo = null
            };

            decimal expectedBalance = 1234.56M;

            _loanRepositoryMock
                .Setup(r => r.GetLedgerAccountBalanceByTags(
                    loanTag,
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>(),
                    "FEE_COLLECTED,INTEREST_COLLECTED,PENALTY_COLLECTED"
                ))
                .ReturnsAsync(expectedBalance);

            // Act
            var result = await _loanService.GetLedgerTenantAccountsProfitCollected(loanTag, request);

            // Assert
            Assert.True(result.Success);
            Assert.NotNull(result.Data);
            Assert.Equal(expectedBalance, result.Data.LedgerAccountBalance);
        }
        [Fact]
        public async Task GetLedgerTenantAccountsProfitCollected_WhenExceptionThrown_ShouldReturnBadRequest()
        {
            // Arrange
            var loanTag = "LOAN456";
            var request = new GetLedgerTenantAccountsProfitCollectedRequest
            {
                dateFrom = null,
                dateTo = null
            };

            _loanRepositoryMock
                .Setup(r => r.GetLedgerAccountBalanceByTags(
                    loanTag,
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>(),
                    "FEE_COLLECTED,INTEREST_COLLECTED,PENALTY_COLLECTED"
                ))
                .ThrowsAsync(new Exception("Profit calculation error"));

            // Act
            var result = await _loanService.GetLedgerTenantAccountsProfitCollected(loanTag, request);

            // Assert
            Assert.False(result.Success);
            Assert.Contains("Profit calculation error", result.Message);

            _loggerMock.Verify(l => l.Error(It.IsAny<Exception>()), Times.Once);
        }
        [Fact]
        public async Task GetLedgerLoanAmountCollected_ShouldReturnSuccessResponse()
        {
            // Arrange
            var loanTag = "LOAN789";
            var request = new GetLedgerLoanAmountCollectedRequest
            {
                dateFrom = null,
                dateTo = null
            };

            decimal expectedLoanAmount = 9876.54M;

            _loanRepositoryMock
                .Setup(r => r.GetLedgerLoanAmountCollected(
                    loanTag,
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>()
                ))
                .ReturnsAsync(expectedLoanAmount);

            // Act
            var result = await _loanService.GetLedgerLoanAmountCollected(loanTag, request);

            // Assert
            Assert.True(result.Success);
            Assert.NotNull(result.Data);
            Assert.Equal(expectedLoanAmount, result.Data.LedgerLoanAmount);
        }
        [Fact]
        public async Task GetLedgerLoanAmountCollected_WhenExceptionThrown_ShouldReturnBadRequest()
        {
            // Arrange
            var loanTag = "LOAN789";
            var request = new GetLedgerLoanAmountCollectedRequest
            {
                dateFrom = null,
                dateTo = null
            };

            _loanRepositoryMock
                .Setup(r => r.GetLedgerLoanAmountCollected(
                    loanTag,
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>()
                ))
                .ThrowsAsync(new Exception("Collection service error"));

            // Act
            var result = await _loanService.GetLedgerLoanAmountCollected(loanTag, request);

            // Assert
            Assert.False(result.Success);
            Assert.Contains("Collection service error", result.Message);

            _loggerMock.Verify(l => l.Error(It.IsAny<Exception>()), Times.Once);
        }
        [Fact]
        public async Task GetLoansTotalAmountPerClass_ShouldReturnSuccessResponse()
        {
            // Arrange
            var loanTag = "LOAN2025";
            var request = new GetLoansTotalAmountPerClassRequest
            {
                DateFrom = null,
                DateTo = null,
                ClassId = 123
            };

            var mockData = new List<LoansTotalAmountPerClass>
    {
        new LoansTotalAmountPerClass
        {
            ClassId = 123,
            ClassName = "Class A",
            TotalAmount = 10000m
        },
        new LoansTotalAmountPerClass
        {
            ClassId = 124,
            ClassName = "Class B",
            TotalAmount = 8000m
        }
    };

            _loanRepositoryMock
                .Setup(r => r.GetLoansTotalAmountPerClass(
                    loanTag,
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>(),
                    request.ClassId
                ))
                .ReturnsAsync(mockData);

            // Act
            var result = await _loanService.GetLoansTotalAmountPerClass(loanTag, request);

            // Assert
            Assert.True(result.Success);
            Assert.NotNull(result.Data);
            Assert.Equal(2, result.Data.LoansTotalAmountPerClass.Count);
            Assert.Equal(123, result.Data.LoansTotalAmountPerClass[0].ClassId);
            Assert.Equal("Class A", result.Data.LoansTotalAmountPerClass[0].ClassName);
            Assert.Equal(10000m, result.Data.LoansTotalAmountPerClass[0].TotalAmount);
        }
        [Fact]
        public async Task GetLoansTotalAmountPerClass_WhenExceptionThrown_ShouldReturnBadRequest()
        {
            // Arrange
            var loanTag = "LOAN2025";
            var request = new GetLoansTotalAmountPerClassRequest
            {
                DateFrom = null,
                DateTo = null,
                ClassId = 123
            };

            _loanRepositoryMock
                .Setup(r => r.GetLoansTotalAmountPerClass(
                    loanTag,
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>(),
                    request.ClassId
                ))
                .ThrowsAsync(new Exception("Query failure"));

            // Act
            var result = await _loanService.GetLoansTotalAmountPerClass(loanTag, request);

            // Assert
            Assert.False(result.Success);
            Assert.Contains("Query failure", result.Message);

            _loggerMock.Verify(l => l.Error(It.IsAny<Exception>()), Times.Once);
        }
        [Fact]
        public async Task GetLoansRecoveryRatePerClass_ShouldReturnSuccessResponse()
        {
            // Arrange
            var loanTag = "LOAN_RECOVERY_01";
            var request = new GetLoansRecoveryRatePerClassRequest
            {
                DateFrom = null,
                DateTo = null,
                ClassId = 101
            };

            var mockRecoveryRates = new List<LoansRecoveryRatePerClass>
    {
        new LoansRecoveryRatePerClass { RecoveryRate = 0.85m },
        new LoansRecoveryRatePerClass { RecoveryRate = 0.75m }
    };

            _loanRepositoryMock
                .Setup(r => r.GetLoansRecoveryRatePerClass(
                    loanTag,
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>(),
                    request.ClassId))
                .ReturnsAsync(mockRecoveryRates);

            // Act
            var result = await _loanService.GetLoansRecoveryRatePerClass(loanTag, request);

            // Assert
            Assert.True(result.Success);
            Assert.NotNull(result.Data);
            Assert.Equal(2, result.Data.LoansTotalAmountPerClass.Count);
            Assert.Equal(0.85m, result.Data.LoansTotalAmountPerClass[0].RecoveryRate);
            Assert.Equal(0.75m, result.Data.LoansTotalAmountPerClass[1].RecoveryRate);
        }
        [Fact]
        public async Task GetLoansRecoveryRatePerClass_WhenExceptionThrown_ShouldReturnBadRequest()
        {
            // Arrange
            var loanTag = "LOAN_RECOVERY_01";
            var request = new GetLoansRecoveryRatePerClassRequest
            {
                DateFrom = null,
                DateTo = null,
                ClassId = 101
            };

            _loanRepositoryMock
                .Setup(r => r.GetLoansRecoveryRatePerClass(
                    loanTag,
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>(),
                    request.ClassId))
                .ThrowsAsync(new Exception("Recovery rate query failed"));

            // Act
            var result = await _loanService.GetLoansRecoveryRatePerClass(loanTag, request);

            // Assert
            Assert.False(result.Success);
            Assert.Contains("Recovery rate query failed", result.Message);

            _loggerMock.Verify(l => l.Error(It.IsAny<Exception>()), Times.Once);
        }
        [Fact]
        public async Task GetBadDebt_ShouldReturnSuccessResponse()
        {
            // Arrange
            var loanTag = "LOAN_BADDEBT_01";
            var request = new GetBadDebtRequest
            {
                DateFrom = null,
                DateTo = null
            };

            decimal expectedBadDebt = 5000.50M;

            _loanRepositoryMock
                .Setup(r => r.GetBadDebt(
                    loanTag,
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>()))
                .ReturnsAsync(expectedBadDebt);

            // Act
            var result = await _loanService.GetBadDebt(loanTag, request);

            // Assert
            Assert.True(result.Success);
            Assert.NotNull(result.Data);
            Assert.Equal(expectedBadDebt, result.Data.UncollectedAmount);
        }
        [Fact]
        public async Task GetBadDebt_WhenExceptionThrown_ShouldReturnBadRequest()
        {
            // Arrange
            var loanTag = "LOAN_BADDEBT_01";
            var request = new GetBadDebtRequest
            {
                DateFrom = null,
                DateTo = null
            };

            _loanRepositoryMock
                .Setup(r => r.GetBadDebt(
                    loanTag,
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>()))
                .ThrowsAsync(new Exception("Bad debt calculation failed"));

            // Act
            var result = await _loanService.GetBadDebt(loanTag, request);

            // Assert
            Assert.False(result.Success);
            Assert.Contains("Bad debt calculation failed", result.Message);

            _loggerMock.Verify(l => l.Error(It.IsAny<Exception>()), Times.Once);
        }
        [Fact]
        public async Task GetLedgerStatusByAccountTypeTag_ShouldReturnSuccess_WhenValidRequest()
        {
            // Arrange
            string loanTag = "LOAN_TAG_1";
            var request = new GetLedgerStatusByAccountTypeTagRequest
            {
                AccountTypeTag = "CASH",
                DateFrom = null,
                DateTo = null
            };

            var expectedLedgerStatus = new LedgerStatusByAccountTypeTag
            {
                CurrentBalance = 1500.75m,
                CreatedDate = DateTime.UtcNow.AddDays(-5),
                TotalDebit = 200.00m,
                TotalCredit = 1700.75m,
                TransactionCount = 4
            };

            _loanRepositoryMock
                .Setup(r => r.GetLedgerStatusByAccountTypeTag(
                    loanTag,
                    request.AccountTypeTag,
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>()
                ))
                .ReturnsAsync(expectedLedgerStatus);

            // Act
            var result = await _loanService.GetLedgerStatusByAccountTypeTag(loanTag, request);

            // Assert
            Assert.True(result.Success);
            Assert.NotNull(result.Data);
            Assert.Equal(expectedLedgerStatus.CurrentBalance, result.Data.LedgerStatus.CurrentBalance);
            Assert.Equal(expectedLedgerStatus.TotalDebit, result.Data.LedgerStatus.TotalDebit);
            Assert.Equal(expectedLedgerStatus.TotalCredit, result.Data.LedgerStatus.TotalCredit);
            Assert.Equal(expectedLedgerStatus.TransactionCount, result.Data.LedgerStatus.TransactionCount);

            _loanRepositoryMock.Verify(r =>
                r.GetLedgerStatusByAccountTypeTag(
                    loanTag,
                    request.AccountTypeTag,
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>()),
                Times.Once);
        }
        [Fact]
        public async Task GetLedgerStatusByAccountTypeTag_ShouldReturnFailure_WhenExceptionOccurs()
        {
            // Arrange
            string loanTag = "LOAN_TAG_1";
            var request = new GetLedgerStatusByAccountTypeTagRequest
            {
                AccountTypeTag = "CASH",
                DateFrom = null,
                DateTo = null
            };

            _loanRepositoryMock
                .Setup(r => r.GetLedgerStatusByAccountTypeTag(
                    loanTag,
                    request.AccountTypeTag,
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>()
                ))
                .ThrowsAsync(new Exception("Database failure"));

            // Act
            var result = await _loanService.GetLedgerStatusByAccountTypeTag(loanTag, request);

            // Assert
            Assert.False(result.Success);

            _loanRepositoryMock.Verify(r =>
                r.GetLedgerStatusByAccountTypeTag(
                    loanTag,
                    request.AccountTypeTag,
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>()),
                Times.Once);
        }

        [Fact]
        public async Task GetDistributedLoanAmount_ShouldReturnData_WhenValidRequest()
        {
            // Arrange
            string loanTag = "LOAN_ABC";
            var request = new GetDistributedLoanAmountRequest
            {
                DateFrom = null,
                DateTo = null
            };

            var expectedData = new List<DistributedLoanAmount>
    {
        new DistributedLoanAmount
        {
            CreatedDate = DateTime.UtcNow.AddDays(-3),
            MSISDN = "96170123456",
            AmountDistributed = "1000",
            Status = "Success",
            TransactionReference = "TRX001"
        }
    };

            int pageIndex = 0;
            int pageSize = 10;

            _loanRepositoryMock
                .Setup(r => r.GetDistributedLoanAmount(
                    loanTag,
                    pageIndex,
                    pageSize,
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>()))
                .ReturnsAsync(expectedData);

            // Act
            var result = await _loanService.GetDistributedLoanAmount(loanTag, request);

            // Assert
            Assert.True(result.Success);
            Assert.NotNull(result.Data);
        }



        [Fact]
        public async Task GetCollectedAmountReport_ShouldReturnSuccessResponse()
        {
            // Arrange
            var loanTag = "LOAN_TAG";
            var request = new GetCollectedAmountReportRequest
            {
                DateFrom = null,
                DateTo = null,
                PageIndex = 1,
                PageSize = 10
            };

            var mockData = new List<CollectedLoanAmount>
        {
            new CollectedLoanAmount { CreatedDate = DateTime.UtcNow, CollectedAmount = 1000, CollectionReason = "Payment", TotalCollectedAmount = 1000 }
        };

            _loanRepositoryMock
                .Setup(r => r.GetCollectedLoanAmount(loanTag, 1, 10, It.IsAny<DateTime?>(), It.IsAny<DateTime?>()))
                .ReturnsAsync(mockData);

            // Act
            var result = await _loanService.GetCollectedAmountReport(loanTag, request);

            // Assert
            Assert.True(result.Success);
            Assert.NotNull(result.Data);
            Assert.Single(result.Data.CollectedLoanAmount);
        }

        [Fact]
        public async Task GetCollectedAmountReport_ShouldReturnFailure_OnException()
        {
            // Arrange
            var loanTag = "LOAN_TAG";
            var request = new GetCollectedAmountReportRequest();

            _loanRepositoryMock
                .Setup(r => r.GetCollectedLoanAmount(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<DateTime?>(), It.IsAny<DateTime?>()))
                .ThrowsAsync(new Exception("Database error"));

            // Act
            var result = await _loanService.GetCollectedAmountReport(loanTag, request);

            // Assert
            Assert.False(result.Success);
            Assert.Contains("Database error", result.Message);
        }


        [Fact]
        public async Task GetTenantLentAmount_ShouldReturnSuccess_WhenValidRequest()
        {
            // Arrange
            string loanTag = "LOAN_ABC";
            var request = new GetTenantLentAmountRequest
            {
                dateFrom = null,
                dateTo = null
            };

            decimal expectedAmount = 2500.75m;

            _loanRepositoryMock
                .Setup(r => r.GetTenantLentAmount(
                    loanTag,
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>()))
                .ReturnsAsync(expectedAmount);

            // Act
            var result = await _loanService.GetTenantLentAmount(loanTag, request);

            // Assert
            Assert.True(result.Success);
            Assert.NotNull(result.Data);
            Assert.Equal(expectedAmount, result.Data.TenantLentAmount);
        }

        [Fact]
        public async Task GetTenantLentAmount_ShouldReturnFailure_WhenExceptionThrown()
        {
            // Arrange
            string loanTag = "LOAN_ABC";
            var request = new GetTenantLentAmountRequest
            {
                dateFrom = null,
                dateTo = null
            };

            _loanRepositoryMock
                .Setup(r => r.GetTenantLentAmount(
                    loanTag,
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>()))
                .ThrowsAsync(new Exception("Something went wrong"));

            // Act
            var result = await _loanService.GetTenantLentAmount(loanTag, request);

            // Assert
            Assert.False(result.Success);
            Assert.Null(result.Data);
            Assert.Contains("Something went wrong", result.Message);
        }

        [Fact]
        public async Task GetProfitReport_ShouldReturnSuccess_WhenValidRequest()
        {
            // Arrange
            string loanTag = "LOAN_ABC";
            var request = new GetProfitReportRequest
            {
                dateFrom = null,
                dateTo = null
            };

            var expectedReport = new ProfitReport
            {
                TotalRevenue = 10000m,
                TotalCost = 7000m,
                NetProfit = 3000m,
                ProfitMargin = 30m
            };

            _loanRepositoryMock
                .Setup(r => r.GetProfitReport(
                    loanTag,
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>()))
                .ReturnsAsync(expectedReport);

            // Act
            var result = await _loanService.GetProfitReport(loanTag, request);

            // Assert
            Assert.True(result.Success);
            Assert.NotNull(result.Data);
            Assert.Equal(expectedReport.TotalRevenue, result.Data.ProfitReport.TotalRevenue);
            Assert.Equal(expectedReport.TotalCost, result.Data.ProfitReport.TotalCost);
            Assert.Equal(expectedReport.NetProfit, result.Data.ProfitReport.NetProfit);
            Assert.Equal(expectedReport.ProfitMargin, result.Data.ProfitReport.ProfitMargin);
        }

        [Fact]
        public async Task GetProfitReport_ShouldReturnFailure_WhenExceptionThrown()
        {
            // Arrange
            string loanTag = "LOAN_ABC";
            var request = new GetProfitReportRequest
            {
                dateFrom = null,
                dateTo = null
            };

            _loanRepositoryMock
                .Setup(r => r.GetProfitReport(
                    loanTag,
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>()))
                .ThrowsAsync(new Exception("Unexpected error"));

            // Act
            var result = await _loanService.GetProfitReport(loanTag, request);

            // Assert
            Assert.False(result.Success);
            Assert.Null(result.Data);
            Assert.Contains("Unexpected error", result.Message);
        }


    }
}
