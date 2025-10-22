using API.Enums;
using MontyMobile.SI.Base.Controller;
using MontyMobile.SI.Enums;

namespace API.Controllers
{
    public class MainController : BaseController
    {
        public MainController(IServiceProvider serviceProvider) : base(serviceProvider)
        {
            _serviceCode = (int)ServiceCodeEnum.Member;
            _controllerCode = (int)ControllerCodeEnum.Main;
        }

    }
}
