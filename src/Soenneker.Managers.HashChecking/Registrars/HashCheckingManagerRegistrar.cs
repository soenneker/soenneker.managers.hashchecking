using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Soenneker.Hashing.Blake3.Files.Registrars;
using Soenneker.Managers.HashChecking.Abstract;

namespace Soenneker.Managers.HashChecking.Registrars;

/// <summary>
/// Handles hashing and verification of binaries
/// </summary>
public static class HashCheckingManagerRegistrar
{
    /// <summary>
    /// Adds <see cref="IHashCheckingManager"/> as a singleton service. <para/>
    /// </summary>
    /// <param name="services">Service collection that receives the registration.</param>
    /// <returns>The same service collection, so additional registrations can be chained.</returns>
    public static IServiceCollection AddHashCheckingManagerAsSingleton(this IServiceCollection services)
    {
        services.AddBlake3FileUtilAsSingleton().TryAddSingleton<IHashCheckingManager, HashCheckingManager>();

        return services;
    }

    /// <summary>
    /// Adds <see cref="IHashCheckingManager"/> as a scoped service. <para/>
    /// </summary>
    /// <param name="services">Service collection that receives the registration.</param>
    /// <returns>The same service collection, so additional registrations can be chained.</returns>
    public static IServiceCollection AddHashCheckingManagerAsScoped(this IServiceCollection services)
    {
        services.AddBlake3FileUtilAsScoped().TryAddScoped<IHashCheckingManager, HashCheckingManager>();

        return services;
    }
}
