using System;
using System.ComponentModel.Composition;
using System.ComponentModel.Composition.Hosting;
using System.Reflection;
using CoreRemoting;
using CoreRemoting.Channels.Null;
using Xunit;
using Zyan.Communication;
using Zyan.Communication.Composition;

namespace Zyan.Tests;

/// <summary>
/// End-to-end tests where MEF acts as the composition layer between server and client.
/// Server-side components are exported via standard MEF attributes (no Zyan dependency),
/// registered into Zyan via <see cref="IContainerMefExtensions.RegisterComponents"/>,
/// and consumed on the client side through <see cref="ZyanCatalog"/>.
/// </summary>
public class MefEndToEndTests : TestBase
{
    public interface ICalculator
    {
        int Add(int a, int b);

        T Echo<T>(T value);

        void Throw(string message);
    }

    public interface IStringFormatter
    {
        string Format(string value);
    }

    [Export(typeof(ICalculator))]
    [ExportMetadata("ComponentInterface", typeof(ICalculator))]
    public class Calculator : ICalculator
    {
        public int Add(int a, int b) => a + b;

        public T Echo<T>(T value) => value;

        public void Throw(string message) => throw new InvalidOperationException(message);
    }

    [Export("V2", typeof(ICalculator))]
    [ExportMetadata("ComponentInterface", typeof(ICalculator))]
    public class CalculatorV2 : ICalculator
    {
        public int Add(int a, int b) => (a + b) * 10;

        public T Echo<T>(T value) => value;

        public void Throw(string message) => throw new InvalidOperationException("V2: " + message);
    }

    [Export(typeof(IStringFormatter))]
    [ExportMetadata("ComponentInterface", typeof(IStringFormatter))]
    public class StringFormatter : IStringFormatter
    {
        public string Format(string value) => $"[{value}]";
    }

    public class ClientApp
    {
        [Import]
        public ICalculator Calculator { get; set; }

        [Import]
        public IStringFormatter Formatter { get; set; }
    }

    public class ClientAppNamed
    {
        [Import("V2")]
        public ICalculator Calculator { get; set; }
    }

    protected override ZyanComponentHostConfig HostConfig => Set(base.HostConfig, c =>
    {
        c.Channel = new NullServerChannel();
    });

    protected override ZyanConnectionConfig ConnConfig => Set(base.ConnConfig, c =>
    {
        c.Channel = new NullClientChannel();
    });

    /// <summary>
    /// Wires up the full pipeline: MEF catalog → Zyan host (server),
    /// Zyan connection → Zyan catalog → MEF container (client).
    /// Owns and disposes every disposable resource it creates.
    /// </summary>
    private sealed class Bootstrap : IDisposable
    {
        public ZyanComponentHost Host { get; }
        public CompositionContainer ServerMefContainer { get; }
        public ZyanConnection Connection { get; }
        public CompositionContainer ClientMefContainer { get; }

        public Bootstrap(ZyanComponentHostConfig hostConfig, ZyanConnectionConfig connConfig, Assembly assembly)
        {
            var catalog = new AssemblyCatalog(assembly);
            ServerMefContainer = new CompositionContainer(catalog);

            Host = new ZyanComponentHost(hostConfig);
            Host.RegisterComponents(catalog, ServerMefContainer);

            Connection = new ZyanConnection(connConfig);
            ClientMefContainer = new CompositionContainer(new ZyanCatalog(Connection));
        }

        public void Dispose()
        {
            ClientMefContainer.Dispose();
            Connection.Dispose();
            Host.Dispose();
            ServerMefContainer.Dispose();
        }
    }

    private Bootstrap CreateBootstrap() =>
        new(HostConfig, ConnConfig, typeof(MefEndToEndTests).Assembly);

    [Fact]
    public void SimpleCall_WorksAcrossBoundary()
    {
        using var boot = CreateBootstrap();

        var app = new ClientApp();
        boot.ClientMefContainer.ComposeParts(app);

        Assert.NotNull(app.Calculator);
        Assert.NotNull(app.Formatter);

        Assert.Equal(5, app.Calculator.Add(2, 3));
        Assert.Equal("[hello]", app.Formatter.Format("hello"));
    }

    [Fact]
    public void GenericMethod_WorksAcrossBoundary()
    {
        using var boot = CreateBootstrap();

        var app = new ClientApp();
        boot.ClientMefContainer.ComposeParts(app);

        Assert.Equal("test", app.Calculator.Echo("test"));
        Assert.Equal(42, app.Calculator.Echo(42));
        Assert.Equal(3.14, app.Calculator.Echo(3.14));
    }

    [Fact]
    public void ServerException_ReachesClientThroughMef()
    {
        using var boot = CreateBootstrap();

        var app = new ClientApp();
        boot.ClientMefContainer.ComposeParts(app);

        var ex = Assert.Throws<RemoteInvocationException>(() =>
            app.Calculator.Throw("boom"));

        Assert.NotNull(ex);
        Assert.IsType<RemoteInvocationException>(ex);
        Assert.Contains("boom", ex.Message);

        var ix = ex.InnerException;
        Assert.NotNull(ix);
        Assert.IsType<InvalidOperationException>(ix);
        Assert.Equal("boom", ix.Message);
    }

    [Fact]
    public void NamedExport_IsResolvedByNameAcrossBoundary()
    {
        using var boot = CreateBootstrap();

        var app = new ClientAppNamed();
        boot.ClientMefContainer.ComposeParts(app);

        Assert.NotNull(app.Calculator);
        Assert.Equal(50, app.Calculator.Add(2, 3));
    }
}
