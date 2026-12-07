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

using IAnyInterface = ICloneable;

/// <summary>
/// Server-side MEF integration
/// </summary>
public static class IContainerMefExtensions
{
    /// <summary>
    /// Registers all components in a MEF catalog attributed by "ComponentInterface" metadata tag.
    /// </summary>
    public static void RegisterComponents(this ZyanComponentHost host, ComposablePartCatalog rootCatalog, CompositionContainer container = null) =>
        RegisterComponentsCore(new HostRegistrator(host), rootCatalog, container);

    /// <summary>
    /// Registers all components in a MEF container attributed by "ComponentInterface" metadata tag.
    /// </summary>
    public static void RegisterComponents(this ZyanComponentHost host, CompositionContainer container) =>
        RegisterComponentsCore(new HostRegistrator(host), container);

    /// <summary>
    /// Registers all components in a MEF catalog attributed by "ComponentInterface" metadata tag.
    /// </summary>
    public static void RegisterComponents(this IDependencyInjectionContainer dic, ComposablePartCatalog rootCatalog, CompositionContainer container = null) =>
        RegisterComponentsCore(new ContainerRegistrator(dic), rootCatalog, container);

    /// <summary>
    /// Registers all components in a MEF container attributed by "ComponentInterface" metadata tag.
    /// </summary>
    public static void RegisterComponents(this IDependencyInjectionContainer dic, CompositionContainer container) =>
        RegisterComponentsCore(new ContainerRegistrator(dic), container);

    private static void RegisterComponentsCore(IComponentRegistrator host, ComposablePartCatalog rootCatalog, CompositionContainer container = null)
    {
        var parentContainer = container ?? new CompositionContainer(rootCatalog, CompositionOptions.DisableSilentRejection);
        var nonSharedCatalog = new NonSharedPartsCatalog(rootCatalog);

        foreach (var part in rootCatalog.Parts)
        {
            RegisterComponentsCore(host, nonSharedCatalog, parentContainer, part);
        }
    }

    private static void RegisterComponentsCore(IComponentRegistrator host, CompositionContainer container)
    {
        var nonSharedCatalog = new NonSharedPartsCatalog(container.Catalog);

        foreach (var part in container.Catalog.Parts)
        {
            RegisterComponentsCore(host, nonSharedCatalog, container, part);
        }
    }

    private static void RegisterComponentsCore(IComponentRegistrator host, ComposablePartCatalog childCatalog, CompositionContainer parentContainer, ComposablePartDefinition partDefinition)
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

            RegisterComponentCore(host, childCatalog, parentContainer, type, export.ContractName, serviceLifetime);
        }
    }

    private static readonly MethodInfo RegisterComponentMethodInfo =
        new Action<IComponentRegistrator, ComposablePartCatalog, CompositionContainer, string, ServiceLifetime>(RegisterComponentCore<IAnyInterface>)
            .Method.GetGenericMethodDefinition();

    private static void RegisterComponentCore<I>(IComponentRegistrator host, ComposablePartCatalog childCatalog, CompositionContainer parentContainer, string contractName, ServiceLifetime serviceLifetime)
        where I : class
    {
        var uniqueName = contractName ?? typeof(I).FullName;

        // Singleton: resolved once from the parent container, lifetime is owned by MEF.
        if (serviceLifetime == ServiceLifetime.Singleton)
        {
            host.RegisterService<I>(() =>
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
        host.RegisterService<I>(() =>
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

    private static void RegisterComponentCore(IComponentRegistrator host, ComposablePartCatalog childCatalog, CompositionContainer parentContainer, Type type, string contractName, ServiceLifetime serviceLifetime)
    {
        var method = RegisterComponentMethodInfo.MakeGenericMethod(type);
        var registerComponent = method.CreateDelegate<Action<IComponentRegistrator, ComposablePartCatalog, CompositionContainer, string, ServiceLifetime>>();
        registerComponent(host, childCatalog, parentContainer, contractName, serviceLifetime);
    }

    /// <summary>
    /// Minimal abstraction over the single registration method used by MEF integration.
    /// Allows the same code to drive either <see cref="IDependencyInjectionContainer"/>
    /// or <see cref="ZyanComponentHost"/> without forcing one to implement the other.
    /// </summary>
    private interface IComponentRegistrator
    {
        void RegisterService<T>(Func<T> factory, ServiceLifetime lifetime, string serviceName) where T : class;
    }

    private sealed class ContainerRegistrator(IDependencyInjectionContainer container) : IComponentRegistrator
    {
        public void RegisterService<T>(Func<T> factory, ServiceLifetime lifetime, string serviceName) where T : class =>
            container.RegisterService(factory, lifetime, serviceName);
    }

    private sealed class HostRegistrator(ZyanComponentHost host) : IComponentRegistrator
    {
        public void RegisterService<T>(Func<T> factory, ServiceLifetime lifetime, string serviceName) where T : class =>
            host.RegisterComponent(factory, lifetime, serviceName);
    }

    /// <summary>
    /// Creates proxies for MEF-provided SingleCall components that own a child <see cref="CompositionContainer"/>.
    /// The proxy implements the target interface, all interfaces of the underlying component,
    /// and <see cref="IDisposable"/>. Disposing the proxy disposes the container, which disposes the component.
    /// </summary>
    private static class MefProxyFactory
    {
        private static readonly ProxyGenerator Generator = new();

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
    private sealed class MefLifetimeInterceptor(CompositionContainer container) : IInterceptor
    {
        private bool disposed;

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
