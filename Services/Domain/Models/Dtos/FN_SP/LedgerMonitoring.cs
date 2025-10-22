using NpgsqlTypes;

namespace Lending.Core.Domain.Models.Dtos.FN_SP
{
    public class LedgerMonitoring
    {
        [PgName("debit")]
        public decimal? Debit { get; set; }
        [PgName("credit")]
        public string? Credit { get; set; }
        [PgName("created_date")]
        public DateTime CreatedDate { get; set; }
        [PgName("description")]
        public string Description { get; set; }
        [PgName("jv_id")]
        public string JVID { get; set; }
    }
}
