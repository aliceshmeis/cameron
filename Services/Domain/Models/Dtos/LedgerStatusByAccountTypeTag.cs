using NpgsqlTypes;

namespace Lending.Core.Domain.Models.Dtos
{
    public class LedgerStatusByAccountTypeTag
    {
        [PgName("current_balance")]
        public decimal? CurrentBalance { get; set; }
        [PgName("reference_balance")]
        public decimal? ReferenceBalance { get; set; }
        [PgName("created_date")]
        public DateTime? CreatedDate { get; set; }
        [PgName("total_debit")]
        public decimal? TotalDebit { get; set; }
        [PgName("total_credit")]
        public decimal? TotalCredit { get; set; }
        [PgName("transaction_count")]
        public long? TransactionCount { get; set; }
    }
}
