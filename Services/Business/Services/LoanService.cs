using Billing.Core.IRepository;
using Billing.Core.Persistence.Helpers;
using Billing.Core.Persistence.IRepository;
using Lending.Core.Business.Helpers;
using Lending.Core.Business.IServices;
using Lending.Core.Domain.Entities;
using Lending.Core.Domain.Enums;
using Lending.Core.Domain.Models.Dtos;
using Lending.Core.Domain.Models.Dtos.FN_SP;
using Lending.Core.Domain.Models.Dtos.Jobs;
using Lending.Core.Domain.Models.Dtos.Loan;
using Lending.Core.Domain.Models.Implementation;
using Lending.Core.Domain.Models.Request.Loan;
using Lending.Core.Domain.Models.Request.Loan.LoanSummary;
using Lending.Core.Domain.Models.Response.Loan;
using Lending.Core.Domain.Models.Response.Loan.LoanSummary;
using Lending.Core.Domain.Models.Response.Scoring;
using Lending.Core.Persistence.Context;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using MontyMobile.Extensions.Data;
using MontyMobile.Extensions.Extras;
using MontyMobile.Extensions.Helpers;
using MontyMobile.SI.Base.Model;
using MontyMobile.SI.Data.Entities.Billing;
using MontyMobile.SI.Data.Entities.Billing.Fees;
using MontyMobile.SI.Data.Entities.Catalog;
using MontyMobile.SI.Data.Entities.Member;
using MontyMobile.SI.Data.Entities.Transaction;
using MontyMobile.SI.Data.Helper;
using MontyMobile.SI.Data.IRepository;
using MontyMobile.SI.Data.IService;
using MontyMobile.SI.Data.Models.Dtos;
using MontyMobile.SI.Enums;
using Newtonsoft.Json;
using System.Linq.Expressions;
using System.Security.Cryptography;
using System.Text;
using Lending.Core.Domain.Models.Dtos.Dashboard;
using Transaction.Core.Business.IServices;
using Transaction.Core.Domain.Enums;
using Transaction.Core.Domain.Models.Request.Transaction;
using Transaction.Core.Persistence.IRepository;
using Lending.Core.Business.JournalChannel;
using MontyMobile.SI.Data.Models.Response.Currency;

namespace Lending.Core.Business.Services
{
    public class LoanService : MainService, ILoanService
    {
        private readonly ScopeDataCarrier _scopeDataCarrier;
        private readonly IClientAccountRepository _clientAccountRepository;
        private readonly ITenantAccountRepository _tenantAccountRepository;
        private readonly IAccountTypeRepository _accountTypeRepository;
        private readonly IAccountStatusRepository _accountStatusRepository;
        private readonly IFeeTypeRepository _feeTypeRepository;
        private readonly IFeeRepository _feeRepository;
        private readonly IGlobalConfigurationRepository _globalConfigurationRepository;
        private readonly ICurrencyService _currencyService;
        private readonly ITransactionService _transactionService;
        private readonly ITransactionHeaderRepository _transactionHeaderRepository;
        private readonly ITransactionLineRepository _transactionLineRepository;
        private readonly IJournalQueue<LoanSummaryCalculationDto, LoanDailySummaryOperation> _journalQueue;

        private readonly string _transactionHeaderNotFoundMessage = "Could not find the transaction header.";
        private readonly string _MSISDNInvalidMessage = "Please make sure to enter a valid MSISDN.";
        private readonly string _debitTransactionType = "debit";
        private readonly string _creditTransactionType = "credit";
        private readonly string _detailsError = " Details: ";

        private readonly IWebHostEnvironment _env;
        private readonly CoreDbContext _dbContext;

        private readonly bool _enableHashing = false;

        public LoanService(
            IServiceProvider serviceProvider,
            IClientAccountRepository clientAccountRepository,
            IFeeTypeRepository feeTypeRepository,
            IFeeRepository feeRepository,
            IAccountTypeRepository accountTypeRepository,
            IAccountStatusRepository accountStatusRepository,
            ITenantAccountRepository tenantAccountRepository,
            IWebHostEnvironment env,
            ITransactionHeaderRepository transactionHeaderRepository,
            ITransactionLineRepository transactionLineRepository,
            CoreDbContext dbContext,
            IConfiguration configuration) : base(serviceProvider)
        {
            _scopeDataCarrier = serviceProvider.GetRequiredService<ScopeDataCarrier>();
            _clientAccountRepository = clientAccountRepository;
            _accountTypeRepository = accountTypeRepository;
            _accountStatusRepository = accountStatusRepository;
            _feeTypeRepository = feeTypeRepository;
            _feeRepository = feeRepository;
            _globalConfigurationRepository = serviceProvider.GetRequiredService<IGlobalConfigurationRepository>();
            _currencyService = serviceProvider.GetRequiredService<ICurrencyService>();
            _tenantAccountRepository = tenantAccountRepository;
            _transactionService = serviceProvider.GetRequiredService<ITransactionService>();
            _transactionHeaderRepository = transactionHeaderRepository;
            _transactionLineRepository = transactionLineRepository;
            _journalQueue = serviceProvider.GetRequiredService<IJournalQueue<LoanSummaryCalculationDto, LoanDailySummaryOperation>>();

            _env = env;
            _dbContext = dbContext;

            _enableHashing = configuration.GetValue("EnableHashing", false);
        }
        public async Task<ApiResponse<CheckEligibilityResponse>> CheckEligibility(CheckEligibilityRequest request, string loanTag, bool isAdmin)
        {
            try
            {
                if (string.IsNullOrEmpty(request.RequestId))
                {
                    return Failure<CheckEligibilityResponse>(message: "Please make sure to enter a valid request Id.");
                }

                long? tenantId = _scopeDataCarrier.TenantId;
                var currency = await _currencyService.GetDefaultCurrency();
                if (currency == null)
                {
                    return Failure<CheckEligibilityResponse>(message: "Could not find the default currency.");
                }
                var msisdnValidationResult = ValidateMSISDN<CheckEligibilityResponse>(request.MSISDN!);
                if (msisdnValidationResult != null)
                {
                    return msisdnValidationResult;
                }
                long clientId = await GetOrCreateClient(request.MSISDN!);
                if (clientId == 0)
                {
                    return Failure<CheckEligibilityResponse>(message: "Unable to proceed with the checking eligibility. Could not find the client.");
                }

                var loan = (await _unitOfWork.ItemRepository.GetAsync(i => i.Tag == loanTag, null, "ItemInfo")).FirstOrDefault();
                if (loan == null)
                {
                    return Failure<CheckEligibilityResponse>(message: "Unable to proceed with the checking eligibility. Could not find the main loan.");
                }

                var loanLimit = await checkLoanLimits(loan, 0);
                if (!loanLimit.IsValid)
                {
                    return Failure<CheckEligibilityResponse>(message: loanLimit.ErrorMessage);
                }

                var hasInternalActiveOrLitigatedLoans = await GetMSISDNInternalActiveOrLitigatedLoan(clientId);
                if (hasInternalActiveOrLitigatedLoans.notEligible)
                {
                    return Failure<CheckEligibilityResponse>(message: $"{hasInternalActiveOrLitigatedLoans.message}");
                }

                var hasLitigatedLoans = await GetMSISDNLitigatedLoan(request.MSISDN!);
                if (hasLitigatedLoans)
                {
                    return Failure<CheckEligibilityResponse>(message: $"Unable to proceed with the loan application. Client has litigated loans.");
                }

                var hasPendingLoans = await GetMSISDNPendingLoan(request.MSISDN!);
                if (hasPendingLoans)
                {
                    return Failure<CheckEligibilityResponse>(message: $"Unable to proceed with the loan application. Client has pending loans.");
                }

                var transactionHeader = (await _transactionHeaderRepository.GetAsync(th => th.ExternalId == request.RequestId)).FirstOrDefault();
                if (transactionHeader != null)
                {
                    return Failure<CheckEligibilityResponse>(message: $"Unable to proceed with the loan application. Request Id already used.");
                }

                var transactionHeaderRequest = new CreateTransactionHeaderRequest()
                {
                    StatusEnum = TransactionHeaderStatusEnum.Pending,
                    TypeEnum = TransactionHeaderTypeEnum.Loan,
                    CategoryTag = Domain.Enums.TransactionHeaderCategoryEnum.LOANDISBURSED.GetTag(),
                    ClientId = clientId,
                    Note1 = "Client is checking their eligibility for taking a loan. Client ID: " + clientId + ", Tenant ID: " + tenantId + ".",
                    TotalAmount = 0,
                    ExternalId = request.RequestId,
                    CurrencyId = currency.Id,
                    DefaultCurrencyId = currency.Id
                };

                var clientPaidTransactions = await _transactionHeaderRepository.GetAsync(th => th.ClientId == clientId && th.Status!.Tag == TransactionHeaderStatusEnum.Paid.GetTag(), null, "Status");
                var averageDays = clientPaidTransactions.Where(th => th.TransactionDate != null).Select(th => (th.TransactionDate - th.CreatedDate)?.TotalDays ?? 0).DefaultIfEmpty(0).Average();
                var totalAmount = clientPaidTransactions.Sum(th => th.TotalAmount);

                var classes = await _unitOfWork.GetRepository<Class>().GetAsync(c => c.IsActive == true);

                var finalScore = await GetMSISDNFinalScore(request.MSISDN!, (float)averageDays, totalAmount, clientPaidTransactions.Count());

                var matchingClass = classes.FirstOrDefault(c => c.Tag == finalScore.Score.ToString());
                if (matchingClass == null)
                {
                    return Failure<CheckEligibilityResponse>(message: "No matching classification was found for your current client score.");
                }

                transactionHeaderRequest.Info = new TransactionHeaderInfoRequest();
                transactionHeaderRequest.Info.EligibleAmount = matchingClass.MaxRange;
                var headerGuid = await _transactionService.CreateTransactionHeader(transactionHeaderRequest);

                var response = new CheckEligibilityResponse
                {
                    EligibleAmount = matchingClass.MaxRange,
                    TransactionHeaderGuid = headerGuid.Data
                };

                return Success(response, message: $"Based on your score, you are eligible to take a loan of up to {matchingClass.MaxRange}.");
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<CheckEligibilityResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<ApplyForLoanResponse>> ApplyForLoan(ApplyForLoanRequest request, string loanTag, bool isAdmin)
        {
            try
            {
                string DisbursementClientJVID = await GenerateJvId(0);
                string RevenueClientJVID = await GenerateJvId(1);
                string DisbursementTenantJVID = await GenerateJvId(2);
                string RevenueTenantJVID = await GenerateJvId(3);

                if (request.LoanAmount <= 0)
                {
                    return Failure<ApplyForLoanResponse>(message: "Please enter a valid loan amount.");
                }

                var transactionHeader = (await _transactionHeaderRepository.GetAsync(
                    th => th.RecordGuid == request.TransactionHeaderGuid && th.Status!.Tag == TransactionHeaderStatusEnum.Pending.GetTag(), null, "Status,Info")).FirstOrDefault();
                if (transactionHeader == null)
                {
                    return Failure<ApplyForLoanResponse>(message: $"Unable to proceed with the loan application. Could not find the transaction header.");
                }

                var hasNewerTransaction = (await _transactionHeaderRepository.GetAsync(th => th.CreatedDate > transactionHeader.CreatedDate && th.ClientId == transactionHeader.ClientId)).FirstOrDefault();
                if (hasNewerTransaction != null)
                {
                    return Failure<ApplyForLoanResponse>(message: "Unable to proceed with the loan application. This transaction has expired.");
                }

                long? clientId = transactionHeader.ClientId;
                if (clientId == null)
                {
                    return Failure<ApplyForLoanResponse>(message: "Unable to proceed with the loan application. Could not find the client.");
                }

                // Validate that the client ID from the transaction header corresponds to the MSISDN provided in the request 
                var client = (await _unitOfWork.ClientRepository.GetAsync(c => c.Contact != null && c.Contact.Count > 0 && c.Contact.First().MobileNumber == request.MSISDN && c.Id == clientId, null, "Contact")).FirstOrDefault();
                if (client == null)
                {
                    return Failure<ApplyForLoanResponse>(message: "No client found matching the provided MSISDN and transaction header.");
                }

                var loan = (await _unitOfWork.ItemRepository.GetAsync(i => i.Tag == loanTag, null, "ItemInfo")).FirstOrDefault();
                if (loan == null)
                {
                    return Failure<ApplyForLoanResponse>(message: "Unable to proceed with the loan application. Could not find the loan.");
                }


                if (loan.Price == null || loan.Price == 0)
                {
                    return Failure<ApplyForLoanResponse>(message: "Please make sure the loan has a valid price before applying it to a client.");
                }

                if (request.LoanAmount > loan.Price)
                {
                    return Failure<ApplyForLoanResponse>(message: "The requested loan amount exceeds the actual price of the loaned item. Please request an amount equal to or less than the item’s price.");
                }

                var loanLimit = await checkLoanLimits(loan, request.LoanAmount);
                if (!loanLimit.IsValid)
                {
                    return Failure<ApplyForLoanResponse>(message: loanLimit.ErrorMessage);
                }

                long? tenantId = _scopeDataCarrier.TenantId;

                var tenantAccounts = (await _unitOfWork.GetRepository<TenantAccount>().GetAsync(ta => ta.TenantId == tenantId && ta.AccountStatus!.Tag == "ACTIVE", null, "AccountStatus,AccountType")).ToList();
                if (tenantAccounts == null || tenantAccounts.Count == 0)
                {
                    return Failure<ApplyForLoanResponse>(message: $"Unable to proceed with the loan application. Could not find the tenant accounts.");
                }

                var tenantCachAccount = tenantAccounts.FirstOrDefault(ta => ta.AccountType!.Tag == "CASH");
                var tenantLoanReceivableAccount = tenantAccounts.FirstOrDefault(ta => ta.AccountType!.Tag == "LOAN_RECEIVABLE");
                var tenantFeeReceivableAccount = tenantAccounts.FirstOrDefault(ta => ta.AccountType!.Tag == "FEE_RECEIVABLE");
                var tenantInterestReceivableAccount = tenantAccounts.FirstOrDefault(ta => ta.AccountType!.Tag == "INTEREST_RECEIVABLE");
                var tenantInterestIncomeAccount = tenantAccounts.FirstOrDefault(ta => ta.AccountType!.Tag == "INTEREST_INCOME");
                var tenantFeeIncomeAccount = tenantAccounts.FirstOrDefault(ta => ta.AccountType!.Tag == "FEE_INCOME");


                if (tenantCachAccount == null || tenantLoanReceivableAccount == null || tenantFeeReceivableAccount == null || tenantInterestReceivableAccount == null
                    || tenantInterestIncomeAccount == null || tenantFeeIncomeAccount == null)
                {
                    return Failure<ApplyForLoanResponse>(message: $"Unable to proceed with the loan application. Could not find the tenant accounts.");
                }

                if (tenantCachAccount.CurrentBalance - request.LoanAmount < 0)
                {
                    return Failure<ApplyForLoanResponse>(message: "Unable to proceed with the loan application due to insufficient funds in the tenant account.");
                }

                var clientPaidTransactions = await _transactionHeaderRepository.GetAsync(th => th.ClientId == clientId && th.Status!.Tag == "PAID", null, "Status");
                var averageDays = clientPaidTransactions.Where(th => th.TransactionDate != null).Select(th => (th.TransactionDate - th.CreatedDate)?.TotalDays ?? 0).DefaultIfEmpty(0).Average();
                var totalAmount = clientPaidTransactions.Sum(th => th.TotalAmount);

                var classes = await _unitOfWork.GetRepository<Class>().GetAsync();

                var finalScore = await GetMSISDNFinalScore(request.MSISDN, (float)averageDays, totalAmount, clientPaidTransactions.Count());

                var matchingClass = classes.FirstOrDefault(c => c.Tag == finalScore.Score.ToString());
                if (matchingClass == null)
                {
                    return Failure<ApplyForLoanResponse>(message: "Unable to proceed with the loan application. No matching classification was found for your current client score.");
                }

                if (request.LoanAmount > matchingClass.MaxRange)
                {
                    return Failure<ApplyForLoanResponse>(message: $"Your requested loan amount exceeds the maximum allowed for your classification. Please request an amount within your eligible range (up to {matchingClass.MaxRange}).");
                }

                var defautlClientCategory = (await _unitOfWork.ClientCategoryRepository.GetAsync(cc => cc.Tag == "DEFAULT")).FirstOrDefault();
                if (defautlClientCategory == null)
                {
                    return Failure<ApplyForLoanResponse>(message: "Could not find the DEFAULT client ");
                }
                long clientCategoryID = defautlClientCategory.Id;

                List<Fee> fees = (await _feeRepository.GetAsync(f => f.ItemId == loan.Id && f.FeeType!.Tag == "ONE_TIME", null, "FeeType")).ToList();
                decimal totalFeeFlatAmount = fees.Sum(f => f.FlatAmount!.Value);

                double InterestAmount = 0;
                if (loan.InterestPercentage != null)
                {
                    InterestAmount = (double)(request.LoanAmount * ((decimal)loan.InterestPercentage / 100));
                }

                List<ClientAccount> clientAccounts = (await _clientAccountRepository.GetAsync(ca => ca.ClientId == clientId, null, "AccountType,AccountStatus")).ToList();
                List<AccountType> accountTypes = (await _accountTypeRepository.GetAsync()).ToList();
                var activeAccountStatus = (await _accountStatusRepository.GetAsync(s => s.Tag == "ACTIVE")).FirstOrDefault();
                if (activeAccountStatus == null)
                {
                    return Failure<ApplyForLoanResponse>(message: "Unable to proceed with the loan application. Account Type with tag 'ACTIVE' not found.");
                }

                var tags = new[] {
                    "WALLET_CASH","EXTERNAL_SOURCE_PAYMENT", "OVERPAYMENT_SURPLUS", "LOAN_PAYABLE", "INTEREST_PAYABLE", "FEE_PAYABLE", "PENALTY_PAYABLE", "INTEREST_EXPENSE","FEE_EXPENSE", "PENALTY_EXPENSE"
                };

                bool clientHasAnyReceivables = clientAccounts.Any(ca => ca.AccountType != null && tags.Contains(ca.AccountType.Tag) && ca.AccountStatus!.Tag == "ACTIVE");
                bool clientHasAnyUnderLitigationAccounts = clientAccounts.Any(ca => ca.AccountStatus!.Tag == "UNDER_LITIGATION" || ca.AccountStatus!.Tag == "CLOSED_LITIGATION");

                if (clientHasAnyReceivables)
                {
                    return Failure<ApplyForLoanResponse>(message: "Unable to proceed with the loan application. The client currently holds receivable accounts associated with an existing loan.");
                }
                if (clientHasAnyUnderLitigationAccounts)
                {
                    return Failure<ApplyForLoanResponse>(message: "Unable to proceed with the loan application. The client has account(s) currently under litigation.");
                }

                string billingAccountFormat = await _globalConfigurationRepository.GetValueByKeyAsync("Billing_AccountNumber_Format") ?? throw new Exception(message: "Billing_AccountNumber_Format does not exist in the database.");
                AccountNumberFormat accountNumberFormat = JsonConvert.DeserializeObject<AccountNumberFormat>(billingAccountFormat) ?? throw new Exception(message: "Billing_AccountNumber_Format does exist with wrong values in the database.");

                var currency = await _currencyService.GetDefaultCurrency();
                List<TransactionLine> transactionLines = new List<TransactionLine>();
                List<LedgerEntry> allEntries = new List<LedgerEntry>();
                foreach (var tag in tags)
                {
                    LedgerEntry newLedgerEntry = new LedgerEntry();
                    newLedgerEntry.TransactionId = transactionHeader.Id;
                    var accountType = accountTypes.FirstOrDefault(at => at.Tag != null && at.Tag.Equals(tag, StringComparison.OrdinalIgnoreCase));
                    if (accountType != null)
                    {
                        newLedgerEntry.CurrencyId = currency.Id;
                        ClientAccount clientAccount = new ClientAccount
                        {
                            AccountTypeId = accountType.Id,
                            AccountNumber = NumberHelper.GenerateReferenceNumber(accountNumberFormat.Length, accountNumberFormat.Prefix, accountNumberFormat.Suffix, accountNumberFormat.UseNumbersOnly),
                            Description = $"Opening {tag} Account",
                            ClientId = clientId.Value,
                            CurrencyId = currency.Id,
                            BalanceLimit = 0,
                            AccountStatusId = activeAccountStatus!.Id,
                            AccountCategoryId = clientCategoryID
                        };
                        switch (accountType.Tag)
                        {
                            case "LOAN_PAYABLE":
                                clientAccount.CurrentBalance = (double)request.LoanAmount;
                                newLedgerEntry.Credit = (double)request.LoanAmount;
                                newLedgerEntry.Debit = 0;
                                newLedgerEntry.Description = $"LOAN_PAYABLE - LOAN PRINCIPAL DISBURSED WITH AN AMOUNT OF {request.LoanAmount}.";
                                newLedgerEntry.TransactionType = _creditTransactionType;
                                newLedgerEntry.ItemId = loan.Id;
                                newLedgerEntry.JvId = DisbursementClientJVID;
                                transactionLines.Add(new TransactionLine()
                                {
                                    TransactionHeaderId = transactionHeader.Id,
                                    ItemPrice = request.LoanAmount,
                                    ItemQuantity = 1,
                                    ItemTotalPrice = request.LoanAmount,
                                    ItemName = loan.Tag,
                                    ItemSource = "Catalog.Item",
                                    ItemSourceId = loan.Id
                                });
                                break;
                            case "WALLET_CASH":
                                clientAccount.CurrentBalance = (double)request.LoanAmount;
                                newLedgerEntry.Credit = 0;
                                newLedgerEntry.Debit = (double)request.LoanAmount;
                                newLedgerEntry.Description = $"WALLET_CASH - LOAN DISBURSED WITH AN AMOUNT OF {request.LoanAmount}.";
                                newLedgerEntry.TransactionType = _debitTransactionType;
                                newLedgerEntry.ItemId = loan.Id;
                                newLedgerEntry.JvId = DisbursementClientJVID;
                                break;
                            case "EXTERNAL_SOURCE_PAYMENT":
                                clientAccount.CurrentBalance = 0;
                                break;
                            case "FEE_EXPENSE":
                                clientAccount.CurrentBalance = (double)totalFeeFlatAmount;
                                newLedgerEntry.Credit = 0;
                                newLedgerEntry.Debit = (double)totalFeeFlatAmount;
                                newLedgerEntry.Description = $"FEE_EXPENSE - ONE-TIME LOAN FEE CHARGED WITH AN AMOUNT OF {totalFeeFlatAmount}.";
                                newLedgerEntry.TransactionType = _debitTransactionType;
                                newLedgerEntry.ItemId = loan.Id;
                                newLedgerEntry.JvId = RevenueClientJVID;
                                break;
                            case "FEE_PAYABLE":
                                clientAccount.CurrentBalance = (double)totalFeeFlatAmount;
                                newLedgerEntry.Credit = (double)totalFeeFlatAmount;
                                newLedgerEntry.Debit = 0;
                                newLedgerEntry.Description = $"FEE_PAYABLE - ONE-TIME LOAN FEE CHARGED WITH AN AMOUNT OF {totalFeeFlatAmount}.";
                                newLedgerEntry.TransactionType = _creditTransactionType;
                                newLedgerEntry.ItemId = loan.Id;
                                newLedgerEntry.JvId = RevenueClientJVID;
                                transactionLines.Add(new TransactionLine()
                                {
                                    TransactionHeaderId = transactionHeader.Id,
                                    ItemPrice = totalFeeFlatAmount,
                                    ItemQuantity = 1,
                                    ItemTotalPrice = totalFeeFlatAmount,
                                    ItemName = "ONE-TIME LOAN FEE",
                                    ItemSource = "Billing.Fee",
                                    ItemSourceId = loan.Id
                                });
                                break;
                            case "INTEREST_EXPENSE":
                                if (loan.InterestPercentage != null)
                                {
                                    clientAccount.CurrentBalance = InterestAmount;
                                    newLedgerEntry.Credit = 0;
                                    newLedgerEntry.Debit = InterestAmount;
                                    newLedgerEntry.Description = $"INTEREST_EXPENSE - INTEREST RECEIVABLE OF {InterestAmount.ToString("N0")} CALCULATED AT {loan.InterestPercentage}%.";
                                    newLedgerEntry.TransactionType = _debitTransactionType;
                                    newLedgerEntry.ItemId = loan.Id;
                                    newLedgerEntry.JvId = RevenueClientJVID;
                                }
                                else
                                {
                                    clientAccount.CurrentBalance = 0;
                                }
                                break;
                            case "INTEREST_PAYABLE":
                                if (loan.InterestPercentage != null)
                                {
                                    clientAccount.CurrentBalance = InterestAmount;
                                    newLedgerEntry.Credit = InterestAmount;
                                    newLedgerEntry.Debit = 0;
                                    newLedgerEntry.Description = $"INTEREST_PAYABLE - INTEREST RECEIVABLE OF {InterestAmount.ToString("N0")} CALCULATED AT {loan.InterestPercentage}%.";
                                    newLedgerEntry.TransactionType = _creditTransactionType;
                                    newLedgerEntry.ItemId = loan.Id;
                                    newLedgerEntry.JvId = RevenueClientJVID;
                                    transactionLines.Add(new TransactionLine()
                                    {
                                        TransactionHeaderId = transactionHeader.Id,
                                        ItemPrice = (decimal)InterestAmount,
                                        ItemQuantity = 1,
                                        ItemTotalPrice = (decimal)InterestAmount,
                                        ItemName = "INTEREST PAYABLE",
                                        ItemSource = "Catalog.Item",
                                        ItemSourceId = loan.Id
                                    });
                                }
                                else
                                {
                                    clientAccount.CurrentBalance = 0;
                                }
                                break;
                            default:
                                clientAccount.CurrentBalance = 0;
                                break;
                        }

                        var newClientAccount = await _unitOfWork.GetRepository<ClientAccount>().AddAsync(clientAccount);
                        await _unitOfWork.SaveAsync();

                        if (newLedgerEntry.Credit != null && newLedgerEntry.Debit != null)
                        {
                            newLedgerEntry.ClientAccountId = newClientAccount.Id;
                            allEntries.Add(newLedgerEntry);
                        }
                    }
                    else
                    {
                        return Failure<ApplyForLoanResponse>(message: $"Unable to proceed with the loan application. Account Type with tag '{tag}' not found.");
                    }
                }

                var inProgressStatus = await _unitOfWork.CriteriaRepository.GetCriteriaByTag(TransactionHeaderStatusEnum.Inprogress.GetTag(), CriteriaCategoryEnum.TransactionStatus);
                if (inProgressStatus == null)
                {
                    return Failure<ApplyForLoanResponse>(message: $"Could not find '{TransactionHeaderStatusEnum.Inprogress.GetTag()}' Status.");
                }
                transactionHeader.Status = null;
                transactionHeader.StatusId = inProgressStatus.Id;
                transactionHeader.TotalAmount = request.LoanAmount + totalFeeFlatAmount + (decimal)InterestAmount;
                if (transactionHeader.Info != null)
                {
                    transactionHeader.Info.ClassId = matchingClass.Id;
                }
                else
                {
                    return Failure<ApplyForLoanResponse>(message: $"Could not get the transaction header info.");

                }

                await _unitOfWork.GetRepository<TransactionHeader>().UpdateAsync(transactionHeader);

                await _unitOfWork.GetRepository<TransactionLine>().AddBulkAsync(transactionLines);
                await _unitOfWork.SaveAsync();

                if (allEntries.Count > 0)
                {
                    await _unitOfWork.GetRepository<LedgerEntry>().AddBulkAsync(allEntries);
                    await _unitOfWork.SaveAsync();
                }

                tenantCachAccount.PreviousBalance = tenantCachAccount.CurrentBalance;
                tenantCachAccount.CurrentBalance = tenantCachAccount.CurrentBalance - request.LoanAmount;

                tenantLoanReceivableAccount.PreviousBalance = tenantLoanReceivableAccount.CurrentBalance;
                tenantLoanReceivableAccount.CurrentBalance = tenantLoanReceivableAccount.CurrentBalance + request.LoanAmount;

                tenantFeeReceivableAccount.PreviousBalance = tenantFeeReceivableAccount.CurrentBalance;
                tenantFeeReceivableAccount.CurrentBalance = tenantFeeReceivableAccount.CurrentBalance + totalFeeFlatAmount;

                tenantInterestReceivableAccount.PreviousBalance = tenantInterestReceivableAccount.CurrentBalance;
                tenantInterestReceivableAccount.CurrentBalance = tenantInterestReceivableAccount.CurrentBalance + (decimal)InterestAmount;

                tenantFeeIncomeAccount.PreviousBalance = tenantFeeIncomeAccount.CurrentBalance;
                tenantFeeIncomeAccount.CurrentBalance = tenantFeeIncomeAccount.CurrentBalance + totalFeeFlatAmount;

                tenantInterestIncomeAccount.PreviousBalance = tenantInterestIncomeAccount.CurrentBalance;
                tenantInterestIncomeAccount.CurrentBalance = tenantInterestIncomeAccount.CurrentBalance + (decimal)InterestAmount;

                tenantCachAccount.AccountStatus = null;
                tenantCachAccount.AccountType = null;
                tenantLoanReceivableAccount.AccountStatus = null;
                tenantLoanReceivableAccount.AccountType = null;
                tenantFeeReceivableAccount.AccountStatus = null;
                tenantFeeReceivableAccount.AccountType = null;
                tenantInterestReceivableAccount.AccountStatus = null;
                tenantInterestReceivableAccount.AccountType = null;
                tenantFeeIncomeAccount.AccountStatus = null;
                tenantFeeIncomeAccount.AccountType = null;
                tenantInterestIncomeAccount.AccountStatus = null;
                tenantInterestIncomeAccount.AccountType = null;

                await _unitOfWork.GetRepository<TenantAccount>().UpdateBulkAsync(new List<TenantAccount>() {
                    tenantCachAccount, tenantLoanReceivableAccount, tenantFeeReceivableAccount, tenantInterestReceivableAccount,tenantFeeIncomeAccount, tenantInterestIncomeAccount});
                await _unitOfWork.SaveAsync();

                List<LedgerEntry> TenantLedgerEntries = new List<LedgerEntry>();

                LedgerEntry tenantCashLedgerEntry = new LedgerEntry();
                tenantCashLedgerEntry.CurrencyId = currency.Id;
                tenantCashLedgerEntry.Credit = (double)request.LoanAmount;
                tenantCashLedgerEntry.Debit = 0;
                tenantCashLedgerEntry.Description = $"CASH - LOAN PRINCIPAL AMOUNT OF {request.LoanAmount} DISBURSED TO CLIENT ACCOUNT.";
                tenantCashLedgerEntry.TransactionType = _creditTransactionType;
                tenantCashLedgerEntry.ItemId = loan.Id;
                tenantCashLedgerEntry.JvId = DisbursementTenantJVID;
                tenantCashLedgerEntry.TransactionId = transactionHeader.Id;
                tenantCashLedgerEntry.TenantAccountId = tenantCachAccount.Id;
                TenantLedgerEntries.Add(tenantCashLedgerEntry);

                LedgerEntry tenantLoanReceivableLedgerEntry = new LedgerEntry();
                tenantLoanReceivableLedgerEntry.CurrencyId = currency.Id;
                tenantLoanReceivableLedgerEntry.Credit = 0;
                tenantLoanReceivableLedgerEntry.Debit = (double)request.LoanAmount;
                tenantLoanReceivableLedgerEntry.Description = $"LOAN_RECEIVABLE - LOAN PRINCIPAL AMOUNT OF {request.LoanAmount} Receivable TO CLIENT ACCOUNT.";
                tenantLoanReceivableLedgerEntry.TransactionType = _debitTransactionType;
                tenantLoanReceivableLedgerEntry.ItemId = loan.Id;
                tenantLoanReceivableLedgerEntry.JvId = DisbursementTenantJVID;
                tenantLoanReceivableLedgerEntry.TransactionId = transactionHeader.Id;
                tenantLoanReceivableLedgerEntry.TenantAccountId = tenantLoanReceivableAccount.Id;
                TenantLedgerEntries.Add(tenantLoanReceivableLedgerEntry);

                LedgerEntry tenantFeeReceivableLedgerEntry = new LedgerEntry();
                tenantFeeReceivableLedgerEntry.CurrencyId = currency.Id;
                tenantFeeReceivableLedgerEntry.Credit = 0;
                tenantFeeReceivableLedgerEntry.Debit = (double)totalFeeFlatAmount;
                tenantFeeReceivableLedgerEntry.Description = $"FEES_RECEIVABLE - LOAN PROCESSING FEE OF {totalFeeFlatAmount} CHARGED TO CLIENT.";
                tenantFeeReceivableLedgerEntry.TransactionType = _debitTransactionType;
                tenantFeeReceivableLedgerEntry.ItemId = loan.Id;
                tenantFeeReceivableLedgerEntry.JvId = RevenueTenantJVID;
                tenantFeeReceivableLedgerEntry.TransactionId = transactionHeader.Id;
                tenantFeeReceivableLedgerEntry.TenantAccountId = tenantFeeReceivableAccount.Id;
                TenantLedgerEntries.Add(tenantFeeReceivableLedgerEntry);

                LedgerEntry tenantFeeIncomeLedgerEntry = new LedgerEntry();
                tenantFeeIncomeLedgerEntry.CurrencyId = currency.Id;
                tenantFeeIncomeLedgerEntry.Credit = (double)totalFeeFlatAmount;
                tenantFeeIncomeLedgerEntry.Debit = 0;
                tenantFeeIncomeLedgerEntry.Description = $"FEES_INCOME - LOAN PROCESSING FEE OF {totalFeeFlatAmount} CHARGED TO CLIENT.";
                tenantFeeIncomeLedgerEntry.TransactionType = _creditTransactionType;
                tenantFeeIncomeLedgerEntry.ItemId = loan.Id;
                tenantFeeIncomeLedgerEntry.JvId = RevenueTenantJVID;
                tenantFeeIncomeLedgerEntry.TransactionId = transactionHeader.Id;
                tenantFeeIncomeLedgerEntry.TenantAccountId = tenantFeeIncomeAccount.Id;

                TenantLedgerEntries.Add(tenantFeeIncomeLedgerEntry);

                LedgerEntry tenantInterestReceivableLedgerEntry = new LedgerEntry();
                tenantInterestReceivableLedgerEntry.CurrencyId = currency.Id;
                tenantInterestReceivableLedgerEntry.Credit = 0;
                tenantInterestReceivableLedgerEntry.Debit = InterestAmount;
                tenantInterestReceivableLedgerEntry.Description = $"INTEREST_RECEIVABLE - LOAN INTEREST OF {InterestAmount} RECOGNIZED AT DISBURSEMENT.";
                tenantInterestReceivableLedgerEntry.TransactionType = _debitTransactionType;
                tenantInterestReceivableLedgerEntry.ItemId = loan.Id;
                tenantInterestReceivableLedgerEntry.JvId = RevenueTenantJVID;
                tenantInterestReceivableLedgerEntry.TransactionId = transactionHeader.Id;
                tenantInterestReceivableLedgerEntry.TenantAccountId = tenantInterestReceivableAccount.Id;

                TenantLedgerEntries.Add(tenantInterestReceivableLedgerEntry);

                LedgerEntry tenantInterestIncomeLedgerEntry = new LedgerEntry();
                tenantInterestIncomeLedgerEntry.CurrencyId = currency.Id;
                tenantInterestIncomeLedgerEntry.Credit = InterestAmount;
                tenantInterestIncomeLedgerEntry.Debit = 0;
                tenantInterestIncomeLedgerEntry.Description = $"INTEREST_INCOME - LOAN INTEREST OF {InterestAmount} RECOGNIZED AT DISBURSEMENT.";
                tenantInterestIncomeLedgerEntry.TransactionType = _creditTransactionType;
                tenantInterestIncomeLedgerEntry.ItemId = loan.Id;
                tenantInterestIncomeLedgerEntry.JvId = RevenueTenantJVID;
                tenantInterestIncomeLedgerEntry.TransactionId = transactionHeader.Id;
                tenantInterestIncomeLedgerEntry.TenantAccountId = tenantInterestIncomeAccount.Id;
                TenantLedgerEntries.Add(tenantInterestIncomeLedgerEntry);

                await _unitOfWork.GetRepository<LedgerEntry>().AddBulkAsync(TenantLedgerEntries);
                await _unitOfWork.SaveAsync();

                //update daily loan summary table
                //await DailyLoanSummaryUpdate(new LoanSummaryCalculationDto()
                //{
                //    DailyLendingAmount = request.LoanAmount,
                //    Interests = InterestAmount,
                //    FeeAmount = totalFeeFlatAmount
                //}, LoanDailySummaryOperation.Apply);

                await _journalQueue.Produce(new JournalItem<LoanSummaryCalculationDto, LoanDailySummaryOperation>()
                {
                    Values = new LoanSummaryCalculationDto()
                    {
                        DailyLendingAmount = request.LoanAmount,
                        Interests = InterestAmount,
                        FeeAmount = totalFeeFlatAmount
                    },
                    Operation = LoanDailySummaryOperation.Apply
                });

                return Success<ApplyForLoanResponse>(message: "Loan account setup completed successfully for the client.");
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<ApplyForLoanResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<CreateLoanResponse>> CreateLoan(CreateLoanRequest request, bool isAdmin)
        {
            try
            {
                string loanName = request.LoanName.Replace(" ", "_").ToUpper();
                var existedLoan = (await _unitOfWork.ItemRepository.GetAsync(i => !string.IsNullOrEmpty(i.Tag) && i.Tag.ToLower() == loanName.ToLower())).FirstOrDefault();
                if (existedLoan != null)
                {
                    return Failure<CreateLoanResponse>(message: $"Unable to proceed with loan creation: A loan with the tag '{loanName}' already exists.");
                }

                var tenantId = _scopeDataCarrier.TenantId;
                var LoanItemType = (await _unitOfWork.ItemTypeRepository.GetAsync(it => it.Tag == "LOAN")).FirstOrDefault();
                if (LoanItemType == null)
                {
                    return Failure<CreateLoanResponse>(message: "Unable to proceed with loan creation: Item type with tag 'LOAN' was not found in the database.");
                }
                var LoanItemCategory = (await _unitOfWork.ItemCategoryRepository.GetAsync(it => it.Tag == "GENERAL")).FirstOrDefault();
                if (LoanItemCategory == null)
                {
                    return Failure<CreateLoanResponse>(message: "Unable to proceed with loan creation: Item category with tag 'GENERAL' was not found in the database.");
                }
                var loanFeeOneTimeType = (await _feeTypeRepository.GetAsync(ft => ft.Tag == "ONE_TIME")).FirstOrDefault();
                var loanFeePenaltyType = (await _feeTypeRepository.GetAsync(ft => ft.Tag == "PENALTY")).FirstOrDefault();

                if (loanFeeOneTimeType == null || loanFeePenaltyType == null)
                {
                    return Failure<CreateLoanResponse>(message: "Unable to proceed with loan creation: Fee type with tag 'ONE_TIME' or 'PENALTY' was not found in the database.");
                }
                if (request.LoanAmount <= 0)
                {
                    return Failure<CreateLoanResponse>(message: "Unable to proceed with loan creation: Loan amount should be greater than zero.");
                }

                if ((request.LoanFees?.Any(fee => fee.FeeValue < 0) ?? false) || (request.LoanPenalties?.Any(penalty => penalty.FeeValue < 0) ?? false))
                {
                    return Failure<CreateLoanResponse>(message: "Unable to proceed with loan creation: Fee or penalty value cannot be negative.");
                }

                if (request.InteresetPercentage < 0 || request.InteresetPercentage > 100)
                {
                    return Failure<CreateLoanResponse>(message: "Unable to proceed with loan creation: Interest percentage must be between 0 and 100.");
                }

                Item item = new Item();
                item.ItemTypeId = LoanItemType.Id;
                item.TenantId = tenantId;
                item.Tag = loanName;
                item.Price = request.LoanAmount;
                item.CurrencyId = request.CurrencyId;
                item.ItemCategoryId = LoanItemCategory.Id;
                item.InterestPercentage = request.InteresetPercentage;

                var newItem = await _unitOfWork.ItemRepository.AddAsync(item);
                await _unitOfWork.SaveAsync();

                var fixedPriceId = (await _unitOfWork.CriteriaRepository.GetAsync(c => c.Tag == "FIXED_PRICE" && c.Category != null && c.Category.Tag == "FEE_PRICING_MODEL_TYPE", null, "Category")).FirstOrDefault();
                if (fixedPriceId == null)
                {
                    return Failure<CreateLoanResponse>(message: "Unable to proceed with loan creation: Criteria with tag 'FIXED_PRICE' was not found in the database.");
                }

                List<Fee> feesList = new List<Fee>();

                if (request.LoanFees != null)
                {
                    foreach (var loanFee in request.LoanFees)
                    {
                        Fee newFee = new Fee();
                        newFee.FeeTypeId = loanFeeOneTimeType.Id;
                        newFee.TenantId = tenantId;
                        newFee.Name = !string.IsNullOrEmpty(loanFee.FeeName) ? loanFee.FeeName : "";
                        newFee.Description = !string.IsNullOrEmpty(loanFee.FeeDescription) ? loanFee.FeeDescription : "";
                        newFee.FeeCurrencyId = loanFee.FeeCurrencyId;
                        newFee.ItemId = item.Id;
                        newFee.FlatAmount = loanFee.FeeValue;
                        newFee.PricingModelTypeId = fixedPriceId.Id;
                        feesList.Add(newFee);
                    }
                }

                if (request.LoanPenalties != null)
                {
                    foreach (var penaltyFee in request.LoanPenalties)
                    {
                        Fee newFee = new Fee();
                        newFee.TenantId = tenantId;
                        newFee.FeeTypeId = loanFeePenaltyType.Id;
                        newFee.Name = !string.IsNullOrEmpty(penaltyFee.FeeName) ? penaltyFee.FeeName : "";
                        newFee.Description = !string.IsNullOrEmpty(penaltyFee.FeeDescription) ? penaltyFee.FeeDescription : "";
                        newFee.FeeCurrencyId = penaltyFee.FeeCurrencyId;
                        newFee.ItemId = item.Id;
                        newFee.FlatAmount = penaltyFee.FeeValue;
                        newFee.PricingModelTypeId = fixedPriceId.Id;
                        feesList.Add(newFee);
                    }
                }

                await _unitOfWork.GetRepository<Fee>().AddBulkAsync(feesList);
                await _unitOfWork.SaveAsync();

                return Success<CreateLoanResponse>(message: "Loan has been successfully created.");
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<CreateLoanResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<UpdateLoanResponse>> UpdateLoan(UpdateLoanRequest request, bool isAdmin)
        {
            try
            {
                var tenantId = _scopeDataCarrier.TenantId;
                var item = new Item();
                if (request.LoanRecordGuid != null)
                {
                    item = (await _unitOfWork.ItemRepository.GetAsync(i => i.RecordGuid == request.LoanRecordGuid)).FirstOrDefault();
                    if (item == null)
                    {
                        return Failure<UpdateLoanResponse>(message: "Please make sure to enter a valid loan.");
                    }
                }
                else
                {
                    item = (await _unitOfWork.ItemRepository.GetAsync(i => i.Tag == "MAIN_LOAN")).FirstOrDefault();
                    if (item == null)
                    {
                        return Failure<UpdateLoanResponse>(message: "Could not find the main loan.");
                    }
                }
                var LoanItemType = (await _unitOfWork.ItemTypeRepository.GetAsync(it => it.Tag == "LOAN")).FirstOrDefault();
                if (LoanItemType == null)
                {
                    return Failure<UpdateLoanResponse>(message: "Unable to proceed with updating loan: Item type with tag 'LOAN' was not found in the database.");
                }
                if (item.ItemTypeId != LoanItemType.Id)
                {
                    return Failure<UpdateLoanResponse>(message: "This API is only for updating items of type 'Loan'.");
                }

                //string loanName = "";
                //if (!string.IsNullOrEmpty(request.LoanName))
                //{
                //    loanName = request.LoanName.Replace(" ", "_").ToUpper();
                //    var existedLoan = (await _unitOfWork.ItemRepository.GetAsync(i => !string.IsNullOrEmpty(i.Tag) && i.Tag.ToLower() == loanName.ToLower() && i.Id != item.Id)).FirstOrDefault();
                //    if (existedLoan != null)
                //    {
                //        return Failure<UpdateLoanResponse>(message: $"Unable to proceed with updating loan: A loan with the tag '{loanName}' already exists.");
                //    }
                //} 

                var loanFeeOneTimeType = (await _feeTypeRepository.GetAsync(ft => ft.Tag == "ONE_TIME")).FirstOrDefault();
                var loanFeePenaltyType = (await _feeTypeRepository.GetAsync(ft => ft.Tag == "PENALTY")).FirstOrDefault();

                if (loanFeeOneTimeType == null || loanFeePenaltyType == null)
                {
                    return Failure<UpdateLoanResponse>(message: "Unable to proceed with updating loan: Fee type with tag 'ONE_TIME' or 'PENALTY' was not found in the database.");
                }
                if (request.LoanAmount <= 0)
                {
                    return Failure<UpdateLoanResponse>(message: "Unable to proceed with updating loan: Loan amount should be greater than zero.");
                }

                if ((request.LoanFees?.Any(fee => fee.FeeValue < 0) ?? false) || (request.LoanPenalties?.Any(penalty => penalty.FeeValue < 0) ?? false))
                {
                    return Failure<UpdateLoanResponse>(message: "Unable to proceed with updating loan: Fee or penalty value cannot be negative.");
                }

                if (request.InteresetPercentage < 0 || request.InteresetPercentage > 100)
                {
                    return Failure<UpdateLoanResponse>(message: "Unable to proceed with updating loan: Interest percentage must be between 0 and 100.");
                }

                item.ItemTypeId = LoanItemType.Id;
                //if (!string.IsNullOrEmpty(loanName))
                //{
                //    item.Tag = loanName;
                //} 
                item.Price = request.LoanAmount;
                item.CurrencyId = request.CurrencyId;
                item.InterestPercentage = request.InteresetPercentage;

                var newItem = await _unitOfWork.ItemRepository.UpdateAsync(item);
                await _unitOfWork.SaveAsync();

                var fixedPriceId = (await _unitOfWork.CriteriaRepository.GetAsync(c => c.Tag == "FIXED_PRICE" && c.Category != null && c.Category.Tag == "FEE_PRICING_MODEL_TYPE", null, "Category")).FirstOrDefault();
                if (fixedPriceId == null)
                {
                    return Failure<UpdateLoanResponse>(message: "Unable to proceed with updating loan: Criteria with tag 'FIXED_PRICE' was not found in the database.");
                }

                var feeRepo = _unitOfWork.GetRepository<Fee>();
                List<Fee> alreadyAddedFees = (await feeRepo.GetAsync(f => f.ItemId == item.Id)).ToList();
                await feeRepo.DeleteBulkAsync(alreadyAddedFees);
                await _unitOfWork.SaveAsync();

                List<Fee> feesList = new List<Fee>();
                if (request.LoanFees != null)
                {
                    foreach (var loanFee in request.LoanFees)
                    {
                        Fee newFee = new Fee();
                        newFee.FeeTypeId = loanFeeOneTimeType.Id;
                        newFee.TenantId = tenantId;
                        newFee.Name = !string.IsNullOrEmpty(loanFee.FeeName) ? loanFee.FeeName : "";
                        newFee.Description = !string.IsNullOrEmpty(loanFee.FeeDescription) ? loanFee.FeeDescription : "";
                        newFee.FeeCurrencyId = loanFee.FeeCurrencyId;
                        newFee.ItemId = item.Id;
                        newFee.FlatAmount = loanFee.FeeValue;
                        newFee.PricingModelTypeId = fixedPriceId.Id;
                        feesList.Add(newFee);
                    }
                }

                if (request.LoanPenalties != null)
                {
                    foreach (var penaltyFee in request.LoanPenalties)
                    {
                        Fee newFee = new Fee();
                        newFee.TenantId = tenantId;
                        newFee.FeeTypeId = loanFeePenaltyType.Id;
                        newFee.Name = !string.IsNullOrEmpty(penaltyFee.FeeName) ? penaltyFee.FeeName : "";
                        newFee.Description = !string.IsNullOrEmpty(penaltyFee.FeeDescription) ? penaltyFee.FeeDescription : "";
                        newFee.FeeCurrencyId = penaltyFee.FeeCurrencyId;
                        newFee.ItemId = item.Id;
                        newFee.FlatAmount = penaltyFee.FeeValue;
                        newFee.PricingModelTypeId = fixedPriceId.Id;
                        feesList.Add(newFee);
                    }
                }

                await feeRepo.AddBulkAsync(feesList);
                await _unitOfWork.SaveAsync();

                return Success<UpdateLoanResponse>(message: "Loan has been successfully updated.");
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<UpdateLoanResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ProcessRequestDto> SendLowBudgetEmail(AccountLowBudgetDto dto, long requestId)
        {
            Console.WriteLine("Sending Low Budget Email: Started");
            ProcessRequestDto result = new ProcessRequestDto();
            var response = await _unitOfWork.GetRepository<MontyMobile.SI.Data.Entities.Configuration.Tenant>().GetAsQueryable(x => x.TenantKey == "mtn_cameroon").FirstOrDefaultAsync();
            if (response == null)
            {
                Console.WriteLine("Sending Low Budget Email: Error - could not get the tenant");
                result.Success = false;
                result.ErrorMessage = "Sending Low Budget Email: Error - could not get the tenant";
                return result;
            }

            _scopeDataCarrier.TenantId = dto.TenantId;
            _scopeDataCarrier.Tenant = response.RecordGuid.ToString();

            string tenantAccountEmail = await _globalConfigurationRepository.GetValueByKeyAsync("TENANT_ACCOUNT_EMAIL") ?? throw new Exception(message: "TENANT_ACCOUNT_EMAIL does not exist in the database.");


            var tenantAccount = (await _unitOfWork.GetRepository<TenantAccount>().GetAsync(ta => ta.Id == dto.TenantAccountId && ta.AccountStatus!.Tag == "ACTIVE" && ta.AccountType!.Tag == "CASH")).FirstOrDefault();

            if (tenantAccount == null)
            {
                result.Success = false;
                Console.WriteLine("Sending Low Budget Email: Could not find tenant account.");
                return result;
            }

            var remainingPercentage = tenantAccount.CurrentBalance / tenantAccount.ReferneceBalance * 100;
            var placeholders = new Dictionary<string, string>
            {
                { "CurrentBalance", tenantAccount.CurrentBalance.ToString("N0") },
                { "ReferenceBalance",tenantAccount.ReferneceBalance != null ? tenantAccount.ReferneceBalance.Value.ToString("N0"): "0"},
                { "PercentageRemaining",  $"{remainingPercentage:N2}%"  }
            };

            string templatePath = Path.Combine(_env.ContentRootPath, "Templates", "WalletLowBudgetTemplate.html");
            string templateContent = EmailHelper.ReadTemplate(templatePath);

            string emailBody = EmailHelper.PopulateTemplate(templateContent, placeholders);

            try
            {
                result.Success = true;
                Console.WriteLine("Sending Low Budget Email: Getting SMTP config.");
                var smtpConfig = (await _unitOfWork.SmtpConfigurationRepository.GetAsync
                        (x => x.ClientId == null && x.ProviderId == null && x.TenantId == dto.TenantId)).FirstOrDefault();
                if (smtpConfig == null)
                {
                    Console.WriteLine("Sending Low Budget Email: Could not get the SMTP Configurations.");
                }
                await EmailHelper.SendEmailAsync(smtpConfig, tenantAccountEmail, "⚠️ Your MTN Cameroon Wallet Balance is Low", emailBody, isBodyHtml: true);

                Console.WriteLine("Sending Low Budget Email: succeeded.");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Sending Low Budget Email: Error : " + ex.ToString());
                _logger.Error(ex);
                result.Success = false;
            }

            return result;
        }
        public async Task<ApiResponse<RepayPrincipalResponse>> RepayPrincipal(RepayPrincipalRequest request, string loanTag, bool isAdmin)
        {
            try
            {
                var counterJVID = 0;
                string LoanRepaymentJVID = await GenerateJvId(counterJVID++);

                var msisdnValidationResult = ValidateMSISDN<RepayPrincipalResponse>(request.MSISDN);
                if (msisdnValidationResult != null)
                {
                    return msisdnValidationResult;
                }
                long? tenantId = _scopeDataCarrier.TenantId;
                if (tenantId == null)
                {
                    return Failure<RepayPrincipalResponse>(message: "Please make sure to enter a valid tenant.");
                }
                var currency = await _currencyService.GetDefaultCurrency();
                if (request.Amount <= 0)
                {
                    return Failure<RepayPrincipalResponse>(message: "Please make sure to enter a valid amount.");
                }

                var loan = (await _unitOfWork.ItemRepository.GetAsync(i => i.Tag == loanTag)).FirstOrDefault();
                if (loan == null)
                {
                    return Failure<RepayPrincipalResponse>(message: "Could not find the loan.");
                }

                var client = (await _unitOfWork.ClientRepository.GetAsync(c => c.Contact != null && c.Contact.Count > 0 && c.Contact.First().MobileNumber == request.MSISDN, null, "Contact")).FirstOrDefault();
                if (client == null)
                {
                    return Failure<RepayPrincipalResponse>(message: "MSISDN not found.");
                }

                var transactionHeaders = await _transactionHeaderRepository.GetAsync(
                    filter: th => th.ClientId == client.Id
                                  && (th.Status!.Tag == TransactionHeaderStatusEnum.Inprogress.GetTag()
                                      || th.Status!.Tag == TransactionHeaderStatusEnum.Litigated.GetTag()),
                    orderBy: null,
                    include: "Status");
                if (transactionHeaders.Count() > 1)
                {
                    return Failure<RepayPrincipalResponse>(message: "Multiple transaction headers are open and still in progress.");
                }
                var transactionHeader = transactionHeaders.FirstOrDefault();
                if (transactionHeader == null)
                {
                    return Failure<RepayPrincipalResponse>(message: _transactionHeaderNotFoundMessage);
                }


                var clientAccounts = (await _clientAccountRepository.GetAsync(
                    filter: ca => ca.ClientId == client.Id
                                  && (ca.AccountStatus!.Tag == "ACTIVE"
                                      || ca.AccountStatus!.Tag == "UNDER_LITIGATION"),
                    orderBy: null,
                    include: "AccountStatus,AccountType")).ToList();

                var ClientLoanPayableAccount = clientAccounts.FirstOrDefault(ca => ca.AccountType!.Tag == "LOAN_PAYABLE");
                var ClientWalletCashAccount = clientAccounts.FirstOrDefault(ca => ca.AccountType!.Tag == "WALLET_CASH");

                var ClientExternalSourcePaymentAccount = clientAccounts.FirstOrDefault(ca => ca.AccountType!.Tag == "EXTERNAL_SOURCE_PAYMENT");

                var ClientInterestPayableAccount = clientAccounts.FirstOrDefault(ca => ca.AccountType!.Tag == "INTEREST_PAYABLE");
                var ClientInterestExpenseAccount = clientAccounts.FirstOrDefault(ca => ca.AccountType!.Tag == "INTEREST_EXPENSE");

                var ClientFeesPayableAccount = clientAccounts.FirstOrDefault(ca => ca.AccountType!.Tag == "FEE_PAYABLE");
                var ClientFeesExpenseAccount = clientAccounts.FirstOrDefault(ca => ca.AccountType!.Tag == "FEE_EXPENSE");

                var ClientPenaltyPayableAccount = clientAccounts.FirstOrDefault(ca => ca.AccountType!.Tag == "PENALTY_PAYABLE");
                var ClientPenaltyExpenseAccount = clientAccounts.FirstOrDefault(ca => ca.AccountType!.Tag == "PENALTY_EXPENSE");

                var ClientOverpaymentAccount = clientAccounts.FirstOrDefault(ca => ca.AccountType!.Tag == "OVERPAYMENT_SURPLUS");


                if (ClientLoanPayableAccount == null || ClientInterestPayableAccount == null || ClientInterestExpenseAccount == null || ClientFeesPayableAccount == null || ClientFeesExpenseAccount == null ||
                    ClientPenaltyPayableAccount == null || ClientPenaltyExpenseAccount == null
                    || ClientOverpaymentAccount == null || ClientWalletCashAccount == null || ClientExternalSourcePaymentAccount == null)
                {
                    return Failure<RepayPrincipalResponse>(message: "Could not find some of main client accounts.");
                }

                double totalPayables = ClientLoanPayableAccount.CurrentBalance +
                     ClientInterestPayableAccount.CurrentBalance +
                     ClientFeesPayableAccount.CurrentBalance +
                     ClientPenaltyPayableAccount.CurrentBalance;

                var tenantAccounts = (await _unitOfWork.GetRepository<TenantAccount>().GetAsync(ta => ta.TenantId == tenantId && ta.AccountStatus!.Tag == "ACTIVE", null, "AccountType")).ToList();
                var TenantCashAccount = tenantAccounts.FirstOrDefault(ta => ta.AccountType!.Tag == "CASH");
                var TenantLoansReceivableAccount = tenantAccounts.FirstOrDefault(ta => ta.AccountType!.Tag == "LOAN_RECEIVABLE");
                var TenantInterestReceivableAccount = tenantAccounts.FirstOrDefault(ta => ta.AccountType!.Tag == "INTEREST_RECEIVABLE");
                var TenantFeesReceivableAccount = tenantAccounts.FirstOrDefault(ta => ta.AccountType!.Tag == "FEE_RECEIVABLE");
                var TenantPenaltyReceivableAccount = tenantAccounts.FirstOrDefault(ta => ta.AccountType!.Tag == "PENALTY_RECEIVABLE");
                var TenantInterestCollectedAccount = tenantAccounts.FirstOrDefault(ta => ta.AccountType!.Tag == "INTEREST_COLLECTED");
                var TenantFeesCollectedAccount = tenantAccounts.FirstOrDefault(ta => ta.AccountType!.Tag == "FEE_COLLECTED");
                var TenantPenaltyCollectedAccount = tenantAccounts.FirstOrDefault(ta => ta.AccountType!.Tag == "PENALTY_COLLECTED");


                if (TenantCashAccount == null || TenantInterestCollectedAccount == null || TenantFeesCollectedAccount == null || TenantPenaltyCollectedAccount == null || TenantLoansReceivableAccount == null
                    || TenantInterestReceivableAccount == null || TenantFeesReceivableAccount == null || TenantPenaltyReceivableAccount == null)
                {
                    return Failure<RepayPrincipalResponse>(message: "Could not find some of main tenant accounts.");
                }

                List<ClientAccount> clientAccountsTobeUpdated = new List<ClientAccount>();
                List<TenantAccount> tenantAccountsTobeUpdated = new List<TenantAccount>();
                List<LedgerEntry> ledgerEntriesTobeAddded = new List<LedgerEntry>();
                List<TransactionPayment> TransactionPaymentsToBeAdded = new List<TransactionPayment>();


                var succeededPaymentStatus = await _unitOfWork.CriteriaRepository.GetCriteriaByTag(TransactionPaymentStatusEnum.Success.GetTag(), CriteriaCategoryEnum.TransactionPaymentStatus);
                if (succeededPaymentStatus == null)
                {
                    return Failure<RepayPrincipalResponse>(message: $"Could not find payment '{TransactionPaymentStatusEnum.Success.GetTag()}' Status.");
                }

                var fullyPaymentType = await _unitOfWork.CriteriaRepository.GetCriteriaByTag("FULLY", CriteriaCategoryEnum.TransactionPaymentType);
                if (fullyPaymentType == null)
                {
                    return Failure<RepayPrincipalResponse>(message: $"Could not find payment type 'FULLY' Status.");
                }

                var accountAllocations =
                    new List<(ClientAccount? clientAccountCredit, ClientAccount clientAccountDebit, bool clientCreditIncrease, bool clientDebitIncrease,
                    string clientLedgerDescription, bool isExternalSource, TenantAccount? tenantAccountCredit, TenantAccount? tenantAccountDebit, bool tenantCreditIncrease, bool tenantDebitIncrease,
                    string tenantLedgerDescription, string key)>
                    {
                        (ClientWalletCashAccount,ClientLoanPayableAccount,false, false, "LOAN REPAYMENT OF",false,
                        TenantLoansReceivableAccount,TenantCashAccount, false,true,"LOAN REPAYMENT OF","PAYMENT"),

                        (ClientExternalSourcePaymentAccount,ClientInterestPayableAccount, true, false , "LOAN INTEREST PAYMENT OF",true,
                        TenantInterestReceivableAccount, TenantInterestCollectedAccount,false,true, "LOAN INTEREST PAYMENT OF","INTEREST"),

                        (ClientExternalSourcePaymentAccount,ClientFeesPayableAccount, true, false , "LOAN FEES PAYMENT OF",true,
                        TenantFeesReceivableAccount, TenantFeesCollectedAccount,false,true, "LOAN FEES PAYMENT OF","FEE"),

                        (ClientExternalSourcePaymentAccount,ClientPenaltyPayableAccount, true, false , "LOAN PENALTIES PAYMENT OF",true,
                        TenantPenaltyReceivableAccount, TenantPenaltyCollectedAccount,false,true, "LOAN PENALTIES PAYMENT OF", "PENALTY"),

                        (null,ClientOverpaymentAccount, false, true , "OVER PAYMENT OF",false,
                        null, null,false,false, "","OVERPAYMENT")

                    };


                var paidAmounts = accountAllocations
                    .ToDictionary(a => a.key, a => 0m);


                var remainingAmount = request.Amount;
                var isOverPayment = false;
                foreach (var (clientAccountCredit, clientAccountDebit, clientCreditIncrease, clientDebitIncrease, clientLedgerDescription, isExternalSource,
                    tenantAccountCredit, tenantAccountDebit, tenantCreditIncrease, tenantDebitIncrease, tenantLedgerDescription, key) in accountAllocations)
                {
                    if (remainingAmount <= 0)
                        break;

                    decimal amountToUse = 0;
                    if (clientAccountDebit.AccountType!.Tag == "OVERPAYMENT_SURPLUS")
                    {
                        amountToUse = remainingAmount;
                        isOverPayment = true;
                    }
                    else
                    {
                        decimal availableBalance = (decimal)clientAccountDebit.CurrentBalance;
                        if (availableBalance <= 0)
                            continue;

                        amountToUse = Math.Min(availableBalance, remainingAmount);
                    }

                    if (isOverPayment)
                    {
                        ClientOverpaymentAccount.PreviousBalance = ClientOverpaymentAccount.CurrentBalance;
                        ClientOverpaymentAccount.CurrentBalance += (double)amountToUse;
                        ClientOverpaymentAccount.Description = $"{clientLedgerDescription} {amountToUse}.";
                        ClientOverpaymentAccount.AccountStatus = null;
                        clientAccountsTobeUpdated.Add(ClientOverpaymentAccount);
                    }
                    else
                    {
                        var CreateClientTransactionCredit = CreateClientTransaction(clientAccountCredit, amountToUse, true, clientCreditIncrease, clientLedgerDescription, LoanRepaymentJVID, transactionHeader.Id, loan, currency.Id);
                        var CreateClientTransactionDebit = CreateClientTransaction(clientAccountDebit, amountToUse, false, clientDebitIncrease, clientLedgerDescription, LoanRepaymentJVID, transactionHeader.Id, loan, currency.Id);

                        var CreateTenantTransactionCredit = CreateTenantTransaction(tenantAccountCredit, amountToUse, true, tenantCreditIncrease, tenantLedgerDescription, LoanRepaymentJVID, transactionHeader.Id, loan, currency.Id);
                        var CreateTenantTransactionDebit = CreateTenantTransaction(tenantAccountDebit, amountToUse, false, tenantDebitIncrease, tenantLedgerDescription, LoanRepaymentJVID, transactionHeader.Id, loan, currency.Id);

                        CreateClientTransactionCredit.ClientAccount.AccountStatus = null;
                        clientAccountsTobeUpdated.Add(CreateClientTransactionCredit.ClientAccount);
                        ledgerEntriesTobeAddded.Add(CreateClientTransactionCredit.ClientLedgerEntry);
                        CreateClientTransactionDebit.ClientAccount.AccountStatus = null;
                        clientAccountsTobeUpdated.Add(CreateClientTransactionDebit.ClientAccount);
                        ledgerEntriesTobeAddded.Add(CreateClientTransactionDebit.ClientLedgerEntry);

                        tenantAccountsTobeUpdated.Add(CreateTenantTransactionCredit.TenantAccount);
                        ledgerEntriesTobeAddded.Add(CreateTenantTransactionCredit.TenantLedgerEntry);
                        tenantAccountsTobeUpdated.Add(CreateTenantTransactionDebit.TenantAccount);
                        ledgerEntriesTobeAddded.Add(CreateTenantTransactionDebit.TenantLedgerEntry);

                        TransactionPayment newTransactionPayment = new TransactionPayment();

                        newTransactionPayment.TransactionHeaderId = transactionHeader.Id;
                        newTransactionPayment.ClientId = client.Id;
                        newTransactionPayment.StatusId = succeededPaymentStatus.Id;
                        newTransactionPayment.Amount = amountToUse;
                        newTransactionPayment.Tip = 0;
                        newTransactionPayment.Description = $"{tenantLedgerDescription} {amountToUse}.";
                        newTransactionPayment.TypeId = fullyPaymentType.Id;
                        newTransactionPayment.CreatedDate = DateTime.UtcNow;
                        newTransactionPayment.DestinationTenantAccountId = tenantCreditIncrease ? tenantAccountCredit.Id : tenantAccountDebit.Id;

                        TransactionPaymentsToBeAdded.Add(newTransactionPayment);
                    }

                    paidAmounts[key] += amountToUse;

                    remainingAmount -= amountToUse;
                }

                await _unitOfWork.GetRepository<LedgerEntry>().AddBulkAsync(ledgerEntriesTobeAddded);
                await _unitOfWork.GetRepository<ClientAccount>().UpdateBulkAsync(clientAccountsTobeUpdated);
                await _unitOfWork.GetRepository<TenantAccount>().UpdateBulkAsync(tenantAccountsTobeUpdated);
                await _unitOfWork.GetRepository<TransactionPayment>().AddBulkAsync(TransactionPaymentsToBeAdded);
                await _unitOfWork.SaveAsync();

                if (totalPayables <= (double)request.Amount)
                {
                    CloseLoanRequest closeRequest = new CloseLoanRequest { MSISDN = request.MSISDN, ClientAccounts = clientAccounts };
                    await CloseLoan(closeRequest);
                }


                //await DailyLoanSummaryUpdate(new LoanSummaryCalculationDto()
                //{
                //    DailyLendingCollected = paidAmounts.GetValueOrDefault("PAYMENT"),
                //    DailyFeeCollected = (double)paidAmounts.GetValueOrDefault("FEE"),
                //    DailyInterestCollected = (double)paidAmounts.GetValueOrDefault("INTEREST"),
                //    DailyPenaltyCollected = paidAmounts.GetValueOrDefault("PENALTY"),
                //}, LoanDailySummaryOperation.Collected);



                await _journalQueue.Produce(new JournalItem<LoanSummaryCalculationDto, LoanDailySummaryOperation>()
                {
                    Values = new LoanSummaryCalculationDto()
                    {
                        DailyLendingCollected = paidAmounts.GetValueOrDefault("PAYMENT"),
                        DailyFeeCollected = (double)paidAmounts.GetValueOrDefault("FEE"),
                        DailyInterestCollected = (double)paidAmounts.GetValueOrDefault("INTEREST"),
                        DailyPenaltyCollected = paidAmounts.GetValueOrDefault("PENALTY"),
                    },
                    Operation = LoanDailySummaryOperation.Collected
                });


                return Success<RepayPrincipalResponse>(message: $"A payment with an amount of {request.Amount} completed successfully.");

            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<RepayPrincipalResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<ChargePenaltyResponse>> ChargePenalty(ChargePenaltyRequest request, string loanTag)
        {
            try
            {
                long? tenantId = _scopeDataCarrier.TenantId;
                string PenaltiesJVID = await GenerateJvId(0);
                var msisdnValidationResult = ValidateMSISDN<ChargePenaltyResponse>(request.MSISDN);
                if (msisdnValidationResult != null)
                {
                    return msisdnValidationResult;
                }
                var client = (await _unitOfWork.ClientRepository.GetAsync(c => c.Contact != null && c.Contact.Count > 0 && c.Contact.First().MobileNumber == request.MSISDN, null, "Contact")).FirstOrDefault();
                if (client == null)
                {
                    return Failure<ChargePenaltyResponse>(message: "MSISDN not found.");
                    //return Failure<ChargePenaltyResponse>(message: "Please make sure to enter a valid client record guid.");
                }

                var clientPenaltyAccounts = (await _clientAccountRepository.GetAsync(ca => ca.ClientId == client.Id && ca.AccountStatus!.Tag == "ACTIVE"
                && (ca.AccountType!.Tag == "PENALTY_PAYABLE" || ca.AccountType!.Tag == "PENALTY_EXPENSE"), null, "AccountType")).ToList();
                if (clientPenaltyAccounts == null || clientPenaltyAccounts.Count != 2)
                {
                    return Failure<ChargePenaltyResponse>(message: "Could not find the client penalty accounts.");
                }
                var clientPenaltyPayableAccount = clientPenaltyAccounts.Where(ca => ca.AccountType!.Tag == "PENALTY_PAYABLE").FirstOrDefault();
                var clientPenaltyExpenseAccount = clientPenaltyAccounts.Where(ca => ca.AccountType!.Tag == "PENALTY_EXPENSE").FirstOrDefault();

                if (clientPenaltyExpenseAccount != null && clientPenaltyExpenseAccount.CurrentBalance > 0)
                {
                    return Failure<ChargePenaltyResponse>(message: "A penalty has already been charged to the client.");
                }

                var tenantPenaltyAccounts = (await _unitOfWork.GetRepository<TenantAccount>().GetAsync(ta => ta.TenantId == tenantId && ta.AccountStatus!.Tag == "ACTIVE"
                && (ta.AccountType!.Tag == "PENALTY_INCOME" || ta.AccountType!.Tag == "PENALTY_RECEIVABLE"), null, "AccountStatus,AccountType")).ToList();
                if (tenantPenaltyAccounts == null || tenantPenaltyAccounts.Count != 2)
                {
                    return Failure<ChargePenaltyResponse>(message: "Could not find the tenant penalty accounts.");
                }

                var currency = await _currencyService.GetDefaultCurrency();
                var loan = (await _unitOfWork.ItemRepository.GetAsync(i => i.Tag == loanTag)).FirstOrDefault();
                if (loan == null)
                {
                    return Failure<ChargePenaltyResponse>(message: "Could not find the loan.");
                }

                List<Fee> penalties = (await _feeRepository.GetAsync(f => f.ItemId == loan.Id && f.FeeType!.Tag == "PENALTY", null, "FeeType")).ToList();
                decimal totalPenaltiesFlatAmount = penalties.Sum(f => f.FlatAmount!.Value);
                if (totalPenaltiesFlatAmount <= 0)
                {
                    return Failure<ChargePenaltyResponse>(message: "There are no penalties set for this loan.");
                }

                var transactionHeaders = await _transactionHeaderRepository.GetAsync(th => th.ClientId == client.Id && th.Status!.Tag == TransactionHeaderStatusEnum.Inprogress.GetTag(), null, "Status");
                if (transactionHeaders.Count() > 1)
                {
                    return Failure<ChargePenaltyResponse>(message: "Multiple transaction headers are open and still in progress.");
                }
                var transactionHeader = transactionHeaders.FirstOrDefault();
                if (transactionHeader == null)
                {
                    return Failure<ChargePenaltyResponse>(message: _transactionHeaderNotFoundMessage);
                }

                List<LedgerEntry> ledgerEntrieToBeAdded = new List<LedgerEntry>();
                List<ClientAccount> clientAccountsToBeUpdated = new List<ClientAccount>();
                List<TenantAccount> tenantAccountsToBeUpdated = new List<TenantAccount>();



                var tenantPenaltyReceivableAccount = tenantPenaltyAccounts.Where(ca => ca.AccountType!.Tag == "PENALTY_RECEIVABLE").FirstOrDefault();
                var tenantPenaltyIncomeAccount = tenantPenaltyAccounts.Where(ca => ca.AccountType!.Tag == "PENALTY_INCOME").FirstOrDefault();

                if (tenantPenaltyReceivableAccount == null || tenantPenaltyIncomeAccount == null || clientPenaltyPayableAccount == null || clientPenaltyExpenseAccount == null)
                {
                    return Failure<ChargePenaltyResponse>(message: "Could not proceed with charging penalty, could find the client or tenant accounts.");
                }

                tenantPenaltyReceivableAccount.AccountStatus = null;
                tenantPenaltyReceivableAccount.AccountType = null;

                tenantPenaltyIncomeAccount.AccountStatus = null;
                tenantPenaltyIncomeAccount.AccountType = null;

                var clientTransactionCredit = CreateClientTransaction(clientPenaltyPayableAccount, totalPenaltiesFlatAmount, true, true, $"PENALTY CHARGED " + totalPenaltiesFlatAmount, PenaltiesJVID, transactionHeader.Id, loan, currency.Id);
                ledgerEntrieToBeAdded.Add(clientTransactionCredit.ClientLedgerEntry);
                clientAccountsToBeUpdated.Add(clientTransactionCredit.ClientAccount);

                var clientTransactionDebit = CreateClientTransaction(clientPenaltyExpenseAccount, totalPenaltiesFlatAmount, false, true, $"PENALTY CHARGED " + totalPenaltiesFlatAmount, PenaltiesJVID, transactionHeader.Id, loan, currency.Id);
                ledgerEntrieToBeAdded.Add(clientTransactionDebit.ClientLedgerEntry);
                clientAccountsToBeUpdated.Add(clientTransactionDebit.ClientAccount);


                var tenantTransactionDebit = CreateTenantTransaction(tenantPenaltyReceivableAccount, totalPenaltiesFlatAmount, false, true, $"PENALTY CHARGED " + totalPenaltiesFlatAmount, PenaltiesJVID, transactionHeader.Id, loan, currency.Id);
                ledgerEntrieToBeAdded.Add(tenantTransactionDebit.TenantLedgerEntry);
                tenantAccountsToBeUpdated.Add(tenantTransactionDebit.TenantAccount);

                var tenantTransactionCredit = CreateTenantTransaction(tenantPenaltyIncomeAccount, totalPenaltiesFlatAmount, true, true, $"PENALTY CHARGED " + totalPenaltiesFlatAmount, PenaltiesJVID, transactionHeader.Id, loan, currency.Id);
                ledgerEntrieToBeAdded.Add(tenantTransactionCredit.TenantLedgerEntry);
                tenantAccountsToBeUpdated.Add(tenantTransactionCredit.TenantAccount);

                await _unitOfWork.GetRepository<LedgerEntry>().AddBulkAsync(ledgerEntrieToBeAdded);
                await _unitOfWork.GetRepository<ClientAccount>().UpdateBulkAsync(clientAccountsToBeUpdated);
                await _unitOfWork.GetRepository<TenantAccount>().UpdateBulkAsync(tenantAccountsToBeUpdated);
                await _unitOfWork.SaveAsync();


                transactionHeader.TotalAmount += totalPenaltiesFlatAmount;
                await _unitOfWork.GetRepository<TransactionHeader>().UpdateAsync(transactionHeader);

                TransactionLine transactionLine = new TransactionLine();
                transactionLine.TransactionHeaderId = transactionHeader.Id;
                transactionLine.ItemPrice = totalPenaltiesFlatAmount;
                transactionLine.ItemQuantity = 1;
                transactionLine.ItemTotalPrice = totalPenaltiesFlatAmount;
                transactionLine.ItemName = "PENALTY PAYABLE";
                transactionLine.ItemSource = "Billing.Fee";
                transactionLine.ItemSourceId = loan.Id;

                await _unitOfWork.GetRepository<TransactionLine>().AddAsync(transactionLine);
                await _unitOfWork.SaveAsync();


                //update daily loan summary table
                //await DailyLoanSummaryUpdate(new LoanSummaryCalculationDto()
                //{
                //    Penalty = totalPenaltiesFlatAmount
                //}, LoanDailySummaryOperation.Penalty);


                await _journalQueue.Produce(new JournalItem<LoanSummaryCalculationDto, LoanDailySummaryOperation>()
                {
                    Values = new LoanSummaryCalculationDto()
                    {
                        Penalty = totalPenaltiesFlatAmount
                    },
                    Operation = LoanDailySummaryOperation.Penalty
                });



                return Success<ChargePenaltyResponse>(message: "Penalty successfully charged and recorded.");
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<ChargePenaltyResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<UpdateLitigationResponse>> InitiateLitigation(UpdateLitigationRequest request)
        {
            try
            {
                var msisdnValidationResult = ValidateMSISDN<UpdateLitigationResponse>(request.MSISDN);
                if (msisdnValidationResult != null)
                {
                    return msisdnValidationResult;
                }
                var underLitigationAccountStatus = (await _accountStatusRepository.GetAsync(s => s.Tag == "UNDER_LITIGATION")).FirstOrDefault();
                if (underLitigationAccountStatus == null)
                {
                    return Failure<UpdateLitigationResponse>(message: "Could not find UNDER_LITIGATION account status.");
                }
                var client = (await _unitOfWork.ClientRepository.GetAsync(c => c.Contact != null && c.Contact.Count > 0 && c.Contact.First().MobileNumber == request.MSISDN, null, "Contact")).FirstOrDefault();
                if (client == null)
                {
                    //return Failure<UpdateLitigationResponse>(message: "Please make sure to enter a valid client record guid.");
                    return Failure<UpdateLitigationResponse>(message: "MSISDN not found.");
                }
                var clientAccounts = (await _clientAccountRepository.GetAsync(ca => ca.ClientId == client.Id && ca.AccountStatus!.Tag == "ACTIVE", null, "AccountType")).ToList();
                if (clientAccounts.Count == 0)
                {
                    return Failure<UpdateLitigationResponse>(message: "There are no active accounts for the provided client.");
                }
                foreach (var item in clientAccounts)
                {
                    item.AccountStatusId = underLitigationAccountStatus.Id;
                }

                var transactionHeaders = await _transactionHeaderRepository.GetAsync(th => th.ClientId == client.Id && th.Status!.Tag == TransactionHeaderStatusEnum.Inprogress.GetTag(), null, "Status");
                if (transactionHeaders.Count() > 1)
                {
                    return Failure<UpdateLitigationResponse>(message: "Multiple transaction headers are open and still in progress.");
                }
                var transactionHeader = transactionHeaders.FirstOrDefault();
                if (transactionHeader == null)
                {
                    return Failure<UpdateLitigationResponse>(message: _transactionHeaderNotFoundMessage);
                }

                var litigatedStatus = await _unitOfWork.CriteriaRepository.GetCriteriaByTag(TransactionHeaderStatusEnum.Litigated.GetTag(), CriteriaCategoryEnum.TransactionStatus);
                if (litigatedStatus == null)
                {
                    return Failure<UpdateLitigationResponse>(message: "Could not find 'LITIGATED' Status.");
                }
                transactionHeader.Status = null;
                transactionHeader.StatusId = litigatedStatus.Id;
                transactionHeader.TransactionDate = DateTime.UtcNow;
                await _unitOfWork.GetRepository<TransactionHeader>().UpdateAsync(transactionHeader);
                await _unitOfWork.GetRepository<ClientAccount>().UpdateBulkAsync(clientAccounts);
                await _unitOfWork.SaveAsync();

                var today = DateTime.Today;
                var tomorrow = today.AddDays(1);

                var checkExist = (await _unitOfWork
                    .GetRepository<LoanDailySummary>()
                    .GetAsync(x => x.Date >= today && x.Date < tomorrow)).FirstOrDefault();

                LoanDailySummary? todaysLoanSummary;

                if (checkExist == null)
                {
                    var lastSummary = (await _unitOfWork
                        .GetRepository<LoanDailySummary>()
                        .GetAsync(x => x.Date < today, orderBy: q => q.OrderByDescending(s => s.Date)))
                        .FirstOrDefault();

                    todaysLoanSummary = new LoanDailySummary()
                    {
                        Day = today.Day,
                        Month = today.Month,
                        Year = today.Year,
                        Date = today,
                        TotalLendingAmount = lastSummary?.TotalLendingAmount ?? 0,
                        TotalNumberOfLoans = lastSummary?.TotalNumberOfLoans ?? 0,
                        TotalInterestAmount = lastSummary?.TotalInterestAmount ?? 0,
                        TotalPenaltyAmount = lastSummary?.TotalPenaltyAmount ?? 0,
                        TotalFeeAmount = lastSummary?.TotalFeeAmount ?? 0,
                        TotalExpectedRecoveryAmount = lastSummary?.TotalExpectedRecoveryAmount ?? 0,
                        TotalLendingCollected = lastSummary?.TotalLendingCollected ?? 0,
                        TotalInterestCollected = lastSummary?.TotalInterestCollected ?? 0,
                        TotalFeeCollected = lastSummary?.TotalFeeCollected ?? 0,
                        TotalPenaltyCollected = lastSummary?.TotalPenaltyCollected ?? 0,
                        TotalRecoveryAmount = lastSummary?.TotalRecoveryAmount ?? 0,
                        TotalLitigatedAccounts = lastSummary?.TotalLitigatedAccounts ?? 0,
                    };

                    await _unitOfWork.GetRepository<LoanDailySummary>().AddAsync(todaysLoanSummary);
                    await _unitOfWork.SaveAsync();
                }
                else
                {
                    todaysLoanSummary = checkExist;
                }

                todaysLoanSummary.DailyLitigatedAccounts += 1;
                todaysLoanSummary.TotalLitigatedAccounts += 1;

                await _unitOfWork.GetRepository<LoanDailySummary>().UpdateAsync(todaysLoanSummary);
                await _unitOfWork.SaveAsync();

                return Success<UpdateLitigationResponse>(message: "All active client accounts have been successfully marked as under litigation.");

            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<UpdateLitigationResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<UpdateLitigationResponse>> RemoveLitigation(UpdateLitigationRequest request)
        {
            try
            {
                var msisdnValidationResult = ValidateMSISDN<UpdateLitigationResponse>(request.MSISDN);
                if (msisdnValidationResult != null)
                {
                    return msisdnValidationResult;
                }

                var closedLitigationAccountStatus = (await _accountStatusRepository.GetAsync(s => s.Tag == "CLOSED_LITIGATION")).FirstOrDefault();
                if (closedLitigationAccountStatus == null)
                {
                    return Failure<UpdateLitigationResponse>(message: "Could not find CLOSED LITIGATION account status.");
                }
                var activeAccountStatus = (await _accountStatusRepository.GetAsync(s => s.Tag == "ACTIVE")).FirstOrDefault();
                if (activeAccountStatus == null)
                {
                    return Failure<UpdateLitigationResponse>(message: "Could not find ACTIVE account status.");
                }
                var closedAccountStatus = (await _accountStatusRepository.GetAsync(s => s.Tag == "CLOSED")).FirstOrDefault();
                if (closedAccountStatus == null)
                {
                    return Failure<UpdateLitigationResponse>(message: "Could not find CLOSED account status.");
                }
                var client = (await _unitOfWork.ClientRepository.GetAsync(c => c.Contact != null && c.Contact.Count > 0 && c.Contact.First().MobileNumber == request.MSISDN, null, "Contact")).FirstOrDefault();
                if (client == null)
                {
                    //return Failure<UpdateLitigationResponse>(message: "Please make sure to enter a valid client record guid.");
                    return Failure<UpdateLitigationResponse>(message: "MSISDN not found.");
                }

                var clientAccounts = (await _clientAccountRepository.GetAsync(
                    filter: ca => ca.ClientId == client.Id
                                  && (ca.AccountStatus!.Tag == "CLOSED_LITIGATION"
                                      || ca.AccountStatus!.Tag == "UNDER_LITIGATION"),
                    orderBy: null)).ToList();

                if (clientAccounts.Count == 0)
                {
                    return Failure<UpdateLitigationResponse>(message: "There are no litigated accounts for the provided client.");
                }

                foreach (var item in clientAccounts)
                {
                    item.AccountStatusId = item.AccountStatusId == closedLitigationAccountStatus.Id ? closedAccountStatus.Id : activeAccountStatus.Id;
                    item.AccountStatus = null;
                }

                await _unitOfWork.GetRepository<ClientAccount>().UpdateBulkAsync(clientAccounts);

                var transactionHeaders = (await _transactionHeaderRepository.GetAsync(
                    filter: th => th.ClientId == client.Id
                                  && th.Status!.Tag == TransactionHeaderStatusEnum.Litigated.GetTag(),
                    orderBy: null,
                    include: "Status")).ToList();
                if (transactionHeaders.Count > 1)
                {
                    return Failure<UpdateLitigationResponse>(message: "Multiple transaction headers are open and litigated.");
                }
                var transactionHeader = transactionHeaders.FirstOrDefault();
                if (transactionHeader != null)
                {
                    var inProgressStatus = await _unitOfWork.CriteriaRepository.GetCriteriaByTag(TransactionHeaderStatusEnum.Inprogress.GetTag(), CriteriaCategoryEnum.TransactionStatus);
                    if (inProgressStatus == null)
                    {
                        return Failure<UpdateLitigationResponse>(message: "Could not find 'In Progress' Status.");
                    }

                    transactionHeader.Status = null;
                    transactionHeader.StatusId = inProgressStatus.Id;
                    transactionHeader.TransactionDate = DateTime.UtcNow;
                    await _unitOfWork.GetRepository<TransactionHeader>().UpdateAsync(transactionHeader);
                }



                await _unitOfWork.SaveAsync();

                var today = DateTime.Today;
                var tomorrow = today.AddDays(1);

                var checkExist = (await _unitOfWork
                    .GetRepository<LoanDailySummary>()
                    .GetAsync(x => x.Date >= today && x.Date < tomorrow)).FirstOrDefault();

                if(checkExist != null)
                {
                    if(checkExist.TotalLitigatedAccounts > 1)
                    {
                        checkExist.TotalLitigatedAccounts -= 1;

                        await _unitOfWork.GetRepository<LoanDailySummary>().UpdateAsync(checkExist);
                        await _unitOfWork.SaveAsync();
                    }
                }


                return Success<UpdateLitigationResponse>(message: "All litigated client accounts have been successfully revoked.");

            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<UpdateLitigationResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<CloseLoanResponse>> CloseLoan(CloseLoanRequest request)
        {
            try
            {
                var msisdnValidationResult = ValidateMSISDN<CloseLoanResponse>(request.MSISDN);
                if (msisdnValidationResult != null)
                {
                    return msisdnValidationResult;
                }
                var activeAccountStatus = (await _accountStatusRepository.GetAsync(s => s.Tag == "ACTIVE")).FirstOrDefault();
                if (activeAccountStatus == null)
                {
                    return Failure<CloseLoanResponse>(message: "Could not find ACTIVE account status.");
                }
                var closedAccountStatus = (await _accountStatusRepository.GetAsync(s => s.Tag == "CLOSED")).FirstOrDefault();
                if (closedAccountStatus == null)
                {
                    return Failure<CloseLoanResponse>(message: "Could not find CLOSED account status.");
                }
                var closedLitigationAccountStatus = (await _accountStatusRepository.GetAsync(s => s.Tag == "CLOSED_LITIGATION")).FirstOrDefault();
                if (closedLitigationAccountStatus == null)
                {
                    return Failure<CloseLoanResponse>(message: "Could not find CLOSED LITIGATION account status.");
                }
                var client = (await _unitOfWork.ClientRepository.GetAsync(c => c.Contact != null && c.Contact.Count > 0 && c.Contact.First().MobileNumber == request.MSISDN, null, "Contact")).FirstOrDefault();
                if (client == null)
                {
                    return Failure<CloseLoanResponse>(message: "MSISDN not found.");
                }
                if (request.ClientAccounts == null)
                {
                    request.ClientAccounts = (await _clientAccountRepository.GetAsync(
                        filter: ca => ca.ClientId == client.Id
                                      && (ca.AccountStatus!.Tag == "ACTIVE"
                                          || ca.AccountStatus!.Tag == "UNDER_LITIGATION"),
                        orderBy: null,
                        include: "AccountStatus")).ToList();
                }
                if (request.ClientAccounts.Count == 0)
                {
                    return Failure<CloseLoanResponse>(message: "There are no active accounts for the provided client.");
                }
                foreach (var item in request.ClientAccounts)
                {
                    item.AccountStatusId = item.AccountStatusId == activeAccountStatus.Id ? closedAccountStatus.Id : closedLitigationAccountStatus.Id;
                    item.AccountStatus = null;
                }

                await _unitOfWork.GetRepository<ClientAccount>().UpdateBulkAsync(request.ClientAccounts);

                var transactionHeader = (await _transactionHeaderRepository.GetAsync(
                    filter: th => th.ClientId == client.Id
                                  && (th.Status!.Tag == TransactionHeaderStatusEnum.Inprogress.GetTag()
                                      || th.Status!.Tag == TransactionHeaderStatusEnum.Litigated.GetTag()),
                    orderBy: null,
                    include: "Status")).FirstOrDefault();
                if (transactionHeader == null)
                {
                    return Failure<CloseLoanResponse>(message: _transactionHeaderNotFoundMessage);
                }

                var paidStatus = await _unitOfWork.CriteriaRepository.GetCriteriaByTag(TransactionHeaderStatusEnum.Paid.GetTag(), CriteriaCategoryEnum.TransactionStatus);
                if (paidStatus == null)
                {
                    return Failure<CloseLoanResponse>(message: "Could not find 'PAID' Status.");
                }

                transactionHeader.Status = null;
                transactionHeader.StatusId = paidStatus.Id;
                transactionHeader.TransactionDate = DateTime.UtcNow;
                await _unitOfWork.GetRepository<TransactionHeader>().UpdateAsync(transactionHeader);

                await _unitOfWork.SaveAsync();

                return Success<CloseLoanResponse>(message: "All active client accounts have been successfully marked closed.");

            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<CloseLoanResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<GetLoanRequestsResponse>> GetLoanRequests(string loanTag, GetLoanRequestsRequest request)
        {
            try
            {
                long? totalCount = 0;
                var requestsReport = await _unitOfWork.LoanRepository.GetRequestsReport(loanTag, request.GetPageIndex(), request.GetPageSize(), request.requestId, request.MSISDN, request.dateFrom != null ? request.dateFrom!.Value.ToDateTime() : null, request.dateTo != null ? request.dateTo!.Value.ToDateTime() : null);

                if (requestsReport.Count > 0)
                {
                    totalCount = requestsReport[0].TotalCount;
                }

                return Success(new GetLoanRequestsResponse() { requestReport = requestsReport, TotalRows = Convert.ToInt32(totalCount!.Value), PageIndex = request.GetPageIndex() });
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<GetLoanRequestsResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<GetLoanRequestsCountByStatusResponse>> GetLoanRequestsCountByStatus(string loanTag, GetLoanRequestsCountByStatusRequest request)
        {
            try
            {
                var count = await _unitOfWork.LoanRepository.GetLoanRequestsCountByStatus(loanTag, request.dateFrom != null ? request.dateFrom.Value.ToDateTime() : null, request.dateTo != null ? request.dateTo.Value.ToDateTime() : null, request.statusTags); ;

                return Success(new GetLoanRequestsCountByStatusResponse { Count = count });
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<GetLoanRequestsCountByStatusResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<GetTenantMonitoringByAccountTypeResponse>> GetTenantMonitoringByAccountType(string loanTag, GetTenantMonitoringByAccountTypeRequest request)
        {
            try
            {
                List<LedgerMonitoring> ledgerMonitoring = await _unitOfWork.LoanRepository.GetTenantMonitoringByAccountType(loanTag, request.dateFrom != null ? request.dateFrom.Value.ToDateTime() : null, request.dateTo != null ? request.dateTo.Value.ToDateTime() : null, request.accountTypeTag);

                return Success(new GetTenantMonitoringByAccountTypeResponse() { LedgerMonitoring = ledgerMonitoring });
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<GetTenantMonitoringByAccountTypeResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<GetLedgerAccountBalanceByTagsResponse>> GetLedgerAccountBalanceByTags(string loanTag, GetLedgerAccountBalanceByTagsRequest request)
        {
            try
            {
                decimal ledgerAccountBalance = await _unitOfWork.LoanRepository.GetLedgerAccountBalanceByTags(loanTag, request.dateFrom != null ? request.dateFrom.Value.ToDateTime() : null, request.dateTo != null ? request.dateTo.Value.ToDateTime() : null, request.accountTypeTags);

                return Success(new GetLedgerAccountBalanceByTagsResponse() { LedgerAccountBalance = ledgerAccountBalance });

            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<GetLedgerAccountBalanceByTagsResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<GetLedgerTenantAccountsReceivablesResponse>> GetLedgerTenantAccountsReceivables(string loanTag, GetLedgerTenantAccountsReceivablesRequest request)
        {
            try
            {
                decimal ledgerAccountBalance = await _unitOfWork.LoanRepository.GetLedgerAccountBalanceByTags(loanTag, request.dateFrom != null ? request.dateFrom.Value.ToDateTime() : null, request.dateTo != null ? request.dateTo.Value.ToDateTime() : null,
                   "LOAN_RECEIVABLE,FEE_RECEIVABLE,INTEREST_RECEIVABLE,PENALTY_RECEIVABLE");

                return Success(new GetLedgerTenantAccountsReceivablesResponse() { LedgerAccountBalance = ledgerAccountBalance });

            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<GetLedgerTenantAccountsReceivablesResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<GetLedgerTenantAccountsProfitCollectedResponse>> GetLedgerTenantAccountsProfitCollected(string loanTag, GetLedgerTenantAccountsProfitCollectedRequest request)
        {
            try
            {
                decimal ledgerAccountBalance = await _unitOfWork.LoanRepository.GetLedgerAccountBalanceByTags(loanTag, request.dateFrom != null ? request.dateFrom.Value.ToDateTime() : null, request.dateTo != null ? request.dateTo.Value.ToDateTime() : null,
                   "FEE_COLLECTED,INTEREST_COLLECTED,PENALTY_COLLECTED");

                return Success(new GetLedgerTenantAccountsProfitCollectedResponse() { LedgerAccountBalance = ledgerAccountBalance });
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<GetLedgerTenantAccountsProfitCollectedResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<GetLedgerLoanAmountCollectedResponse>> GetLedgerLoanAmountCollected(string loanTag, GetLedgerLoanAmountCollectedRequest request)
        {
            try
            {
                decimal ledgerLoanAmount = await _unitOfWork.LoanRepository.GetLedgerLoanAmountCollected(loanTag, request.dateFrom != null ? request.dateFrom.Value.ToDateTime() : null, request.dateTo != null ? request.dateTo.Value.ToDateTime() : null);

                return Success(new GetLedgerLoanAmountCollectedResponse() { LedgerLoanAmount = ledgerLoanAmount });

            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<GetLedgerLoanAmountCollectedResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<GetLoansTotalAmountPerClassResponse>> GetLoansTotalAmountPerClass(string loanTag, GetLoansTotalAmountPerClassRequest request)
        {
            try
            {
                List<LoansTotalAmountPerClass> loansTotalAmountPerClass = await _unitOfWork.LoanRepository.GetLoansTotalAmountPerClass(loanTag, request.DateFrom != null ? request.DateFrom.Value.ToDateTime() : null, request.DateTo != null ? request.DateTo.Value.ToDateTime() : null, request.ClassId);
                return Success(new GetLoansTotalAmountPerClassResponse() { LoansTotalAmountPerClass = loansTotalAmountPerClass });
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<GetLoansTotalAmountPerClassResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<GetLoansRecoveryRatePerClassResponse>> GetLoansRecoveryRatePerClass(string loanTag, GetLoansRecoveryRatePerClassRequest request)
        {
            try
            {
                List<LoansRecoveryRatePerClass> loansTotalAmountPerClass = await _unitOfWork.LoanRepository.GetLoansRecoveryRatePerClass(loanTag, request.DateFrom != null ? request.DateFrom.Value.ToDateTime() : null, request.DateTo != null ? request.DateTo.Value.ToDateTime() : null, request.ClassId);
                return Success(new GetLoansRecoveryRatePerClassResponse() { LoansTotalAmountPerClass = loansTotalAmountPerClass });
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<GetLoansRecoveryRatePerClassResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<GetBadDebtResponse>> GetBadDebt(string loanTag, GetBadDebtRequest request)
        {
            try
            {
                decimal badDebt = await _unitOfWork.LoanRepository.GetBadDebt(loanTag, request.DateFrom != null ? request.DateFrom.Value.ToDateTime() : null, request.DateTo != null ? request.DateTo.Value.ToDateTime() : null);
                return Success(new GetBadDebtResponse() { UncollectedAmount = badDebt });
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<GetBadDebtResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<GetLedgerStatusByAccountTypeTagResponse>> GetLedgerStatusByAccountTypeTag(string loanTag, GetLedgerStatusByAccountTypeTagRequest request)
        {
            try
            {
                LedgerStatusByAccountTypeTag ledgerStatus = await _unitOfWork.LoanRepository.GetLedgerStatusByAccountTypeTag(loanTag, request.AccountTypeTag, request.DateFrom != null ? request.DateFrom.Value.ToDateTime() : null, request.DateTo != null ? request.DateTo.Value.ToDateTime() : null);
                return Success(new GetLedgerStatusByAccountTypeTagResponse() { LedgerStatus = ledgerStatus });
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<GetLedgerStatusByAccountTypeTagResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<GetDistributedLoanAmountResponse>> GetDistributedLoanAmount(string loanTag, GetDistributedLoanAmountRequest request)
        {
            try
            {
                List<DistributedLoanAmount> distributedLoanAmount = await _unitOfWork.LoanRepository.GetDistributedLoanAmount(loanTag, request.GetPageIndex(), request.GetPageSize(), request.DateFrom != null ? request.DateFrom.Value.ToDateTime() : null, request.DateTo != null ? request.DateTo.Value.ToDateTime() : null);
                return Success(new GetDistributedLoanAmountResponse() { DistributedLoanAmount = distributedLoanAmount });
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<GetDistributedLoanAmountResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<GetCollectedAmountReportResponse>> GetCollectedAmountReport(string loanTag, GetCollectedAmountReportRequest request)
        {
            try
            {
                List<CollectedLoanAmount> collectedLoanAmount = await _unitOfWork.LoanRepository.GetCollectedLoanAmount(loanTag, request.GetPageIndex(), request.GetPageSize(), request.DateFrom != null ? request.DateFrom.Value.ToDateTime() : null, request.DateTo != null ? request.DateTo.Value.ToDateTime() : null);
                return Success(new GetCollectedAmountReportResponse() { CollectedLoanAmount = collectedLoanAmount });
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<GetCollectedAmountReportResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<GetTenantLentAmountResponse>> GetTenantLentAmount(string loanTag, GetTenantLentAmountRequest request)
        {
            try
            {
                decimal tenantLentAmount = await _unitOfWork.LoanRepository.GetTenantLentAmount(loanTag, request.dateFrom != null ? request.dateFrom.Value.ToDateTime() : null, request.dateTo != null ? request.dateTo.Value.ToDateTime() : null);

                return Success(new GetTenantLentAmountResponse() { TenantLentAmount = tenantLentAmount });

            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<GetTenantLentAmountResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<GetProfitReportResponse>> GetProfitReport(string loanTag, GetProfitReportRequest request)
        {
            try
            {
                ProfitReport profitReport = await _unitOfWork.LoanRepository.GetProfitReport(loanTag, request.dateFrom != null ? request.dateFrom.Value.ToDateTime() : null, request.dateTo != null ? request.dateTo.Value.ToDateTime() : null);

                return Success(new GetProfitReportResponse() { ProfitReport = profitReport });

            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<GetProfitReportResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<GetLoanConfigurationResponse>> GetLoanConfiguration(string loanTag, GetLoanConfigurationRequest request)
        {
            try
            {
                GetLoanConfigurationResponse retval = new GetLoanConfigurationResponse();
                var loan = (await _unitOfWork.ItemRepository.GetAsync(i => i.Tag == loanTag, null, "ItemInfo")).FirstOrDefault();
                if (loan == null)
                {
                    return Failure<GetLoanConfigurationResponse>(message: "Unable to proceed with getting loan configuration. Could not find the loan.");
                }

                retval.DailyLimit = loan.ItemInfo.DailyLimit;
                retval.MonthlyLimit = loan.ItemInfo.MonthlyLimit;
                retval.DailyMaxCount = loan.ItemInfo.DailyMaxCount;
                retval.MonthlyMaxCount = loan.ItemInfo.MonthlyMaxCount;

                return Success(retval);
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<GetLoanConfigurationResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<UpdateLoanConfigurationResponse>> UpdateLoanConfiguration(string loanTag, UpdateLoanConfigurationRequest request)
        {
            try
            {
                // Validate request values are non-negative
                if (request.DailyMaxCount < 0 || request.MonthlyMaxCount < 0 || request.DailyLimit < 0 || request.MonthlyLimit < 0)
                {
                    return BadRequest<UpdateLoanConfigurationResponse>(message: "DailyMaxCount, MonthlyMaxCount, DailyLimit, and MonthlyLimit must all be greater than or equal to zero.");
                }

                var loan = (await _unitOfWork.ItemRepository.GetAsync(i => i.Tag == loanTag, null, "ItemInfo")).FirstOrDefault();
                if (loan == null)
                {
                    return Failure<UpdateLoanConfigurationResponse>(message: "Unable to proceed with updating loan configuration. Could not find the loan.");
                }
                if (loan.ItemInfo != null)
                {
                    loan.ItemInfo.DailyLimit = request.DailyLimit;
                    loan.ItemInfo.MonthlyLimit = request.MonthlyLimit;
                    loan.ItemInfo.DailyMaxCount = request.DailyMaxCount;
                    loan.ItemInfo.MonthlyMaxCount = request.MonthlyMaxCount;

                    await _unitOfWork.GetRepository<ItemInfo>().UpdateAsync(loan.ItemInfo);
                    await _unitOfWork.SaveAsync();
                }
                else
                {
                    ItemInfo newLoanInfo = new ItemInfo();
                    newLoanInfo.ItemId = loan.Id;
                    newLoanInfo.DailyLimit = request.DailyLimit;
                    newLoanInfo.MonthlyLimit = request.MonthlyLimit;
                    newLoanInfo.DailyMaxCount = request.DailyMaxCount;
                    newLoanInfo.MonthlyMaxCount = request.MonthlyMaxCount;

                    await _unitOfWork.GetRepository<ItemInfo>().AddAsync(newLoanInfo);
                    await _unitOfWork.SaveAsync();
                }

                return Success<UpdateLoanConfigurationResponse>(message: "The loan configuration was updated successfully.");
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<UpdateLoanConfigurationResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<GetSegmentsResponse>> GetSegments(string loanTag, GetSegmentsRequest request)
        {
            try
            {
                GetSegmentsResponse response = new GetSegmentsResponse();

                var query = _dbContext.Class.Where(c => !c.IsDeleted).OrderBy(c => c.MaxRange);

                var totalCount = await query.CountAsync();

                var pagedClasses = await query.Skip((request.GetPageIndex() - 1) * request.GetPageSize()).Take(request.GetPageSize()).ToListAsync();

                response.Segments = _mapper.Map<List<ClassDto>>(pagedClasses);
                response.TotalRows = totalCount;
                response.PageIndex = request.GetPageIndex();

                return Success(response);
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<GetSegmentsResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<UpdateSegmentResponse>> UpdateSegments(string loanTag, UpdateSegmentRequest request)
        {
            try
            {
                // Validate all MinRange and MaxRange values are >= 0 if not null
                bool hasInvalidRange = request.segments.Any(s => s.MinRange < 0 || s.MaxRange < 0 || s.MinRange > s.MaxRange);

                if (hasInvalidRange)
                {
                    return BadRequest<UpdateSegmentResponse>(message: "MinRange and MaxRange values must be greater than or equal to zero, and MinRange must not be greater than MaxRange.");
                }

                List<Class> classesToBeUpdated = new List<Class>();
                var recordGuids = request.segments.Where(s => s.RecordGuid != Guid.Empty).Select(s => s.RecordGuid).ToList();
                var classItems = await _unitOfWork.GetRepository<Class>().GetAsync(c => recordGuids.Contains(c.RecordGuid));

                foreach (var classItem in classItems)
                {
                    var segment = request.segments.FirstOrDefault(s => s.RecordGuid == classItem.RecordGuid);
                    if (segment == null)
                        continue;


                    classItem.IsActive = segment.Disable != null ? !segment.Disable.Value : classItem.IsActive;
                    classItem.MinRange = segment.MinRange != null ? segment.MinRange : classItem.MinRange;
                    classItem.MaxRange = segment.MaxRange != null ? segment.MaxRange : classItem.MaxRange;

                    classesToBeUpdated.Add(classItem);
                }

                await _unitOfWork.GetRepository<Class>().UpdateBulkAsync(classesToBeUpdated);
                await _unitOfWork.SaveAsync();

                return Success<UpdateSegmentResponse>(
                    message: "Segments were updated successfully." + (request.segments.Count() == classItems.Count() ? "" : $" {request.segments.Count() - classItems.Count()} item(s) failed.")
                );
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<UpdateSegmentResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<GetLoanResponse>> GetLoans(GetLoanRequest request)
        {
            try
            {
                GetLoanResponse response = new GetLoanResponse();

                var loan = await _unitOfWork.ItemRepository.GetWithCountAsync(null, null, "ItemInfo,Details", request.GetPageIndex(), request.GetPageSize());

                var loanDtos = loan.Results.Select(item =>
                {
                    var detail = item.Details.FirstOrDefault(d => d.LanguageId == request.LanguageId);

                    return new LoanDto
                    {
                        RecordGuid = item.RecordGuid,
                        InterestPercentage = item.InterestPercentage,
                        Tag = item.Tag,
                        Name = detail?.Name,
                        Description = detail?.Description
                    };
                }).ToList();

                response.Loan = loanDtos;
                response.TotalRows = loan.TotalCount;
                response.PageIndex = request.GetPageIndex();

                return Success(response);
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<GetLoanResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<UpdateLoanInterestRateResponse>> UpdateLoanInterestRate(UpdateLoanInterestRateRequest request)
        {
            try
            {
                if (request.InterestRatePrecentage < 0 || request.InterestRatePrecentage > 100)
                {
                    return BadRequest<UpdateLoanInterestRateResponse>(message: "Please make sure to enter a valid interest rate percentage.");
                }
                var loan = (await _unitOfWork.ItemRepository.GetAsync(i => i.RecordGuid == request.LoanRecordGuid)).FirstOrDefault();
                if (loan == null)
                {
                    return BadRequest<UpdateLoanInterestRateResponse>(message: "Please make sure to enter a valid loan record guid.");
                }

                loan.InterestPercentage = request.InterestRatePrecentage;

                await _unitOfWork.ItemRepository.UpdateAsync(loan);
                await _unitOfWork.SaveAsync();

                return Success<UpdateLoanInterestRateResponse>(message: "Loan Interest Percentage was updated successfully.");
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<UpdateLoanInterestRateResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<GetDefaultLoanResponse>> GetDefaultLoan(GetDefaultLoanRequest request)
        {
            try
            {
                GetDefaultLoanResponse retval = new GetDefaultLoanResponse();
                string defaultLoanTag = await _globalConfigurationRepository.GetValueByKeyAsync("MTN_CAMEROON_MAIN_LOAN_TAG") ?? throw new Exception(message: "MTN_CAMEROON_MAIN_LOAN_TAG does not exist in the database.");
                retval.DefaultLoanTag = defaultLoanTag;

                return Success(retval);

            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<GetDefaultLoanResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<TransferTenantAccountsResponse>> TransferTenantAccounts(TransferTenantAccountsRequest request)
        {
            try
            {
                if (request.Amount <= 0)
                {
                    return BadRequest<TransferTenantAccountsResponse>(message: "Please make sure to enter a positive amount.");
                }
                var currency = await _currencyService.GetDefaultCurrency();
                if (currency == null)
                {
                    return Failure<TransferTenantAccountsResponse>(message: "Could not find the default currency.");
                }
                string jvid = await GenerateJvId(0);
                List<TenantAccount> tenantAccountsToBeUpdated = new List<TenantAccount>();
                List<LedgerEntry> ledgerEntriesToBeAdded = new List<LedgerEntry>();
                var sourceTenantAccount = (await _unitOfWork.GetRepository<TenantAccount>().GetAsync(ta => ta.RecordGuid == request.SourceAccountGuid, null, "AccountType")).FirstOrDefault();
                var destinationTenantAccount = (await _unitOfWork.GetRepository<TenantAccount>().GetAsync(ta => ta.RecordGuid == request.DestinationAccountGuid, null, "AccountType")).FirstOrDefault();

                if (sourceTenantAccount == null || destinationTenantAccount == null)
                {
                    return BadRequest<TransferTenantAccountsResponse>(message: "Please make sure to enter a valid source and destination tenant accounts.");
                }

                if (destinationTenantAccount.AccountType == null || destinationTenantAccount.AccountType.Tag != "CASH")
                {
                    return BadRequest<TransferTenantAccountsResponse>(message: "Invalid destination account: only tenant accounts of type 'CASH' are allowed as destination.");
                }

                List<string> accountTypes = ["INTEREST_COLLECTED", "PENALTY_COLLECTED", "FEE_COLLECTED"];

                if (sourceTenantAccount.AccountType == null ||
                    !accountTypes.Contains(sourceTenantAccount.AccountType.Tag))
                {
                    return BadRequest<TransferTenantAccountsResponse>(message: "Invalid source account: only tenant accounts of type 'INTEREST_COLLECTED', 'PENALTY_COLLECTED', or 'FEE_COLLECTED' are allowed as source.");
                }

                if (sourceTenantAccount.CurrentBalance < request.Amount)
                {
                    return BadRequest<TransferTenantAccountsResponse>(message: "Source account balance is lower than the requested amount.");
                }

                sourceTenantAccount.PreviousBalance = sourceTenantAccount.CurrentBalance;
                sourceTenantAccount.CurrentBalance = sourceTenantAccount.CurrentBalance - request.Amount;
                sourceTenantAccount.Description = $"{request.Amount} TRANSFERRED TO ACCOUNT {destinationTenantAccount.AccountNumber}.";
                tenantAccountsToBeUpdated.Add(sourceTenantAccount);

                LedgerEntry SourceAccountledgerEntry = new LedgerEntry();
                SourceAccountledgerEntry.Credit = (double)request.Amount;
                SourceAccountledgerEntry.Debit = 0;
                SourceAccountledgerEntry.Description = $"{request.Amount} TRANSFERRED TO ACCOUNT {destinationTenantAccount.AccountNumber}.";
                SourceAccountledgerEntry.TransactionType = "credit";
                SourceAccountledgerEntry.TenantAccountId = sourceTenantAccount.Id;
                SourceAccountledgerEntry.CurrencyId = currency.Id;
                SourceAccountledgerEntry.JvId = jvid;

                ledgerEntriesToBeAdded.Add(SourceAccountledgerEntry);


                destinationTenantAccount.PreviousBalance = destinationTenantAccount.CurrentBalance;
                destinationTenantAccount.CurrentBalance = destinationTenantAccount.CurrentBalance + request.Amount;
                sourceTenantAccount.Description = $"{request.Amount} TRANSFERRED FROM ACCOUNT {sourceTenantAccount.AccountNumber}.";
                tenantAccountsToBeUpdated.Add(destinationTenantAccount);

                LedgerEntry DestinationAccountledgerEntry = new LedgerEntry();
                DestinationAccountledgerEntry.Credit = 0;
                DestinationAccountledgerEntry.Debit = (double)request.Amount;
                DestinationAccountledgerEntry.Description = $"{request.Amount} TRANSFERRED FROM ACCOUNT {sourceTenantAccount.AccountNumber}.";
                DestinationAccountledgerEntry.TransactionType = "debit";
                DestinationAccountledgerEntry.TenantAccountId = destinationTenantAccount.Id;
                DestinationAccountledgerEntry.CurrencyId = currency.Id;
                DestinationAccountledgerEntry.JvId = jvid;

                ledgerEntriesToBeAdded.Add(DestinationAccountledgerEntry);

                await _unitOfWork.GetRepository<TenantAccount>().UpdateBulkAsync(tenantAccountsToBeUpdated);
                await _unitOfWork.GetRepository<LedgerEntry>().AddBulkAsync(ledgerEntriesToBeAdded);
                await _unitOfWork.SaveAsync();

                return Success<TransferTenantAccountsResponse>(message: $"Successfully transferred {request.Amount} from tenant account {sourceTenantAccount.AccountNumber} to {destinationTenantAccount.AccountNumber}.");
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<TransferTenantAccountsResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<TransferClientAccountsResponse>> TransferClientAccounts(TransferClientAccountsRequest request)
        {
            try
            {
                if (request.Amount <= 0)
                {
                    return BadRequest<TransferClientAccountsResponse>(message: "Please make sure to enter a positive amount.");
                }
                var currency = await _currencyService.GetDefaultCurrency();
                if (currency == null)
                {
                    return Failure<TransferClientAccountsResponse>(message: "Could not find the default currency.");
                }
                string jvid = await GenerateJvId(0);
                List<ClientAccount> clientAccountsToBeUpdated = new List<ClientAccount>();
                List<LedgerEntry> ledgerEntriesToBeAdded = new List<LedgerEntry>();
                var sourceClientAccount = (await _unitOfWork.GetRepository<ClientAccount>().GetAsync(ta => ta.RecordGuid == request.SourceAccountGuid, null)).FirstOrDefault();
                var destinationClientAccount = (await _unitOfWork.GetRepository<ClientAccount>().GetAsync(ta => ta.RecordGuid == request.DestinationAccountGuid, null)).FirstOrDefault();

                if (sourceClientAccount == null || destinationClientAccount == null)
                {
                    return BadRequest<TransferClientAccountsResponse>(message: "Please make sure to enter a valid source and destination client accounts.");
                }
                sourceClientAccount.PreviousBalance = sourceClientAccount.CurrentBalance;
                sourceClientAccount.CurrentBalance = sourceClientAccount.CurrentBalance - (double)request.Amount;
                sourceClientAccount.Description = $"{request.Amount} TRANSFERRED TO ACCOUNT {destinationClientAccount.AccountNumber}.";
                clientAccountsToBeUpdated.Add(sourceClientAccount);

                LedgerEntry SourceAccountledgerEntry = new LedgerEntry();
                SourceAccountledgerEntry.Credit = (double)request.Amount;
                SourceAccountledgerEntry.Debit = 0;
                SourceAccountledgerEntry.Description = $"{request.Amount} TRANSFERRED TO ACCOUNT {destinationClientAccount.AccountNumber}.";
                SourceAccountledgerEntry.TransactionType = "credit";
                SourceAccountledgerEntry.ClientAccountId = sourceClientAccount.Id;
                SourceAccountledgerEntry.CurrencyId = currency.Id;
                SourceAccountledgerEntry.JvId = jvid;

                ledgerEntriesToBeAdded.Add(SourceAccountledgerEntry);


                destinationClientAccount.PreviousBalance = destinationClientAccount.CurrentBalance;
                destinationClientAccount.CurrentBalance = destinationClientAccount.CurrentBalance + (double)request.Amount;
                sourceClientAccount.Description = $"{request.Amount} TRANSFERRED FROM ACCOUNT {sourceClientAccount.AccountNumber}.";
                clientAccountsToBeUpdated.Add(destinationClientAccount);

                LedgerEntry DestinationAccountledgerEntry = new LedgerEntry();
                DestinationAccountledgerEntry.Credit = 0;
                DestinationAccountledgerEntry.Debit = (double)request.Amount;
                DestinationAccountledgerEntry.Description = $"{request.Amount} TRANSFERRED FROM ACCOUNT {sourceClientAccount.AccountNumber}.";
                DestinationAccountledgerEntry.TransactionType = "debit";
                DestinationAccountledgerEntry.ClientAccountId = destinationClientAccount.Id;
                DestinationAccountledgerEntry.CurrencyId = currency.Id;
                DestinationAccountledgerEntry.JvId = jvid;

                ledgerEntriesToBeAdded.Add(DestinationAccountledgerEntry);

                await _unitOfWork.GetRepository<ClientAccount>().UpdateBulkAsync(clientAccountsToBeUpdated);
                await _unitOfWork.GetRepository<LedgerEntry>().AddBulkAsync(ledgerEntriesToBeAdded);
                await _unitOfWork.SaveAsync();

                return Success<TransferClientAccountsResponse>(message: $"Successfully transferred {request.Amount} from client account {sourceClientAccount.AccountNumber} to {destinationClientAccount.AccountNumber}.");
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<TransferClientAccountsResponse>(message: ex.Message + _detailsError + ex.InnerException);
            }
        }
        public async Task<ApiResponse<GetLoanDailySummaryResponse>> GetLoanDailySummary(GetLoanDailySummaryRequest request)
        {
            try
            {
                Expression<Func<LoanDailySummary, bool>> filter = x => true;

                if (request.FromDate.HasValue)
                    filter = filter.And(x => x.Date >= request.FromDate.Value.ToDateTime());

                if (request.ToDate.HasValue)
                    filter = filter.And(x => x.Date <= request.ToDate.Value.ToDateTime());

                Func<IQueryable<LoanDailySummary>, IOrderedQueryable<LoanDailySummary>>? orderBy = null;

                if (!string.IsNullOrEmpty(request.SortTag))
                {
                    // Validate the tag
                    var validTag = Enum.GetValues(typeof(LoanDailySummaryOrderEnum))
                        .Cast<LoanDailySummaryOrderEnum>()
                        .FirstOrDefault(e => string.Equals(e.GetTag(), request.SortTag, StringComparison.OrdinalIgnoreCase));

                    if (!Enum.IsDefined(typeof(LoanDailySummaryOrderEnum), validTag))
                        return BadRequest<GetLoanDailySummaryResponse>(message: $"Invalid SortTag: {request.SortTag}");

                    bool ascending = request.SortDirection?.ToLower() == "asc";

                    orderBy = query =>
                    {
                        return validTag switch
                        {
                            LoanDailySummaryOrderEnum.Date =>
                                ascending ? query.OrderBy(x => x.Date) : query.OrderByDescending(x => x.Date),

                            LoanDailySummaryOrderEnum.TotalLendingAmount =>
                                ascending ? query.OrderBy(x => x.TotalLendingAmount) : query.OrderByDescending(x => x.TotalLendingAmount),

                            LoanDailySummaryOrderEnum.NumberOfLoans =>
                                ascending ? query.OrderBy(x => x.DailyNumberOfLoans) : query.OrderByDescending(x => x.DailyNumberOfLoans),

                            _ => query.OrderBy(x => x.Date)
                        };
                    };
                }

                var loanSummaries = await _unitOfWork
                    .GetRepository<LoanDailySummary>()
                    .GetWithCountAsync(filter: filter, orderBy: orderBy, pageIndex: request.GetPageIndex(), pageSize: request.GetPageSize());

                var dtoList = loanSummaries.Results.Select(x => new DailyLoanSummaryDto
                {
                    Date = x.Date,
                    TotalLendingAmount = x.TotalLendingAmount,
                    AverageLendingAmount = x.TotalLendingAmount / x.DailyNumberOfLoans,
                    TotalLoans = x.DailyNumberOfLoans
                }).ToList();

                var response = new GetLoanDailySummaryResponse
                {
                    PageIndex = request.GetPageIndex(),
                    TotalRows = loanSummaries.TotalCount,
                    Data = dtoList
                };

                return Success(response, message: "Data retrieved successfully");
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<GetLoanDailySummaryResponse>(
                    message: ex.Message + _detailsError + ex.InnerException
                );
            }
        }
        public async Task<ApiResponse<GetLoanSummaryReportResponse>> GetLoanSummaryReport(GetLoanDailySummaryRequest request)
        {
            try
            {
                Expression<Func<LoanDailySummary, bool>> filter = x => true;

                if (request.FromDate.HasValue)
                    filter = filter.And(x => x.Date >= request.FromDate.Value.ToDateTime());

                if (request.ToDate.HasValue)
                    filter = filter.And(x => x.Date <= request.ToDate.Value.ToDateTime());
                
                var currency = await _currencyService.GetDefaultCurrency();
                if (currency == null)
                {
                    return Failure<GetLoanSummaryReportResponse>(message: "Could not find the default currency.");
                }

                PeriodEnum? validPeriod = null;
                if (!string.IsNullOrEmpty(request.Period))
                {
                    validPeriod = Enum.GetValues(typeof(PeriodEnum))
                        .Cast<PeriodEnum>()
                        .FirstOrDefault(e => string.Equals(e.GetTag(), request.Period, StringComparison.OrdinalIgnoreCase));

                    if (!Enum.IsDefined(typeof(PeriodEnum), validPeriod))
                        return BadRequest<GetLoanSummaryReportResponse>(message: $"Invalid Period: {request.Period}");
                }
                Func<IQueryable<LoanDailySummary>, IOrderedQueryable<LoanDailySummary>>? orderBy = null;

                if (!string.IsNullOrEmpty(request.SortTag))
                {
                    var validTag = Enum.GetValues(typeof(LoanDailySummaryOrderEnum))
                        .Cast<LoanDailySummaryOrderEnum>()
                        .FirstOrDefault(e => string.Equals(e.GetTag(), request.SortTag, StringComparison.OrdinalIgnoreCase));

                    if (!Enum.IsDefined(typeof(LoanDailySummaryOrderEnum), validTag))
                        return BadRequest<GetLoanSummaryReportResponse>(message: $"Invalid SortTag: {request.SortTag}");

                    bool ascending = request.SortDirection?.ToLower() == "asc";

                    orderBy = query =>
                    {
                        return validTag switch
                        {
                            LoanDailySummaryOrderEnum.Date =>
                                ascending ? query.OrderBy(x => x.Date) : query.OrderByDescending(x => x.Date),

                            LoanDailySummaryOrderEnum.TotalLendingAmount =>
                                ascending ? query.OrderBy(x => x.TotalLendingAmount) : query.OrderByDescending(x => x.TotalLendingAmount),

                            LoanDailySummaryOrderEnum.NumberOfLoans =>
                                ascending ? query.OrderBy(x => x.DailyNumberOfLoans) : query.OrderByDescending(x => x.DailyNumberOfLoans),

                            _ => query.OrderBy(x => x.Date)
                        };
                    };
                }
                var loanSummaries = await _unitOfWork
                    .GetRepository<LoanDailySummary>()
                    .GetAsync(filter: filter, orderBy: orderBy);


                IEnumerable<LoanSummaryReportDto> grouped = null!;

                if (validPeriod.HasValue)
                {
                    grouped = validPeriod switch
                    {
                        PeriodEnum.Daily => loanSummaries
                            .GroupBy(x => x.Date.Date)
                            .Select(g => new LoanSummaryReportDto
                            {
                                Date = g.Key.ToShortDateString(),
                                TotalLendingAmount = g.Sum(x => x.TotalLendingAmount),
                                AverageLendingAmount = g.Sum(x => x.DailyNumberOfLoans) == 0
                                    ? 0
                                    : g.Sum(x => x.TotalLendingAmount) / g.Sum(x => x.DailyNumberOfLoans),
                                ExpectedRecoveryAmount = g.Sum(x => x.DailyExpectedRecoveryAmount),
                                RecoveryAmountAmount = g.Sum(x => x.DailyRecoveryAmount),
                                Profit = g.Sum(x => x.DailyRecoveryAmount) - g.Sum(x => x.TotalLendingAmount),
                                RecoveryPercentage = g.Sum(x => x.DailyExpectedRecoveryAmount) == 0
                                    ? 0
                                    : (g.Sum(x => x.DailyRecoveryAmount) / g.Sum(x => x.TotalLendingAmount)) * 100,
                                TotalLoans = g.Sum(x => x.DailyNumberOfLoans),
                            }),

                        PeriodEnum.Monthly => loanSummaries
                            .GroupBy(x => new { x.Date.Year, x.Date.Month })
                            .Select(g => new LoanSummaryReportDto
                            {
                                Date = new DateTime(g.Key.Year, g.Key.Month, 1).ToShortDateString(),
                                TotalLendingAmount = g.Sum(x => x.TotalLendingAmount),
                                AverageLendingAmount = g.Sum(x => x.DailyNumberOfLoans) == 0
                                    ? 0
                                    : g.Sum(x => x.TotalLendingAmount) / g.Sum(x => x.DailyNumberOfLoans),
                                ExpectedRecoveryAmount = g.Sum(x => x.DailyExpectedRecoveryAmount),
                                RecoveryAmountAmount = g.Sum(x => x.DailyRecoveryAmount),
                                Profit = g.Sum(x => x.DailyRecoveryAmount) - g.Sum(x => x.TotalLendingAmount),
                                RecoveryPercentage = g.Sum(x => x.DailyExpectedRecoveryAmount) == 0
                                    ? 0
                                    : (g.Sum(x => x.DailyRecoveryAmount) / g.Sum(x => x.TotalLendingAmount)) * 100,
                                TotalLoans = g.Sum(x => x.DailyNumberOfLoans),
                            }),

                        PeriodEnum.Yearly => loanSummaries
                            .GroupBy(x => x.Date.Year)
                            .Select(g => new LoanSummaryReportDto
                            {
                                Date = new DateTime(g.Key, 1, 1).ToShortDateString(),
                                TotalLendingAmount = g.Sum(x => x.TotalLendingAmount),
                                AverageLendingAmount = g.Sum(x => x.DailyNumberOfLoans) == 0
                                    ? 0
                                    : g.Sum(x => x.TotalLendingAmount) / g.Sum(x => x.DailyNumberOfLoans),
                                ExpectedRecoveryAmount = g.Sum(x => x.DailyExpectedRecoveryAmount),
                                RecoveryAmountAmount = g.Sum(x => x.DailyRecoveryAmount),
                                Profit = g.Sum(x => x.DailyRecoveryAmount) - g.Sum(x => x.TotalLendingAmount),
                                RecoveryPercentage = g.Sum(x => x.DailyExpectedRecoveryAmount) == 0
                                    ? 0
                                    : (g.Sum(x => x.DailyRecoveryAmount) / g.Sum(x => x.TotalLendingAmount)) * 100,
                                TotalLoans = g.Sum(x => x.DailyNumberOfLoans)
                            }),

                        _ => Enumerable.Empty<LoanSummaryReportDto>().AsQueryable()
                    };
                }
                else
                {
                    // fallback
                    grouped = loanSummaries.Select(x => new LoanSummaryReportDto
                    {
                        Date = x.Date.ToShortDateString(),
                        TotalLendingAmount = x.TotalLendingAmount,
                        AverageLendingAmount = x.DailyNumberOfLoans == 0 ? 0 : x.TotalLendingAmount / x.DailyNumberOfLoans,
                        ExpectedRecoveryAmount = x.DailyExpectedRecoveryAmount,
                        RecoveryAmountAmount = x.DailyRecoveryAmount,
                        Profit = x.DailyRecoveryAmount - x.TotalLendingAmount,
                        RecoveryPercentage = x.DailyExpectedRecoveryAmount == 0 ? 0 : (x.DailyRecoveryAmount / x.TotalLendingAmount) * 100,
                        TotalLoans = x.DailyNumberOfLoans,
                        Currency = new CurrencyDto()
                        {
                            Code = currency.Code,
                            DecimalPlaces = currency.DecimalPlaces,
                            Name = currency.Name,
                            Symbol = currency.Symbol,
                            RecordGuid = currency.RecordGuid
                        }
                    }).AsQueryable();
                }
                var response = new GetLoanSummaryReportResponse
                {
                    Data = grouped.ToList()
                };

                return Success(response, message: "Data retrieved successfully");
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<GetLoanSummaryReportResponse>(
                    message: ex.Message + _detailsError + ex.InnerException
                );
            }
        }
        public async Task<ApiResponse<GetLoanDailySummarySortTagsResponse>> GetLoanDailySummarySortTags(GetLoanDailySummarySortTagsRequest request)
        {
            try
            {
                var data = Enum.GetValues(typeof(LoanDailySummaryOrderEnum))
                    .Cast<LoanDailySummaryOrderEnum>()
                    .Select(e => new LoanDailySummarySortTagDto
                    {
                        Name = e.ToString(),
                        Value = e,
                        Tag = e.GetTag()
                    })
                    .ToList();

                var response = new GetLoanDailySummarySortTagsResponse
                {
                    Data = data
                };

                return Success(response, message: "Sort tags retrieved successfully");
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<GetLoanDailySummarySortTagsResponse>(
                    message: ex.Message + _detailsError + ex.InnerException
                );
            }
        }
        public async Task<ApiResponse<List<string>>> GetLoanSummaryReportPeriods()
        {
            try
            {
                var tags = Enum.GetValues(typeof(PeriodEnum))
                    .Cast<PeriodEnum>()                     
                    .Select(e => e.GetTag())                
                    .ToList();

                return Success(tags);
            }
            catch (Exception)
            {
                throw;
            }
        }

        #region Private Methods
        public async Task DailyLoanSummaryUpdate(LoanSummaryCalculationDto loanValues, LoanDailySummaryOperation operation)
        {
            try
            {
                var today = DateTime.Today;
                var tomorrow = today.AddDays(1);

                var checkExist = (await _unitOfWork
                    .GetRepository<LoanDailySummary>()
                    .GetAsync(x => x.Date >= today && x.Date < tomorrow)).FirstOrDefault();

                LoanDailySummary? todaysLoanSummary;

                if (checkExist == null)
                {
                    var lastSummary = (await _unitOfWork
                        .GetRepository<LoanDailySummary>()
                        .GetAsync(x => x.Date < today, orderBy: q => q.OrderByDescending(s => s.Date)))
                        .FirstOrDefault();

                    todaysLoanSummary = new LoanDailySummary()
                    {
                        Day = today.Day,
                        Month = today.Month,
                        Year = today.Year,
                        Date = today,
                        TotalLendingAmount = lastSummary?.TotalLendingAmount ?? 0,
                        TotalNumberOfLoans = lastSummary?.TotalNumberOfLoans ?? 0,
                        TotalInterestAmount = lastSummary?.TotalInterestAmount ?? 0,
                        TotalPenaltyAmount = lastSummary?.TotalPenaltyAmount ?? 0,
                        TotalFeeAmount = lastSummary?.TotalFeeAmount ?? 0,
                        TotalExpectedRecoveryAmount = lastSummary?.TotalExpectedRecoveryAmount ?? 0,
                        TotalLendingCollected = lastSummary?.TotalLendingCollected ?? 0,
                        TotalInterestCollected = lastSummary?.TotalInterestCollected ?? 0,
                        TotalFeeCollected = lastSummary?.TotalFeeCollected ?? 0,
                        TotalPenaltyCollected = lastSummary?.TotalPenaltyCollected ?? 0,
                        TotalRecoveryAmount = lastSummary?.TotalRecoveryAmount ?? 0,
                        TotalLitigatedAccounts = lastSummary?.TotalLitigatedAccounts ?? 0,
                    };

                    await _unitOfWork.GetRepository<LoanDailySummary>().AddAsync(todaysLoanSummary);
                    await _unitOfWork.SaveAsync();
                }
                else
                {
                    todaysLoanSummary = checkExist;
                }


                if (operation == LoanDailySummaryOperation.Apply)
                {
                    var updatedEntity = LoanDailySummaryHelper.LoanSummaryApplyCalculation(todaysLoanSummary, loanValues);
                    await _unitOfWork.GetRepository<LoanDailySummary>().UpdateAsync(todaysLoanSummary);
                    await _unitOfWork.SaveAsync();
                    return;
                }

                if (operation == LoanDailySummaryOperation.Collected)
                {
                    var updatedEntity = LoanDailySummaryHelper.LoanSummaryApplyCalculation(todaysLoanSummary, loanValues);
                    await _unitOfWork.GetRepository<LoanDailySummary>().UpdateAsync(todaysLoanSummary);
                    await _unitOfWork.SaveAsync();
                    return;
                }

                if (operation == LoanDailySummaryOperation.Penalty)
                {
                    var updatedEntity = LoanDailySummaryHelper.LoanSummaryApplyCalculation(todaysLoanSummary, loanValues);
                    await _unitOfWork.GetRepository<LoanDailySummary>().UpdateAsync(todaysLoanSummary);
                    await _unitOfWork.SaveAsync();
                    return;
                }
                return;
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
            }
        }
        private async Task<ScoreResponse> GetMSISDNFinalScore(string msisdn, float averageDays, decimal totalAmount, long totalLoans)
        {
            // Fetch MSISDN historical data
            LoanMSISDNHistoryData historyData = await GetLoanMSISDNHistoryData(msisdn);

            // Merge with historical average 
            //averageDays = (averageDays + (float)historyData.AvgDayToRepay) / 2;
            averageDays = ((float)(historyData.AvgDayToRepay * historyData.TotalLoans) + averageDays * totalLoans) / (historyData.TotalLoans + totalLoans);

            // Total loan amount including history
            float totalLoanAmount = (float)totalAmount + (float)historyData.TotalLoanAmount;

            // Total loans including history
            totalLoans += historyData.TotalLoans;

            // Call scoring logic
            ScoreResponse score = GetClientScore(averageDays, totalLoans, totalLoanAmount);

            return score;
        }
        private ApiResponse<T>? ValidateMSISDN<T>(string msisdn)
        {
            if (string.IsNullOrEmpty(msisdn) || !isValidMSISDN(msisdn))
            {
                return BadRequest<T>(message: _MSISDNInvalidMessage);
            }

            return null;
        }
        private async Task<LoanMSISDNHistoryData> GetLoanMSISDNHistoryData(string msisdn)
        {
            msisdn = GetMd5Hash(msisdn);
            var loanMSISDNHistoryData = await _unitOfWork.LoanRepository.GetLoanMSISDNHistoryData(msisdn);
            return loanMSISDNHistoryData;
        }
        private ScoreResponse GetClientScore(float LendingRecency, float LendingFrequency, float LendingMonetary)
        {

            string[] Categories = { "Platinum+", "Platinum", "Gold", "Silver", "Bronze", "Basics" };

            using var session = new InferenceSession("AIModels/Scoring/lending_model_scoring_prod_v2.onnx");

            var tensor = new DenseTensor<float>(new[] { 1, 3 });
            float[] inputs = { LendingRecency, LendingFrequency, LendingMonetary };

            for (int i = 0; i < inputs.Length; i++)
            {
                tensor[0, i] = inputs[i];
            }

            var inputs_res = new[] { NamedOnnxValue.CreateFromTensor("float_input", tensor) };
            using var results = session.Run(inputs_res);

            // Get the label output as a tensor
            var outputTensor = results.First(r => r.Name == "output_label").AsTensor<long>();
            int score = (int)outputTensor[0];

            return new ScoreResponse()
            {
                Score = score,
                Category = Categories[score]
            };
        }
        private async Task<long> GetOrCreateClient(string MSISDN)
        {
            var uspResult = await _unitOfWork.LoanRepository.GetOrCreateClient(MSISDN);

            if (!string.IsNullOrEmpty(uspResult.ErrorCode) && uspResult.ErrorCode == "0" && uspResult.Data != null && uspResult.Data.Count() > 0)
            {
                return uspResult.Data.First();
            }
            else
            {
                return 0;
            }
        }
        private ClientTransaction CreateClientTransaction(ClientAccount clientAccount, decimal amount, bool isCredit, bool isBalanceIncrease, string clientLedgerDescription, string JVID, long transactionHeaderId, Item loan, long currencyId)
        {
            ClientTransaction retval = new ClientTransaction();

            clientAccount.PreviousBalance = clientAccount.CurrentBalance;
            clientAccount.CurrentBalance = isBalanceIncrease ? clientAccount.CurrentBalance + (double)amount : clientAccount.CurrentBalance - (double)amount;
            clientAccount.Description = $"{clientLedgerDescription} {amount}.";

            retval.ClientAccount = clientAccount;

            LedgerEntry ledgerEntry = new LedgerEntry();
            ledgerEntry.Credit = isCredit ? (double)amount : 0;
            ledgerEntry.Debit = isCredit ? 0 : (double)amount;
            ledgerEntry.Description = $"{clientLedgerDescription} {amount}.";
            ledgerEntry.TransactionType = isCredit ? _creditTransactionType : _debitTransactionType;
            ledgerEntry.ItemId = loan.Id;
            ledgerEntry.ClientAccountId = clientAccount.Id;
            ledgerEntry.CurrencyId = currencyId;
            ledgerEntry.JvId = JVID;
            ledgerEntry.TransactionId = transactionHeaderId;

            retval.ClientLedgerEntry = ledgerEntry;

            return retval;
        }
        private TenantTransaction CreateTenantTransaction(TenantAccount tenantAccount, decimal amount, bool isCredit, bool isBalanceIncrease, string tenantLedgerDescription, string JVID, long transactionHeaderId, Item loan, long currencyId)
        {
            TenantTransaction retval = new TenantTransaction();

            tenantAccount.PreviousBalance = tenantAccount.CurrentBalance;
            tenantAccount.CurrentBalance = isBalanceIncrease ? tenantAccount.CurrentBalance + amount : tenantAccount.CurrentBalance - amount;
            tenantAccount.Description = $"{tenantLedgerDescription} " + amount;

            retval.TenantAccount = tenantAccount;

            LedgerEntry ledgerEntry = new LedgerEntry();
            ledgerEntry.Credit = isCredit ? (double)amount : 0;
            ledgerEntry.Debit = isCredit ? 0 : (double)amount;
            ledgerEntry.Description = $"{tenantLedgerDescription} {amount}.";
            ledgerEntry.TransactionType = isCredit ? _creditTransactionType : _debitTransactionType;
            ledgerEntry.ItemId = loan.Id;
            ledgerEntry.CurrencyId = currencyId;
            ledgerEntry.JvId = JVID;
            ledgerEntry.TransactionId = transactionHeaderId;
            ledgerEntry.TenantAccountId = tenantAccount.Id;

            retval.TenantLedgerEntry = ledgerEntry;

            return retval;
        }
        private bool isValidMSISDN(string MSISDN)
        {
            return !string.IsNullOrEmpty(MSISDN) &&
                   //MSISDN.Length == 9 &&
                   //MSISDN.StartsWith("6") &&
                   MSISDN.All(char.IsDigit);
        }
        protected virtual async Task<string> GenerateJvId(int sequenceOffset)
        {
            string year = DateTime.UtcNow.Year.ToString();
            var nextSequence = await _unitOfWork.LoanRepository.GenerateJvId(year);
            string jvId = $"JV-{year}-{(nextSequence + sequenceOffset).ToString("D4")}";

            return jvId;
        }
        private async Task<LoanLimits> checkLoanLimits(Item loan, decimal amount)
        {
            LoanLimits retVal = new LoanLimits();
            retVal.IsValid = true;
            retVal.ErrorMessage = "";
            var now = DateTime.UtcNow;
            var startOfMonth = new DateTime(now.Year, now.Month, 1);
            var startOfNextMonth = startOfMonth.AddMonths(1);

            var monthlyTransactions = (await _transactionHeaderRepository.GetAsync(th =>
            th.Lines != null && th.Lines.Count > 0 && th.Lines.FirstOrDefault().ItemSourceId == loan.Id && th.CreatedDate >= startOfMonth &&
            th.CreatedDate < startOfNextMonth && th.Status!.Tag != TransactionHeaderStatusEnum.Pending.GetTag(), null, "Lines,Status")).ToList();

            var dailyTransactions = monthlyTransactions.Where(th => th.CreatedDate >= now.Date && th.CreatedDate < now.Date.AddDays(1)).ToList();

            if (loan.ItemInfo!.MonthlyMaxCount != null)
            {
                var monthlyCount = monthlyTransactions.Count();
                if (monthlyCount >= loan.ItemInfo.MonthlyMaxCount)
                {
                    retVal.IsValid = false;
                    retVal.ErrorMessage = "Monthly loan count limit reached.";
                }
            }
            if (loan.ItemInfo!.MonthlyLimit != null)
            {
                var monthlyAmount = monthlyTransactions.Select(th => th.Lines.FirstOrDefault(line => line.ItemName == loan.Tag)?.ItemTotalPrice ?? 0).Sum();
                if (monthlyAmount >= loan.ItemInfo.MonthlyLimit)
                {
                    retVal.IsValid = false;
                    retVal.ErrorMessage = "Monthly amount limit reached.";
                }
                else
                {
                    if (monthlyAmount + amount > loan.ItemInfo.MonthlyLimit)
                    {
                        retVal.IsValid = false;
                        retVal.ErrorMessage = $"This transaction would exceed the monthly limit. Current: {monthlyAmount}, Attempting: {amount}, Limit: {loan.ItemInfo.MonthlyLimit}.";
                    }
                }
            }
            if (loan.ItemInfo!.DailyLimit != null)
            {
                var dailyCount = dailyTransactions.Count();
                if (dailyCount > loan.ItemInfo.DailyMaxCount)
                {
                    retVal.IsValid = false;
                    retVal.ErrorMessage = "Daily loan count limit reached.";
                }
            }
            if (loan.ItemInfo!.DailyMaxCount != null)
            {
                var dailyAmount = dailyTransactions.Select(th => th.Lines.FirstOrDefault(line => line.ItemName == loan.Tag)?.ItemTotalPrice ?? 0).Sum();
                if (dailyAmount >= loan.ItemInfo.DailyLimit)
                {
                    retVal.IsValid = false;
                    retVal.ErrorMessage = "Daily amount limit reached.";
                }
                else
                {
                    if (dailyAmount + amount > loan.ItemInfo.DailyLimit)
                    {
                        retVal.IsValid = false;
                        retVal.ErrorMessage = $"This transaction would exceed the daily limit. Current: {dailyAmount}, Attempting: {amount}, Limit: {loan.ItemInfo.DailyLimit}.";
                    }
                }
            }

            return retVal;
        }
        private async Task<bool> GetMSISDNPendingLoan(string msisdn)
        {
            msisdn = GetMd5Hash(msisdn);
            return await _unitOfWork.LoanRepository.HasMSISDNPendingLoan(msisdn);
        }
        private async Task<bool> GetMSISDNLitigatedLoan(string msisdn)
        {
            msisdn = GetMd5Hash(msisdn);
            return await _unitOfWork.LoanRepository.HasMSISDNLitigationLoan(msisdn);
        }
        private async Task<(bool notEligible, string? message)> GetMSISDNInternalActiveOrLitigatedLoan(long clientId)
        {
            var tags = new[] {
                "WALLET_CASH","EXTERNAL_SOURCE_PAYMENT", "OVERPAYMENT_SURPLUS", "LOAN_PAYABLE", "INTEREST_PAYABLE", "FEE_PAYABLE", "PENALTY_PAYABLE", "INTEREST_EXPENSE","FEE_EXPENSE", "PENALTY_EXPENSE"
            };

            List<ClientAccount> clientAccounts = (await _clientAccountRepository.GetAsync(ca => ca.ClientId == clientId, null, "AccountType,AccountStatus")).ToList();
            bool clientHasAnyUnderLitigationAccounts = clientAccounts.Any(ca => ca.AccountStatus!.Tag == "UNDER_LITIGATION" || ca.AccountStatus!.Tag == "CLOSED_LITIGATION");
            bool clientHasAnyReceivables = clientAccounts.Any(ca => ca.AccountType != null && tags.Contains(ca.AccountType.Tag) && ca.AccountStatus!.Tag == "ACTIVE");

            if (clientHasAnyUnderLitigationAccounts)
            {
                return (true, message: "Unable to proceed with the loan application. The client has account(s) currently under litigation.");
            }

            if (clientHasAnyReceivables)
            {
                return (true, message: "Unable to proceed with the loan application. The client currently holds receivable accounts associated with an existing loan.");
            }

            return (false, null);
        }
        private string GetMd5Hash(string input)
        {
            if (_enableHashing)
            {
                // Safe usage: MD5 is used here for non-security purposes (e.g., cache key)
                using (MD5 md5 = MD5.Create())
                {
                    byte[] inputBytes = Encoding.UTF8.GetBytes(input);
                    byte[] hashBytes = md5.ComputeHash(inputBytes);

                    // Convert byte array to hex string
                    StringBuilder sb = new StringBuilder();
                    foreach (byte b in hashBytes)
                        sb.Append(b.ToString("x2")); // "x2" formats byte as hex with leading zero

                    return sb.ToString();
                }
            }

            return input;
        }

  
        #endregion
    }
}
