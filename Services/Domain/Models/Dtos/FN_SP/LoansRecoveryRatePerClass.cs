using NpgsqlTypes;

namespace Lending.Core.Domain.Models.Dtos.FN_SP
{
    public class LoansRecoveryRatePerClass
    {
        [PgName("class_id")]
        public long ClassId { get; set; }

        [PgName("recovery_rate")]
        public decimal RecoveryRate { get; set; }

    }
}
