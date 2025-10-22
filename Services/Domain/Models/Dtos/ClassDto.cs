namespace Lending.Core.Domain.Models.Dtos
{
    public class ClassDto
    {
        public Guid RecordGuid { get; set; }
        public string? ClassName { get; set; }
        public string? Description { get; set; }
        public decimal? MinRange { get; set; }
        public decimal? MaxRange { get; set; }
        public bool IsActive { get; set; }
    }
}
