using NpgsqlTypes;

namespace Lending.Core.Domain.Models.Dtos
{
    public class CollectedLoanAmount
    {
        [PgName("created_date")]
        public DateTime? CreatedDate { get; set; }

        [PgName("collected_amount")]
        public decimal? CollectedAmount { get; set; }

        [PgName("collection_reason")]
        public string? CollectionReason { get; set; }

        [PgName("total_collected_amount")]
        public decimal? TotalCollectedAmount { get; set; }

    }
}
