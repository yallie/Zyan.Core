using System.Linq;
using CoreRemoting.DependencyInjection;

namespace Zyan.Communication.Composition;

/// <summary>
/// Helper service for <see cref="ZyanCatalog"/>.
/// </summary>
internal class ComponentRegistry(IDependencyInjectionContainer container) : IComponentRegistry
{
    /// <summary>
    /// Returns registered components.
    /// </summary>
    public ComponentInfo[] GetRegisteredComponents()
    {
        var components = container.GetServiceRegistrations();
        return [..components.Select(c => new ComponentInfo
        {
            InterfaceName = c.InterfaceType.AssemblyQualifiedName,
            ServiceLifetime = c.ServiceLifetime,
            UniqueName = c.ServiceName,
        })];
    }
}
