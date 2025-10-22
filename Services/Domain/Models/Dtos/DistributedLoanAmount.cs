using NpgsqlTypes;

namespace Lending.Core.Domain.Models.Dtos
{
    public class DistributedLoanAmount
    {
        [PgName("created_date")]
        public DateTime? CreatedDate { get; set; }
        [PgName("msisdn")]
        public string? MSISDN { get; set; }
        [PgName("amount_distributed")]
        public string? AmountDistributed { get; set; }
        [PgName("status")]
        public string? Status { get; set; }
        [PgName("transaction_reference")]
        public string? TransactionReference { get; set; }
    }
}
