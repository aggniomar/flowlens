using FlowLens.Application.Validation;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace FlowLens.Application;

public static class DependencyInjection
{
    /// <summary>Registers application services (validators).</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>(includeInternalTypes: true);
        return services;
    }
}
