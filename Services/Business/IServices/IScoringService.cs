using Lending.Core.Domain.Models.Request.Scoring;
using Lending.Core.Domain.Models.Response.Scoring;
using MontyMobile.SI.Base.Model;

namespace Lending.Core.Business.IServices
{
    public interface IScoringService
    {
        Task<ApiResponse<ScoreResponse>> Score(ScoreRequest request);
    }
}
