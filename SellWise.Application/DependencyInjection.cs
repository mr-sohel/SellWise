using Cortex.Mediator;
using Cortex.Mediator.Behaviors;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SellWise.Application.Common.Behaviors;

namespace SellWise.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddCortexMediator(typeof(DependencyInjection).Assembly);
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        // Registered outer-to-inner: logging wraps validation, validation wraps the handler.
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        return services;
    }
}
