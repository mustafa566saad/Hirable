using FluentValidation;
using Hirable.Application.Common.Behaviours;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Hirable.Application;

/// <summary>
/// Registers all Application-layer services into the DI container.
/// Call from Program.cs: <c>builder.Services.AddApplicationServices();</c>
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        // MediatR — discovers all IRequestHandler<,> implementations in this assembly
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);

            // Pipeline behaviours (order matters)
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(LoggingBehaviour<,>));
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehaviour<,>));
        });

        // FluentValidation — registers all AbstractValidator<T> found in this assembly
        services.AddValidatorsFromAssembly(assembly);

        return services;
    }
}
