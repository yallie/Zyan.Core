using System;
using System.ComponentModel.Composition;

namespace Zyan.Communication.Composition;

/// <summary>
/// Specifies that all classes implementing the interface are Zyan components
/// </summary>
[MetadataAttribute, AttributeUsage(AttributeTargets.Interface, Inherited = true)]
public class ZyanInterfaceAttribute : InheritedExportAttribute
{
    /// <summary>
    /// Initializes ZyanInterfaceAttribute instance.
    /// </summary>
    /// <param name="componentInterface">Interface type attached to ZyanComponent</param>
    public ZyanInterfaceAttribute(Type componentInterface)
        : base(componentInterface)
    {
        Initialize(componentInterface);
    }

    /// <summary>
    /// Initializes ZyanInterfaceAttribute instance.
    /// </summary>
    /// <param name="uniqueName">Unique name of the ZyanComponent</param>
    /// <param name="componentInterface">Interface type attached to ZyanComponent</param>
    public ZyanInterfaceAttribute(string uniqueName, Type componentInterface)
        : base(uniqueName, componentInterface)
    {
        Initialize(componentInterface);
    }

    private void Initialize(Type componentInterface)
    {
        if (!componentInterface.IsInterface)
        {
            throw new ApplicationException(string.Format(@"The specified type '{0}' is not an interface. Transparent proxy creation requires an interface type.", componentInterface.FullName));
        }

        ComponentInterface = componentInterface;
        IsPublished = true;
    }

    /// <summary>
    /// Gets the component interface.
    /// </summary>
    public Type ComponentInterface { get; private set; }

    /// <summary>
    /// Gets or sets a value indicating whether this instance should be published by ZyanComponentHost.
    /// </summary>
    /// <value>
    /// 	<c>true</c> if this instance is published; otherwise, <c>false</c>.
    /// </value>
    public bool IsPublished { get; set; }
}
