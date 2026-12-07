using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.ComponentModel.Composition.Hosting;
using CoreRemoting;
using CoreRemoting.Channels.Null;
using CoreRemoting.ClassicRemotingApi;
using Xunit;
using Zyan.Communication;
using Zyan.Communication.Composition;
using Zyan.Tests.Tools;

namespace Zyan.Tests;

/// <summary>
/// Test class for client-side MEF integration.
/// </summary>
public class MefClientTests : TestBase
{
    public interface IMefClientSample
    {
        string GetVersion();

        T GetValue<T>(string value);

        T Echo<T>(T value);

        void Throw(string message);
    }

    public class MefClientSample : IMefClientSample
    {
        public const string Version = "1.2.3.4";

        public string GetVersion() => Version;

        public T GetValue<T>(string value) => (T)(object)Convert.ChangeType(value, typeof(T));

        public T Echo<T>(T value) => value;

        public void Throw(string message) => throw new InvalidOperationException(message);
    }

    public class MefClientSample2 : IMefClientSample
    {
        public const string Version = "5.6.7.8";

        public string GetVersion() => Version;

        public T GetValue<T>(string value) => (T)(object)Convert.ChangeType(value.Substring(0, 1), typeof(T));

        public T Echo<T>(T value) => value;

        public void Throw(string message) => throw new InvalidOperationException(message);
    }

    public class MefClientConsumer
    {
        [Import]
        public IMefClientSample Sample { get; set; }

        [Import("AnotherComponent")]
        public IMefClientSample Sample2 { get; set; }
    }

    public class MefClientConsumerMany
    {
        [ImportMany]
        public IEnumerable<IMefClientSample> Samples { get; set; }
    }

    public class MefClientConsumerMissingImport
    {
        [Import("Nonexistent")]
        public IMefClientSample Sample { get; set; }
    }

    protected override ZyanComponentHostConfig HostConfig => Set(base.HostConfig, c =>
    {
        c.Channel = new NullServerChannel();
    });

    protected override ZyanConnectionConfig ConnConfig => Set(base.ConnConfig, c =>
    {
        c.Channel = new NullClientChannel();
    });

    private ZyanComponentHost CreateHost() =>
        new ZyanComponentHost(HostConfig)
            .RegisterComponent<IMefClientSample, MefClientSample>()
            .RegisterComponent<IMefClientSample, MefClientSample2>("AnotherComponent");

    private static CompositionContainer CreateContainer(ZyanConnection conn) =>
        new(new ZyanCatalog(conn));

    [Fact]
    public void MefClientSample_IsDiscovered()
    {
        using var host = CreateHost();
        using var conn = new ZyanConnection(ConnConfig);
        using var container = CreateContainer(conn);

        var consumer = new MefClientConsumer();
        container.ComposeParts(consumer);

        Assert.NotNull(consumer.Sample);
        Assert.True(RemotingServices.IsTransparentProxy(consumer.Sample));
        Assert.IsAssignableFrom<IMefClientSample>(consumer.Sample);

        Assert.Equal(MefClientSample.Version, consumer.Sample.GetVersion());
        Assert.Equal(98765, consumer.Sample.GetValue<int>("98765"));
    }

    [Fact]
    public void MefClientSample2_IsDiscovered()
    {
        using var host = CreateHost();
        using var conn = new ZyanConnection(ConnConfig);
        using var container = CreateContainer(conn);

        var consumer = new MefClientConsumer();
        container.ComposeParts(consumer);

        Assert.NotNull(consumer.Sample2);
        Assert.True(RemotingServices.IsTransparentProxy(consumer.Sample2));
        Assert.IsAssignableFrom<IMefClientSample>(consumer.Sample2);

        Assert.Equal(MefClientSample2.Version, consumer.Sample2.GetVersion());
        Assert.Equal(9, consumer.Sample2.GetValue<int>("98765"));
    }

    [Fact]
    public void GenericMethod_WorksForDifferentTypes()
    {
        using var host = CreateHost();
        using var conn = new ZyanConnection(ConnConfig);
        using var container = CreateContainer(conn);

        var consumer = new MefClientConsumer();
        container.ComposeParts(consumer);

        Assert.Equal("hello", consumer.Sample.Echo("hello"));
        Assert.Equal(42, consumer.Sample.Echo(42));
        Assert.Equal(3.14, consumer.Sample.Echo(3.14));

        var dt = new DateTime(2024, 1, 15, 10, 30, 0, DateTimeKind.Utc);
        Assert.Equal(dt, consumer.Sample.Echo(dt));

        var guid = Guid.NewGuid();
        Assert.Equal(guid, consumer.Sample.Echo(guid));
    }

    [Fact]
    public void ImportMany_CollectsMatchingContractExports()
    {
        using var host = CreateHost();
        using var conn = new ZyanConnection(ConnConfig);
        using var container = CreateContainer(conn);

        var consumer = new MefClientConsumerMany();
        container.ComposeParts(consumer);

        // Only the unnamed registration matches the contract name of IMefClientSample;
        // the named "AnotherComponent" export uses a different contract name.
        var sample = Assert.Single(consumer.Samples);
        Assert.Equal(MefClientSample.Version, sample.GetVersion());
    }

    [Fact]
    public void ServerException_ReachesClientThroughMefProxy()
    {
        using var host = CreateHost();
        using var conn = new ZyanConnection(ConnConfig);
        using var container = CreateContainer(conn);

        var consumer = new MefClientConsumer();
        container.ComposeParts(consumer);

        var ex = Assert.Throws<RemoteInvocationException>(() =>
            consumer.Sample.Throw("boom"));

        Assert.NotNull(ex);
        Assert.IsType<RemoteInvocationException>(ex);
        Assert.Contains("boom", ex.Message);

        var ix = ex.InnerException;
        Assert.NotNull(ix);
        Assert.IsType<InvalidOperationException>(ix);
        Assert.Equal("boom", ix.Message);
    }

    [Fact]
    public void MissingImport_ThrowsCompositionException()
    {
        using var host = CreateHost();
        using var conn = new ZyanConnection(ConnConfig);
        using var container = CreateContainer(conn);

        var consumer = new MefClientConsumerMissingImport();
        Assert.ThrowsAny<CompositionException>(() => container.ComposeParts(consumer));
    }
}