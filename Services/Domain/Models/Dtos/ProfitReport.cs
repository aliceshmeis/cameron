using NpgsqlTypes;

namespace Lending.Core.Domain.Models.Dtos
{
    public class ProfitReport
    {
        [PgName("total_revenue")]
        public decimal? TotalRevenue { get; set; }

        [PgName("total_cost")]
        public decimal? TotalCost { get; set; }

        [PgName("net_profit")]
        public decimal? NetProfit { get; set; }

        [PgName("profit_margin")]
        public decimal? ProfitMargin { get; set; }
    }
}
