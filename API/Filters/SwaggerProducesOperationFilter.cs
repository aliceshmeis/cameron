using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace API.Filters
{
    public class SwaggerProducesOperationFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            var controllerActionDescriptor = context.ApiDescription.ActionDescriptor as ControllerActionDescriptor;
            if (controllerActionDescriptor != null)
            {
                var producesAttribute =
                    controllerActionDescriptor.MethodInfo.GetCustomAttributes(typeof(ProducesAttribute), true)
                        .FirstOrDefault() as ProducesAttribute;
                if (producesAttribute != null)
                {
                    operation.Responses.Clear();
                    foreach (var contentType in producesAttribute.ContentTypes)
                    {
                        operation.Responses.Add(contentType, new OpenApiResponse { });
                    }
                }
            }
        }
    }
}
