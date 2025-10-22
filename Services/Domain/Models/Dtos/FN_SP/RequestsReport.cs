using NpgsqlTypes;

namespace Lending.Core.Domain.Models.Dtos.FN_SP
{
    public class RequestsReport
    {
        [PgName("transaction_header_id")]
        public long? TransactionHeaderId { get; set; }
        [PgName("request_id")]
        public string? RequestId { get; set; }
        [PgName("msisdn")]
        public string? MSISDN { get; set; }
        [PgName("created_date")]
        public DateTime? CreatedDate { get; set; }
        [PgName("loan_amount")]
        public decimal? LoanAmount { get; set; }
        [PgName("interest")]
        public decimal? Interest { get; set; }
        [PgName("interest_rate")]
        public decimal? InterestRate { get; set; }
        [PgName("loan_status")]
        public string? LoanStatus { get; set; }
        [PgName("total_count")]
        public long? TotalCount { get; set; }


    }
}
