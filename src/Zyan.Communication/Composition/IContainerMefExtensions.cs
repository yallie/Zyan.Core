using System;
using System.ComponentModel.Composition;
using System.ComponentModel.Composition.Hosting;
using System.ComponentModel.Composition.Primitives;
using System.Linq;
using System.Reflection;
using Castle.DynamicProxy;
using CoreRemoting.DependencyInjection;
using Zyan.Communication.Toolbox;

namespace Zyan.Communication.Composition;

// Shortcut name for registration method delegate
using ComponentRegistrationDelegate = Action<IDependencyInjectionContainer, ComposablePartCatalog, CompositionContainer, string, ServiceLifetime>;
using IAnyInterface = ICloneable;

/// <summary>
/// Server-side MEF integration
/// </summary>
public static class IContainerMefExtensions
{
    /// <summary>
    /// Registers all components in a MEF catalog attributed by "ComponentInterface" metadata tag.
    /// </summary>
    public static void RegisterComponents(this IDependencyInjectionContainer host, ComposablePartCatalog rootCatalog, CompositionContainer container = null)
    {
        var parentContainer = container ?? new CompositionContainer(rootCatalog, CompositionOptions.DisableSilentRejection);
        var nonSharedCatalog = new NonSharedPartsCatalog(rootCatalog);

        foreach (var part in rootCatalog.Parts)
        {
            host.RegisterComponents(nonSharedCatalog, parentContainer, part);
        }
    }

    /// <summary>
    /// Registers all components in a MEF container attributed by "ComponentInterface" metadata tag.
    /// </summary>
    public static void RegisterComponents(this IDependencyInjectionContainer host, CompositionContainer container)
    {
        var rootCatalog = container.Catalog;
        var nonSharedCatalog = new NonSharedPartsCatalog(rootCatalog);

        foreach (var part in container.Catalog.Parts)
        {
            host.RegisterComponents(nonSharedCatalog, container, part);
        }
    }

    static void RegisterComponents(this IDependencyInjectionContainer host, ComposablePartCatalog childCatalog, CompositionContainer parentContainer, ComposablePartDefinition partDefinition)
    {
        foreach (var export in partDefinition.ExportDefinitions.Where(def => def.IsZyanComponent()))
        {
            var type = export.Metadata[ZyanComponentAttribute.ComponentInterfaceKeyName] as Type;
            if (type == null)
            {
                continue;
            }

            // Treat shared parts as singletons (influences event handling in ZyanDispatcher)
            var serviceLifetime = ServiceLifetime.SingleCall;
            var creationPolicyKey = typeof(CreationPolicy).FullName;
            if (export.Metadata.ContainsKey(creationPolicyKey))
            {
                var creationPolicy = export.Metadata[creationPolicyKey];
                if (creationPolicy is CreationPolicy && (CreationPolicy)creationPolicy == CreationPolicy.Shared)
                {
                    serviceLifetime = ServiceLifetime.Singleton;
                }
            }

            host.RegisterComponent(childCatalog, parentContainer, type, export.ContractName, serviceLifetime);
        }
    }

    static readonly MethodInfo RegisterComponentMethodInfo =
        new ComponentRegistrationDelegate(RegisterComponent<IAnyInterface>)
            .Method.GetGenericMethodDefinition();

    static void RegisterComponent<I>(this IDependencyInjectionContainer host, ComposablePartCatalog childCatalog, CompositionContainer parentContainer, string contractName, ServiceLifetime serviceLifetime)
        where I : class
    {
        var uniqueName = contractName ?? typeof(I).FullName;

        // Singleton: resolved once from the parent container, lifetime is owned by MEF.
        if (serviceLifetime == ServiceLifetime.Singleton)
        {
            host.RegisterService(() =>
                {
                    var component = contractName != null
                        ? parentContainer.GetExport<I>(contractName).Value
                        : parentContainer.GetExport<I>().Value;

                    // No-op Dispose: MEF owns the shared part, DI must not dispose it.
                    return MefProxyFactory.Create<I>(component, container: null);
                },
                ServiceLifetime.Singleton,
                uniqueName);

            return;
        }

        // SingleCall: a fresh child container per call. The component is wrapped in a proxy
        // that implements IDisposable; disposing the proxy disposes the child container,
        // which in turn disposes the component and its non-shared dependencies.
        host.RegisterService(() =>
            {
                var childContainer = new CompositionContainer(
                    childCatalog,
                    CompositionOptions.DisableSilentRejection,
                    parentContainer);

                var component = contractName != null
                    ? childContainer.GetExport<I>(contractName).Value
                    : childContainer.GetExport<I>().Value;

                return MefProxyFactory.Create<I>(component, childContainer);
            },
            ServiceLifetime.SingleCall,
            uniqueName);
    }

    static void RegisterComponent(this IDependencyInjectionContainer host, ComposablePartCatalog childCatalog, CompositionContainer parentContainer, Type type, string contractName, ServiceLifetime serviceLifetime)
    {
        var method = RegisterComponentMethodInfo.MakeGenericMethod(type);
        var registerComponent = method.CreateDelegate<ComponentRegistrationDelegate>();
        registerComponent(host, childCatalog, parentContainer, contractName, serviceLifetime);
    }

    /// <summary>
    /// Creates proxies for MEF-provided SingleCall components that own a child <see cref="CompositionContainer"/>.
    /// The proxy implements the target interface, all interfaces of the underlying component,
    /// and <see cref="IDisposable"/>. Disposing the proxy disposes the container, which disposes the component.
    /// </summary>
    static class MefProxyFactory
    {
        static readonly ProxyGenerator Generator = new();

        public static I Create<I>(object component, CompositionContainer container)
            where I : class
        {
            var mainInterface = typeof(I);
            var additionalInterfaces = component.GetType().GetInterfaces()
                .Concat([typeof(IDisposable)])
                .Where(t => t != mainInterface)
                .Distinct()
                .ToArray();

            var interceptor = new MefLifetimeInterceptor(container);
            return (I)Generator.CreateInterfaceProxyWithTarget(
                mainInterface,
                additionalInterfaces,
                component,
                interceptor);
        }
    }

    /// <summary>
    /// Forwards every call to the wrapped component.
    /// On <see cref="IDisposable.Dispose"/> disposes the owning <see cref="CompositionContainer"/>.
    /// </summary>
    sealed class MefLifetimeInterceptor : IInterceptor
    {
        readonly CompositionContainer container;
        bool disposed;

        public MefLifetimeInterceptor(CompositionContainer container) => this.container = container;

        public void Intercept(IInvocation invocation)
        {
            if (invocation.Method.DeclaringType == typeof(IDisposable) &&
                invocation.Method.Name == nameof(IDisposable.Dispose))
            {
                if (disposed)
                {
                    return;
                }

                disposed = true;
                container?.Dispose(); // null for singleton: DI releases the proxy, MEF-owned singleton is kept
                return;
            }

            invocation.Proceed();
        }
    }
}