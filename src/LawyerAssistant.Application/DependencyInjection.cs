using Microsoft.Extensions.DependencyInjection;

namespace LawyerAssistant.Application;

public static class DependencyInjection
{
    /// <summary>Registers every class whose name ends with "Handler" (our use cases).</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var handlers = typeof(DependencyInjection).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && t.Name.EndsWith("Handler"));

        foreach (var handler in handlers)
            services.AddScoped(handler);

        return services;
    }
}
