using System;
using System.ComponentModel.Composition;
using System.ComponentModel.Composition.Hosting;
using System.Runtime.Remoting;
using CoreRemoting.Channels.Null;
using CoreRemoting.ClassicRemotingApi;
using Xunit;
using Zyan.Communication;
using Zyan.Communication.Composition;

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
    }

    public class MefClientSample : IMefClientSample
    {
        public const string Version = "1.2.3.4";

        public string GetVersion() => Version;

        public T GetValue<T>(string value) => (T)(object)Convert.ChangeType(value, typeof(T));
    }

    public class MefClientSample2 : IMefClientSample
    {
        public const string Version = "5.6.7.8";

        public string GetVersion() => Version;

        public T GetValue<T>(string value) => (T)(object)Convert.ChangeType(value.Substring(0, 1), typeof(T));
    }

    public class MefClientConsumer
    {
        [Import]
        public IMefClientSample Sample { get; set; }

        [Import("AnotherComponent")]
        public IMefClientSample Sample2 { get; set; }
    }

    protected override ZyanComponentHostConfig HostConfig =>
        Set(base.HostConfig, c =>
        {
            c.Channel = new NullServerChannel();
        });

    protected override ZyanConnectionConfig ConnConfig =>
        Set(base.ConnConfig, c =>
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
        var container = CreateContainer(conn);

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
        var container = CreateContainer(conn);

        var consumer = new MefClientConsumer();
        container.ComposeParts(consumer);

        Assert.NotNull(consumer.Sample2);
        Assert.True(RemotingServices.IsTransparentProxy(consumer.Sample2));
        Assert.IsAssignableFrom<IMefClientSample>(consumer.Sample2);

        Assert.Equal(MefClientSample2.Version, consumer.Sample2.GetVersion());
        Assert.Equal(9, consumer.Sample2.GetValue<int>("98765"));
    }
}
