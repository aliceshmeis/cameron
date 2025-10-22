using API.Controllers;
using API.Enums;
using Lending.Core.Business.IServices;
using Lending.Core.Domain.Models.Request.Scoring;
using Microsoft.AspNetCore.Mvc;
using MontyMobile.SI.Data.Attributes.Authorize;

namespace API.Areas.External
{
    [ApiController]
    [ApiVersion("1.0")]
    [Route("api/external/v{version:apiVersion}/[controller]")]
    [Authorize]
    public class ScoringController : MainController
    {
        private readonly IScoringService _scroringService;
        public ScoringController(IServiceProvider serviceProvider,
            IScoringService scroringService) : base(serviceProvider)
        {
            _scroringService = scroringService;
            _controllerCode = (int)ControllerCodeEnum.Scoring;
        }

        [AuthorizeScope]
        [HttpGet("score")]
        public async Task<IActionResult> Score([FromQuery] ScoreRequest request)
        {
            return await ExecuteOperation(async () => await _scroringService.Score(request));
        }
    }
}