using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.ComponentModel.Composition.Hosting;
using System.Linq;
using System.Linq.Expressions;
using System.Text.RegularExpressions;
using CoreRemoting.Channels.Null;
using Xunit;
using Zyan.Communication;
using Zyan.Communication.Composition;
using Zyan.InterLinq;
using Zyan.Tests.Tools;

namespace Zyan.Tests;

/// <summary>
/// End-to-end tests for LINQ/queryable integration where MEF is the composition layer.
/// Server components are exported via standard MEF attributes, registered into Zyan via
/// <see cref="IContainerMefExtensions.RegisterComponents"/>, and consumed on the client
/// side through <see cref="ZyanCatalog"/>.
/// </summary>
public class MefLinqEndToEndTests : TestBase
{
    // ---------- server-side exports (no Zyan dependency) ----------

    [Export("MefLinqGreeting", typeof(IObjectSource))]
    [ExportMetadata("ComponentInterface", typeof(IObjectSource))]
    public class MefLinqGreetingSource : IObjectSource
    {
        private readonly IObjectSource inner = new SampleObjectSource(["Hello", "World!"]);
        public IEnumerable<T> Get<T>() where T : class => inner.Get<T>();
    }

    [Export("MefLinqSample7", typeof(IObjectSource))]
    [ExportMetadata("ComponentInterface", typeof(IObjectSource))]
    public class MefLinqSample7Source : IObjectSource
    {
        private readonly IObjectSource inner = new SampleObjectSource();
        public IEnumerable<T> Get<T>() where T : class => inner.Get<T>();
    }

    [Export("MefLinqDb", typeof(IEntitySource))]
    [ExportMetadata("ComponentInterface", typeof(IEntitySource))]
    public class MefLinqDbSource : IEntitySource
    {
        private readonly IEntitySource inner = new DataWrapper();
        public IQueryable<T> Get<T>() where T : class => inner.Get<T>();
    }

    [Export("MefLinqMethod", typeof(ISampleMethodSource))]
    [ExportMetadata("ComponentInterface", typeof(ISampleMethodSource))]
    public class MefLinqMethodSource : ISampleMethodSource
    {
        private readonly ISampleMethodSource inner = new SampleMethodSource();
        public IQueryable<T> GetTable<T>() where T : class => inner.GetTable<T>();
    }

    [Export("MefLinqExpression", typeof(RpcTests.IExpressionService))]
    [ExportMetadata("ComponentInterface", typeof(RpcTests.IExpressionService))]
    public class MefLinqExpressionService : RpcTests.IExpressionService
    {
        public string CompileAndExecuteExpression(Expression<Func<string, string>> ex, string data)
            => ex.Compile()(data);

        public Expression ProcessExpression(Expression<Action<string>> ex, string data)
            => Expression.Invoke(ex, Expression.Constant(data));

        public IEnumerable<T> GetList<T>() where T : class, new()
        {
            foreach (var _ in Enumerable.Range(1, 10))
            {
                yield return new T();
            }
        }

        public IQueryable<T> Query<T>() where T : class, new()
            => Enumerable.Range(1, 5).Select(_ => new T()).ToArray().AsQueryable();
    }

    // ---------- client-side consumer ----------

    public class ClientApp
    {
        [Import("MefLinqGreeting")]
        public IObjectSource Greeting { get; set; }

        [Import("MefLinqSample7")]
        public IObjectSource Sample7 { get; set; }

        [Import("MefLinqDb")]
        public IEntitySource Db { get; set; }

        [Import("MefLinqMethod")]
        public ISampleMethodSource Method { get; set; }

        [Import("MefLinqExpression")]
        public RpcTests.IExpressionService Expression { get; set; }
    }

    // ---------- bootstrap ----------

    protected override ZyanComponentHostConfig HostConfig => Set(base.HostConfig, c =>
    {
        c.Channel = new NullServerChannel();
    });

    protected override ZyanConnectionConfig ConnConfig => Set(base.ConnConfig, c =>
    {
        c.Channel = new NullClientChannel();
    });

    /// <summary>
    /// Wires up the full pipeline: TypeCatalog (only our LINQ sources) → Zyan host,
    /// Zyan connection → ZyanCatalog → client CompositionContainer.
    /// TypeCatalog is used instead of AssemblyCatalog to avoid pulling unrelated
    /// [Export] classes from other test classes into this pipeline.
    /// </summary>
    private sealed class Bootstrap : IDisposable
    {
        public ZyanComponentHost Host { get; }
        public CompositionContainer ServerMefContainer { get; }
        public ZyanConnection Connection { get; }
        public CompositionContainer ClientMefContainer { get; }

        public Bootstrap(ZyanComponentHostConfig hostConfig, ZyanConnectionConfig connConfig)
        {
            var catalog = new TypeCatalog(
                typeof(MefLinqGreetingSource),
                typeof(MefLinqSample7Source),
                typeof(MefLinqDbSource),
                typeof(MefLinqMethodSource),
                typeof(MefLinqExpressionService));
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

    private Bootstrap CreateBootstrap() => new(HostConfig, ConnConfig);

    private static ClientApp CreateClient(Bootstrap boot)
    {
        var app = new ClientApp();
        boot.ClientMefContainer.ComposeParts(app);
        return app;
    }

    // ---------- tests ----------

    [Fact]
    public void Linq_ObjectSource_Queryable_WorksThroughMef()
    {
        using var boot = CreateBootstrap();
        var app = CreateClient(boot);

        var query =
            from s in app.Greeting.Get<string>()
            where s.EndsWith("!")
            select s;

        Assert.Equal("World!", query.FirstOrDefault());
    }

    [Fact]
    public void Linq_SingleCall_ObjectSource_WorksThroughMef()
    {
        using var boot = CreateBootstrap();
        var app = CreateClient(boot);

        var query =
            from s in app.Sample7.Get<string>()
            where Regex.IsMatch(s, "[nyg]$")
            select s;

        Assert.Equal("brown lazy dog", string.Join(" ", query.ToArray()));
    }

    [Fact]
    public void Linq_EntitySource_WorksThroughMef()
    {
        using var boot = CreateBootstrap();
        var app = CreateClient(boot);

        var query =
            from s in app.Db.Get<SampleEntity>()
            where Regex.IsMatch(s.FirstName, "[rt]$")
            select s.LastName;

        var result = string.Join(" ", query.ToArray());
        Assert.Equal(
            "Einstein Friedmann Kapitsa Oppenheimer Compton Lawrence Wilson Kurchatov",
            result);
    }

    [Fact]
    public void Linq_MixedMethodSource_WorksThroughMef()
    {
        using var boot = CreateBootstrap();
        var app = CreateClient(boot);

        var query =
            from s in app.Method.GetTable<string>()
            where Regex.IsMatch(s, "[nyg]$")
            select s;

        Assert.Equal("brown lazy dog", string.Join(" ", query.ToArray()));
    }

    [Fact]
    public void Linq_ExpressionParameter_WorksThroughMef()
    {
        using var boot = CreateBootstrap();
        var app = CreateClient(boot);

        Expression<Func<string, string>> ex = s => s.ToLower() + "-" + s.ToUpper();
        Assert.Equal("ru-RU", app.Expression.CompileAndExecuteExpression(ex, "Ru"));
    }

    [Fact]
    public void Linq_Queryable_WorksThroughMef()
    {
        using var boot = CreateBootstrap();
        var app = CreateClient(boot);

        Assert.Equal(5, app.Expression.Query<RpcTests.RandomValue>().Count());
    }
}
