using Lending.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using MontyMobile.SI.Data.Context;
using MontyMobile.SI.Data.Entities.Billing;
using MontyMobile.SI.Data.Entities.Catalog;
using MontyMobile.SI.Data.Entities.Configuration;
using MontyMobile.SI.Data.Entities.Member;

namespace Lending.Core.Persistence.Context
{
    public class CoreDbContext : CommonDbContext<CoreDbContext>
    {
        public CoreDbContext(DbContextOptions<CoreDbContext> options, IServiceProvider serviceProvider) : base(options, serviceProvider)
        {
            ChangeTracker.LazyLoadingEnabled = false;

            Class = Set<Class>();

        }

        #region DbSets
        public DbSet<Client> Clients { get; set; }
        public DbSet<Item> Items { get; set; }
        public DbSet<ItemType> ItemTypes { get; set; }
        public DbSet<ItemCategory> ItemCategories { get; set; }
        public DbSet<Criteria> Criteria { get; set; }
        public DbSet<LedgerEntry> LedgerEntry { get; set; }
        public DbSet<TenantAccount> TenantAccount { get; set; }
        public DbSet<ClientAccount> ClientAccount { get; set; }
        public DbSet<Class> Class { get; set; }
        public DbSet<LoanDailySummary> LoanDailySummary { get; set; }

        #endregion

    }
}
