using Lending.Core.Business.IServices;
using Lending.Core.Domain.Models.Request.Scoring;
using Lending.Core.Domain.Models.Response.Scoring;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using MontyMobile.SI.Base.Model;

namespace Lending.Core.Business.Services
{
    public class ScoringService : MainService, IScoringService
    {
        private static readonly string[] Categories = { "Platinum+", "Platinum", "Gold", "Silver", "Bronze", "Basics" };

        public ScoringService(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        public async Task<ApiResponse<ScoreResponse>> Score(ScoreRequest request)
        {
            try
            {
                using var session = new InferenceSession("AIModels/Scoring/lending_model_scoring_prod_v2.onnx");

                var tensor = new DenseTensor<float>(new[] { 1, 3 });
                float[] inputs = { (float)request.LendingRecency, (float)request.LendingFrequency, (float)request.LendingMonetary };

                for (int i = 0; i < inputs.Length; i++)
                {
                    tensor[0, i] = inputs[i];
                }

                var inputsRes = new[] { NamedOnnxValue.CreateFromTensor("float_input", tensor) };
                using var results = session.Run(inputsRes);

                // Get the label output as a tensor
                var outputTensor = results.First(r => r.Name == "output_label").AsTensor<long>();
                int score = (int)outputTensor[0];

                return Success(new ScoreResponse
                {
                    Score = score,
                    Category = Categories[score]
                });
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return BadRequest<ScoreResponse>(
                    message: ex.Message +
                             (ex.InnerException != null
                               ? " Details: " + ex.InnerException.Message
                               : "")
                );
            }
        }
    }
}
