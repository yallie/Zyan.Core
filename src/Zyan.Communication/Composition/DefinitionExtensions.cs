using System;
using System.ComponentModel.Composition;
using System.ComponentModel.Composition.Hosting;
using System.ComponentModel.Composition.Primitives;

namespace Zyan.Communication.Composition;

/// <summary>
/// Extension methods for ComposablePartDefinition, ExportDefinition, etc
/// </summary>
internal static class DefinitionExtensions
{
    /// <summary>
    /// Returns true if export definition is ZyanComponent
    /// </summary>
    public static bool IsZyanComponent(this ExportDefinition def)
    {
        var md = def.Metadata;
        var key = ZyanComponentAttribute.ComponentInterfaceKeyName;
        var flag = ZyanComponentAttribute.IsPublishedKeyName;

        // Condition:
        // 1) md[ComponentInterface] is defined
        // 2) md[IsPublished] is true or is not defined
        // -----------------
        // md.ContainsKey(key) && md[key] is Type && (!md.ContainsKey(flag) ||
        //	(md.ContainsKey(flag) && md[flag] is bool && Convert.ToBoolean(md[flag])));
        if (md.TryGetValue(key, out var typeValue) && typeValue is Type)
        {
            if (md.TryGetValue(flag, out var flagValue) && flagValue is bool flagBool)
            {
                return flagBool;
            }

            // default flag value: IsPublished = true
            return true;
        }

        // component type metadata is required
        return false;
    }

    /// <summary>
    /// Returns true if part definition uses NonShared creation policy
    /// </summary>
    public static bool IsNonShared(this ComposablePartDefinition def)
    {
        var md = def.Metadata;
        var key = CompositionConstants.PartCreationPolicyMetadataName;

        // CreationPolicy == NonShared
        if (md.TryGetValue(key, out var creationPolicy) && (CreationPolicy)creationPolicy == CreationPolicy.NonShared)
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Returns true if part definition uses NonShared or Any creation policy
    /// </summary>
    public static bool IsNonSharedOrAny(this ComposablePartDefinition def)
    {
        var md = def.Metadata;
        var key = CompositionConstants.PartCreationPolicyMetadataName;

        // CreationPolicy is not specified or is either Any or NonShared
        if (md.TryGetValue(key, out var creationPolicy))
        {
            var policy = (CreationPolicy)creationPolicy;
            return policy == CreationPolicy.Any || policy == CreationPolicy.NonShared;
        }

        // by default, treat components as non-shared
        return true;
    }
}
