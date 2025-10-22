using NpgsqlTypes;

namespace Lending.Core.Domain.Models.Dtos.FN_SP
{
    public class LoansTotalAmountPerClass
    {
        [PgName("class_id")]
        public long ClassId { get; set; }
        [PgName("class_name")]
        public string ClassName { get; set; }
        [PgName("total_amount")]
        public decimal TotalAmount { get; set; }
    }
}
