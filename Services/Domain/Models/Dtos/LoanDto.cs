namespace Lending.Core.Domain.Models.Dtos
{
    public class LoanDto
    {
        public Guid RecordGuid { get; set; }
        public decimal? InterestPercentage { get; set; }
        public string? Tag { get; set; }
        public string? Name { get; set; }
        public string? Description { get; set; }
    }
}
