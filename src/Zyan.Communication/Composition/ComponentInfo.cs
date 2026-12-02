using System;
using System.Runtime.Serialization;
using CoreRemoting.DependencyInjection;

namespace Zyan.Communication.Composition;

/// <summary>
/// Describes a published component.
/// </summary>
[Serializable]
[DataContract]
public class ComponentInfo
{
    /// <summary>
    /// Get or sets the interface name of the component.
    /// </summary>
    [DataMember]
    public string InterfaceName { get; set; }

    /// <summary>
    /// Gets or sets the unique name of the component.
    /// </summary>
    [DataMember]
    public string UniqueName { get; set; }

    /// <summary>
    /// Gets or sets the lifetime of the component.
    /// </summary>
    [DataMember]
    public ServiceLifetime ServiceLifetime { get; set; }
}
