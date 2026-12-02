using System;
using System.ComponentModel.Composition;
using System.ComponentModel.Composition.Hosting;
using System.Runtime.Remoting;
using Xunit;
using Zyan.Communication;
using Zyan.Communication.Composition;
using Zyan.Communication.Protocols.Ipc;

namespace Zyan.Tests;

/// <summary>
/// Test class for client-side MEF integration.
/// </summary>
public class MefClientTests : IClassFixture<MefClientTests.MefClientFixture>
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

    private readonly MefClientFixture _fixture;

    public MefClientTests(MefClientFixture fixture) => _fixture = fixture;

    [Fact]
    public void MefClientSample_IsDiscovered()
    {
        var consumer = new MefClientConsumer();
        _fixture.MefContainer.ComposeParts(consumer);

        Assert.NotNull(consumer.Sample);
        Assert.True(RemotingServices.IsTransparentProxy(consumer.Sample));
        Assert.IsAssignableFrom<IMefClientSample>(consumer.Sample);

        Assert.Equal(MefClientSample.Version, consumer.Sample.GetVersion());
        Assert.Equal(98765, consumer.Sample.GetValue<int>("98765"));
    }

    [Fact]
    public void MefClientSample2_IsDiscovered()
    {
        var consumer = new MefClientConsumer();
        _fixture.MefContainer.ComposeParts(consumer);

        Assert.NotNull(consumer.Sample2);
        Assert.True(RemotingServices.IsTransparentProxy(consumer.Sample2));
        Assert.IsAssignableFrom<IMefClientSample>(consumer.Sample2);

        Assert.Equal(MefClientSample2.Version, consumer.Sample2.GetVersion());
        Assert.Equal(9, consumer.Sample2.GetValue<int>("98765"));
    }

    public class MefClientFixture : IDisposable
    {
        public ZyanComponentHost ZyanHost { get; }
        public ZyanConnection ZyanConnection { get; }
        public CompositionContainer MefContainer { get; }

        public MefClientFixture()
        {
            var serverSetup = new IpcBinaryServerProtocolSetup("MefClientTest");
            ZyanHost = new ZyanComponentHost("MefClientServer", serverSetup);
            ZyanHost.RegisterComponent<IMefClientSample, MefClientSample>();
            ZyanHost.RegisterComponent<IMefClientSample, MefClientSample2>("AnotherComponent");

            ZyanConnection = new ZyanConnection("ipc://MefClientTest/MefClientServer");
            var catalog = new ZyanCatalog(ZyanConnection);
            MefContainer = new CompositionContainer(catalog);
        }

        public void Dispose()
        {
            ZyanConnection?.Dispose();
            ZyanHost?.Dispose();
        }
    }
}