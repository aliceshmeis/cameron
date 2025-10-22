namespace Lending.Core.Domain.Models.Request.Loan
{
    public class Segment
    {
        public Guid RecordGuid { get; set; }
        public bool? Disable { get; set; }
        public decimal? MinRange { get; set; }
        public decimal? MaxRange { get; set; }
    }
}
