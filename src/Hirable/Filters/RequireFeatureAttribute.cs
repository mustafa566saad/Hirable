using Hirable.Application.Common.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;

namespace Hirable.Filters;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequireFeatureAttribute : TypeFilterAttribute
{
    public RequireFeatureAttribute(FeatureFlag flag) : base(typeof(RequireFeatureFilter))
    {
        Arguments = [flag];
    }
}

public sealed class RequireFeatureFilter(
    FeatureFlag flag,
    IOptions<FeatureFlagsOptions> options) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!options.Value.IsEnabled(flag))
        {
            context.Result = new NotFoundObjectResult(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Feature not enabled",
                Detail = $"The '{flag}' feature is disabled in this version."
            });
            return;
        }

        await next();
    }
}
