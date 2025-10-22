namespace Lending.Core.Domain.Models.Request.Scoring
{
    public class ScoreRequest
    {
        public decimal LendingRecency { get; set; }
        public decimal LendingFrequency { get; set; }
        public decimal LendingMonetary { get; set; }
    }
}
