namespace Zyan.Communication.Composition;

/// <summary>
/// Helper service for <see cref="ZyanCatalog"/>.
/// </summary>
internal interface IComponentRegistry
{
    /// <summary>
    /// Returns registered components.
    /// </summary>
    ComponentInfo[] GetRegisteredComponents();
}
