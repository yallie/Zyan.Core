using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.ComponentModel.Composition.Hosting;
using System.ComponentModel.Composition.Primitives;
using System.Linq;
using System.Threading;
using Castle.DynamicProxy;
using CoreRemoting.DependencyInjection;
using Xunit;
using Zyan.Communication.Composition;
using Zyan.Communication.DependencyInjection;
using Zyan.InterLinq;

namespace Zyan.Tests;

/// <summary>
/// Test class for server-side MEF integration.
/// </summary>
public class MefServerTests : IClassFixture<MefServerTests.MefServerFixture>
{
    public interface IMefSample
    {
    }

    [ZyanComponent(typeof(IMefSample))]
    public class MefSample1 : IMefSample, IDisposable
    {
        private static int instanceCount;

        public static int InstanceCount => instanceCount;

        public MefSample1() => Interlocked.Increment(ref instanceCount);

        public void Dispose()
        {
            GC.SuppressFinalize(this);
            Interlocked.Decrement(ref instanceCount);
        }
    }

    [ZyanComponent("UniqueName_MefSample2", typeof(IMefSample))]
    public class MefSample2 : IMefSample, IDisposable
    {
        private static int instanceCount;

        public static int InstanceCount => instanceCount;

        public MefSample2() => Interlocked.Increment(ref instanceCount);

        public void Dispose()
        {
            GC.SuppressFinalize(this);
            Interlocked.Decrement(ref instanceCount);
        }
    }

    [Export("UniqueName_MefSample3", typeof(IMefSample))]
    [ExportMetadata("ComponentInterface", typeof(IMefSample))]
    public class MefSample3 : IMefSample, IDisposable
    {
        private static int instanceCount;

        public static int InstanceCount => instanceCount;

        public MefSample3() => Interlocked.Increment(ref instanceCount);

        public void Dispose()
        {
            GC.SuppressFinalize(this);
            Interlocked.Decrement(ref instanceCount);
        }
    }

    [Export("UniqueName_MefSample4", typeof(IMefSample))]
    [ExportMetadata("ComponentInterface", typeof(IMefSample))]
    [ExportMetadata("IsPublished", false)]
    public class MefSample4 : IMefSample
    {
    }

    [InheritedExport("UniqueName_MefSample5")]
    [ExportMetadata("ComponentInterface", typeof(IMefSample5))]
    public interface IMefSample5
    {
    }

    public class MefSample5 : IMefSample5, IDisposable
    {
        private static int instanceCount;

        public static int InstanceCount => instanceCount;

        public MefSample5() => Interlocked.Increment(ref instanceCount);

        public void Dispose()
        {
            GC.SuppressFinalize(this);
            Interlocked.Decrement(ref instanceCount);
        }
    }

    [InheritedExport("UniqueName_MefSample6")]
    [ExportMetadata("ComponentInterface", typeof(IMefSample6))]
    [ExportMetadata("IsPublished", false)]
    public interface IMefSample6
    {
    }

    public class MefSample6 : IMefSample6
    {
    }

    [ZyanInterface(typeof(IMefSample7))]
    public interface IMefSample7
    {
    }

    public class MefSample7 : IMefSample7, IDisposable
    {
        private static int instanceCount;

        public static int InstanceCount => instanceCount;

        public MefSample7() => Interlocked.Increment(ref instanceCount);

        public void Dispose()
        {
            GC.SuppressFinalize(this);
            Interlocked.Decrement(ref instanceCount);
        }
    }

    [ZyanInterface("UniqueName_MefSample8", typeof(IMefSample8))]
    public interface IMefSample8
    {
    }

    public class MefSample8 : IMefSample8, IDisposable
    {
        private static int instanceCount;

        public static int InstanceCount => instanceCount;

        public MefSample8() => Interlocked.Increment(ref instanceCount);

        public void Dispose()
        {
            GC.SuppressFinalize(this);
            Interlocked.Decrement(ref instanceCount);
        }
    }

    [ZyanComponent("UniqueName_MefSample9", typeof(IMefSample))]
    [PartCreationPolicy(CreationPolicy.Shared)]
    public class MefSample9 : IMefSample, IDisposable
    {
        private static int instanceCount;

        public static int InstanceCount => instanceCount;

        public MefSample9() => Interlocked.Increment(ref instanceCount);

        public void Dispose()
        {
            GC.SuppressFinalize(this);
            Interlocked.Decrement(ref instanceCount);
        }
    }

    [ZyanComponent("UniqueName_MefSample10", typeof(IEntitySource))]
    public class MefSample10 : IEntitySource, IDisposable
    {
        private static int instanceCount;

        public static int InstanceCount => instanceCount;

        public MefSample10() => Interlocked.Increment(ref instanceCount);

        public IQueryable<T> Get<T>() where T : class => throw new NotImplementedException();

        public void Dispose()
        {
            GC.SuppressFinalize(this);
            Interlocked.Decrement(ref instanceCount);
        }
    }

    [ZyanComponent("UniqueName_MefSample11", typeof(IObjectSource))]
    public class MefSample11 : IObjectSource, IDisposable
    {
        private static int instanceCount;

        public static int InstanceCount => instanceCount;

        public MefSample11() => Interlocked.Increment(ref instanceCount);

        public IEnumerable<T> Get<T>() where T : class => throw new NotImplementedException();

        public void Dispose()
        {
            GC.SuppressFinalize(this);
            Interlocked.Decrement(ref instanceCount);
        }
    }

    public interface IMefSample12
    {
        void DoSomething();

        IQueryable<T> GetTable<T>() where T : class, new();

        IEnumerable<T> GetList<T>() where T : class, new();
    }

    [ZyanComponent("UniqueName_MefSample12", typeof(IMefSample12))]
    public class MefSample12 : IMefSample12
    {
        public void DoSomething()
        {
        }

        public IQueryable<T> GetTable<T>() where T : class, new() => new T[10].AsQueryable();

        public IEnumerable<T> GetList<T>() where T : class, new() => new T[5];
    }

    [ZyanComponent("UniqueName_MefSample13", typeof(IMefSample))]
    [PartCreationPolicy(CreationPolicy.Shared)]
    public class MefSample13 : IMefSample, IDisposable
    {
        public Guid Guid = Guid.NewGuid();

        public void Dispose() => Guid = Guid.Empty;
    }

    private MefServerFixture Fixture { get; }

    public MefServerTests(MefServerFixture fixture) => Fixture = fixture;

    public class ComponentCatalog : DryIocAdapter
    {
    }

    [Fact]
    public void ZyanComponentFromMefCatalog_IsRegisteredAsSingleCall()
    {
        using var cat = new ComponentCatalog();
        cat.RegisterComponents(Fixture.MefCatalog);

        Assert.True(cat.IsRegistered<IMefSample>());
        var reg = cat.GetServiceRegistration(typeof(IMefSample).FullName);
        Assert.NotNull(reg);
        Assert.Equal(ServiceLifetime.SingleCall, reg.ServiceLifetime);

        var obj = cat.GetService<IMefSample>();
        Assert.NotNull(obj);
        Assert.IsAssignableFrom<IMefSample>(obj);
        Assert.Equal(1, MefSample1.InstanceCount);

        ((IDisposable)obj).Dispose();
        Assert.Equal(0, MefSample1.InstanceCount);
    }

    [Fact]
    public void ZyanComponentFromMefContainer_IsRegisteredAsSingleCall()
    {
        using var cat = new ComponentCatalog();
        cat.RegisterComponents(Fixture.MefContainer);

        Assert.True(cat.IsRegistered<IMefSample>());
        var reg = cat.GetServiceRegistration(typeof(IMefSample).FullName);
        Assert.NotNull(reg);
        Assert.Equal(ServiceLifetime.SingleCall, reg.ServiceLifetime);

        var obj = cat.GetService<IMefSample>();
        Assert.NotNull(obj);
        Assert.IsAssignableFrom<IMefSample>(obj);
        Assert.Equal(1, MefSample1.InstanceCount);

        ((IDisposable)obj).Dispose();
        Assert.Equal(0, MefSample1.InstanceCount);
    }

    [Fact]
    public void NamedZyanComponentFromMefCatalog_IsRegistered()
    {
        using var cat = new ComponentCatalog();
        cat.RegisterComponents(Fixture.MefCatalog);

        Assert.True(cat.IsRegistered<IMefSample>("UniqueName_MefSample2"));
        var reg = cat.GetServiceRegistration("UniqueName_MefSample2");
        Assert.NotNull(reg);

        var obj = cat.GetService<IMefSample>("UniqueName_MefSample2");
        Assert.NotNull(obj);
        Assert.IsAssignableFrom<IMefSample>(obj);
        Assert.Equal(1, MefSample2.InstanceCount);

        ((IDisposable)obj).Dispose();
        Assert.Equal(0, MefSample2.InstanceCount);
    }

    [Fact]
    public void NamedZyanComponentFromMefContainer_IsRegistered()
    {
        using var cat = new ComponentCatalog();
        cat.RegisterComponents(Fixture.MefContainer);

        Assert.True(cat.IsRegistered<IMefSample>("UniqueName_MefSample2"));
        var reg = cat.GetServiceRegistration("UniqueName_MefSample2");
        Assert.NotNull(reg);

        var obj = cat.GetService<IMefSample>("UniqueName_MefSample2");
        Assert.NotNull(obj);
        Assert.IsAssignableFrom<IMefSample>(obj);
        Assert.Equal(1, MefSample2.InstanceCount);

        ((IDisposable)obj).Dispose();
        Assert.Equal(0, MefSample2.InstanceCount);
    }

    [Fact]
    public void ExportedPartFromMefCatalog_IsRegistered()
    {
        using var cat = new ComponentCatalog();
        cat.RegisterComponents(Fixture.MefCatalog);

        Assert.True(cat.IsRegistered<IMefSample>("UniqueName_MefSample3"));
        var reg = cat.GetServiceRegistration("UniqueName_MefSample3");
        Assert.NotNull(reg);

        var obj = cat.GetService<IMefSample>("UniqueName_MefSample3");
        Assert.NotNull(obj);
        Assert.IsAssignableFrom<IMefSample>(obj);
        Assert.Equal(1, MefSample3.InstanceCount);

        ((IDisposable)obj).Dispose();
        Assert.Equal(0, MefSample3.InstanceCount);
    }

    [Fact]
    public void ExportedPartFromFromMefContainer_IsRegistered()
    {
        using var cat = new ComponentCatalog();
        cat.RegisterComponents(Fixture.MefContainer);

        Assert.True(cat.IsRegistered<IMefSample>("UniqueName_MefSample3"));
        var reg = cat.GetServiceRegistration("UniqueName_MefSample3");
        Assert.NotNull(reg);

        var obj = cat.GetService<IMefSample>("UniqueName_MefSample3");
        Assert.NotNull(obj);
        Assert.IsAssignableFrom<IMefSample>(obj);
        Assert.Equal(1, MefSample3.InstanceCount);

        ((IDisposable)obj).Dispose();
        Assert.Equal(0, MefSample3.InstanceCount);
    }

    [Fact]
    public void PrivateExportedPartFromMefCatalog_IsNotRegistered()
    {
        using var cat = new ComponentCatalog();
        cat.RegisterComponents(Fixture.MefCatalog);

        // component is available in MefCatalog
        var id = new ImportDefinition(
            def => def.Metadata.ContainsKey("ComponentInterface"),
            "UniqueName_MefSample4",
            ImportCardinality.ExactlyOne, false, false);
        var exports = Fixture.MefCatalog.GetExports(id);
        Assert.NotNull(exports);
        Assert.Equal(1, exports.Count());

        // component is not registered in the dependency injection container
        Assert.False(cat.IsRegistered<IMefSample>("UniqueName_MefSample4"));
    }

    [Fact]
    public void PrivateExportedPartFromFromMefContainer_IsNotRegistered()
    {
        using var cat = new ComponentCatalog();
        cat.RegisterComponents(Fixture.MefContainer);

        // component is available in MefContainer
        var obj = Fixture.MefContainer.GetExport<IMefSample>("UniqueName_MefSample4").Value;
        Assert.NotNull(obj);
        Assert.IsAssignableFrom<MefSample4>(obj);

        // component is not registered in the dependency injection container
        Assert.False(cat.IsRegistered<IMefSample>("UniqueName_MefSample4"));
    }

    [Fact]
    public void InheritedExportFromMefCatalog_IsRegistered()
    {
        using var cat = new ComponentCatalog();
        cat.RegisterComponents(Fixture.MefCatalog);

        Assert.True(cat.IsRegistered<IMefSample5>("UniqueName_MefSample5"));
        var reg = cat.GetServiceRegistration("UniqueName_MefSample5");
        Assert.NotNull(reg);

        var obj = cat.GetService<IMefSample5>("UniqueName_MefSample5");
        Assert.NotNull(obj);
        Assert.IsAssignableFrom<IMefSample5>(obj);
        Assert.Equal(1, MefSample5.InstanceCount);

        ((IDisposable)obj).Dispose();
        Assert.Equal(0, MefSample5.InstanceCount);
    }

    [Fact]
    public void InheritedExportFromFromMefContainer_IsRegistered()
    {
        using var cat = new ComponentCatalog();
        cat.RegisterComponents(Fixture.MefContainer);

        Assert.True(cat.IsRegistered<IMefSample5>("UniqueName_MefSample5"));
        var reg = cat.GetServiceRegistration("UniqueName_MefSample5");
        Assert.NotNull(reg);

        var obj = cat.GetService<IMefSample5>("UniqueName_MefSample5");
        Assert.NotNull(obj);
        Assert.IsAssignableFrom<IMefSample5>(obj);
        Assert.Equal(1, MefSample5.InstanceCount);

        ((IDisposable)obj).Dispose();
        Assert.Equal(0, MefSample5.InstanceCount);
    }

    [Fact]
    public void PrivateInheritedExportFromMefCatalog_IsNotRegistered()
    {
        using var cat = new ComponentCatalog();
        cat.RegisterComponents(Fixture.MefCatalog);

        // component is available in MefCatalog
        var id = new ImportDefinition(
            def => def.Metadata.ContainsKey("ComponentInterface"),
            "UniqueName_MefSample6",
            ImportCardinality.ExactlyOne, false, false);
        var exports = Fixture.MefCatalog.GetExports(id);
        Assert.NotNull(exports);
        Assert.Equal(1, exports.Count());

        // component is not registered in the dependency injection container
        Assert.False(cat.IsRegistered<IMefSample6>("UniqueName_MefSample6"));
    }

    [Fact]
    public void PrivateInheritedExportFromFromMefContainer_IsNotRegistered()
    {
        using var cat = new ComponentCatalog();
        cat.RegisterComponents(Fixture.MefContainer);

        // component is available in MefContainer
        var obj = Fixture.MefContainer.GetExport<IMefSample6>("UniqueName_MefSample6").Value;
        Assert.NotNull(obj);
        Assert.IsAssignableFrom<MefSample6>(obj);

        // component is not registered in the dependency injection container
        Assert.False(cat.IsRegistered<IMefSample6>("UniqueName_MefSample6"));
    }

    [Fact]
    public void ZyanInterfaceFromMefCatalog_IsRegistered()
    {
        using var cat = new ComponentCatalog();
        cat.RegisterComponents(Fixture.MefCatalog);

        Assert.True(cat.IsRegistered<IMefSample7>());
        var reg = cat.GetServiceRegistration(typeof(IMefSample7).FullName);
        Assert.NotNull(reg);

        var obj = cat.GetService<IMefSample7>();
        Assert.NotNull(obj);
        Assert.IsAssignableFrom<IMefSample7>(obj);
        Assert.Equal(1, MefSample7.InstanceCount);

        ((IDisposable)obj).Dispose();
        Assert.Equal(0, MefSample7.InstanceCount);
    }

    [Fact]
    public void ZyanInterfaceFromFromMefContainer_IsRegistered()
    {
        using var cat = new ComponentCatalog();
        cat.RegisterComponents(Fixture.MefContainer);

        Assert.True(cat.IsRegistered<IMefSample7>());
        var reg = cat.GetServiceRegistration(typeof(IMefSample7).FullName);
        Assert.NotNull(reg);

        var obj = cat.GetService<IMefSample7>();
        Assert.NotNull(obj);
        Assert.IsAssignableFrom<IMefSample7>(obj);
        Assert.Equal(1, MefSample7.InstanceCount);

        ((IDisposable)obj).Dispose();
        Assert.Equal(0, MefSample7.InstanceCount);
    }

    [Fact]
    public void NamedZyanInterfaceFromMefCatalog_IsRegistered()
    {
        using var cat = new ComponentCatalog();
        cat.RegisterComponents(Fixture.MefCatalog);

        Assert.True(cat.IsRegistered<IMefSample8>("UniqueName_MefSample8"));
        var reg = cat.GetServiceRegistration("UniqueName_MefSample8");
        Assert.NotNull(reg);

        var obj = cat.GetService<IMefSample8>("UniqueName_MefSample8");
        Assert.NotNull(obj);
        Assert.IsAssignableFrom<IMefSample8>(obj);
        Assert.Equal(1, MefSample8.InstanceCount);

        ((IDisposable)obj).Dispose();
        Assert.Equal(0, MefSample8.InstanceCount);
    }

    [Fact]
    public void NamedZyanInterfaceFromMefContainer_IsRegistered()
    {
        using var cat = new ComponentCatalog();
        cat.RegisterComponents(Fixture.MefContainer);

        Assert.True(cat.IsRegistered<IMefSample8>("UniqueName_MefSample8"));
        var reg = cat.GetServiceRegistration("UniqueName_MefSample8");
        Assert.NotNull(reg);

        var obj = cat.GetService<IMefSample8>("UniqueName_MefSample8");
        Assert.NotNull(obj);
        Assert.IsAssignableFrom<IMefSample8>(obj);
        Assert.Equal(1, MefSample8.InstanceCount);

        ((IDisposable)obj).Dispose();
        Assert.Equal(0, MefSample8.InstanceCount);
    }

    [Fact]
    public void SharedZyanComponentFromMefCatalog_IsRegistered()
    {
        using var cat = new ComponentCatalog();
        cat.RegisterComponents(Fixture.MefCatalog);

        Assert.True(cat.IsRegistered<IMefSample>("UniqueName_MefSample9"));
        var reg = cat.GetServiceRegistration("UniqueName_MefSample9");
        Assert.NotNull(reg);
        Assert.Equal(ServiceLifetime.Singleton, reg.ServiceLifetime);

        var obj = cat.GetService<IMefSample>("UniqueName_MefSample9");
        Assert.NotNull(obj);
        Assert.IsAssignableFrom<IMefSample>(obj);

        // singleton is wrapped in no-op proxy; unwrap for type check
        Assert.Equal(typeof(MefSample9), ProxyUtil.GetUnproxiedType(obj));
        Assert.NotEqual(0, MefSample9.InstanceCount);

        // disposing the DI container must NOT dispose the MEF-owned singleton
        cat.Dispose();
        Assert.NotEqual(0, MefSample9.InstanceCount);
    }

    [Fact]
    public void SharedZyanComponentFromMefContainer_IsRegistered()
    {
        using var cat = new ComponentCatalog();
        cat.RegisterComponents(Fixture.MefContainer);

        Assert.True(cat.IsRegistered<IMefSample>("UniqueName_MefSample9"));
        var reg = cat.GetServiceRegistration("UniqueName_MefSample9");
        Assert.NotNull(reg);
        Assert.Equal(ServiceLifetime.Singleton, reg.ServiceLifetime);

        var obj = cat.GetService<IMefSample>("UniqueName_MefSample9");
        Assert.NotNull(obj);
        Assert.IsAssignableFrom<IMefSample>(obj);
        Assert.Equal(typeof(MefSample9), ProxyUtil.GetUnproxiedType(obj));
        Assert.NotEqual(0, MefSample9.InstanceCount);

        cat.Dispose();
        Assert.NotEqual(0, MefSample9.InstanceCount);
    }

    [Fact]
    public void IEntitySourceFromMefContainer_IsRegisteredAsIs()
    {
        using var cat = new ComponentCatalog();
        cat.RegisterComponents(Fixture.MefContainer);

        Assert.True(cat.IsRegistered<IEntitySource>("UniqueName_MefSample10"));
        var reg = cat.GetServiceRegistration("UniqueName_MefSample10");
        Assert.NotNull(reg);

        var obj = cat.GetService<IEntitySource>("UniqueName_MefSample10");
        Assert.NotNull(obj);
        Assert.IsAssignableFrom<IEntitySource>(obj);
        Assert.Equal(1, MefSample10.InstanceCount);

        ((IDisposable)obj).Dispose();
        Assert.Equal(0, MefSample10.InstanceCount);
    }

    [Fact]
    public void IObjectSourceFromMefContainer_IsRegisteredAsIs()
    {
        using var cat = new ComponentCatalog();
        cat.RegisterComponents(Fixture.MefContainer);

        Assert.True(cat.IsRegistered<IObjectSource>("UniqueName_MefSample11"));
        var reg = cat.GetServiceRegistration("UniqueName_MefSample11");
        Assert.NotNull(reg);

        var obj = cat.GetService<IObjectSource>("UniqueName_MefSample11");
        Assert.NotNull(obj);
        Assert.IsAssignableFrom<IObjectSource>(obj);
        Assert.Equal(1, MefSample11.InstanceCount);

        ((IDisposable)obj).Dispose();
        Assert.Equal(0, MefSample11.InstanceCount);
    }

    [Fact]
    public void MixedComponent_IsRegistered()
    {
        using var cat = new ComponentCatalog();
        cat.RegisterComponents(Fixture.MefContainer);

        Assert.True(cat.IsRegistered<IMefSample12>("UniqueName_MefSample12"));
        var reg = cat.GetServiceRegistration("UniqueName_MefSample12");
        Assert.NotNull(reg);

        var obj = cat.GetService<IMefSample12>("UniqueName_MefSample12");
        Assert.NotNull(obj);
        Assert.IsAssignableFrom<IMefSample12>(obj);

        ((IDisposable)obj).Dispose();
    }

    [Fact]
    public void ZyanComponentWithSharedPolicyAttribute_IsRegisteredAsSingleton()
    {
        using var cat = new ComponentCatalog();
        cat.RegisterComponents(Fixture.MefCatalog);

        Assert.True(cat.IsRegistered<IMefSample>("UniqueName_MefSample13"));
        var reg = cat.GetServiceRegistration("UniqueName_MefSample13");
        Assert.NotNull(reg);
        Assert.Equal(ServiceLifetime.Singleton, reg.ServiceLifetime);

        var obj = cat.GetService<IMefSample>("UniqueName_MefSample13");
        Assert.NotNull(obj);
        Assert.IsAssignableFrom<IMefSample>(obj);

        // need the real instance to read/write Guid
        var realObj = ProxyUtil.GetUnproxiedInstance(obj);
        Assert.IsType<MefSample13>(realObj);
        var ms13 = (MefSample13)realObj;
        var guid = ms13.Guid;

        cat.Dispose();
        Assert.Equal(guid, ms13.Guid);
    }

    public class MefServerFixture : IDisposable
    {
        public ComposablePartCatalog MefCatalog { get; }

        public CompositionContainer MefContainer { get; }

        public MefServerFixture()
        {
            MefCatalog = new AssemblyCatalog(typeof(MefServerTests).Assembly);
            MefContainer = new CompositionContainer(MefCatalog);
        }

        public void Dispose() => MefContainer.Dispose();
    }
}