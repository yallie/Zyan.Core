using System;
using System.Threading.Tasks;
using CoreRemoting;
using CoreRemoting.Serialization.Binary;
using CoreRemoting.Toolbox;

namespace Zyan.Communication;

/// <summary>
/// Maintains a connection to a Zyan component host.
/// </summary>
public class ZyanConnection : IDisposable, IAsyncDisposable
{
    internal ZyanConnectionConfig Config { get; set; }

    public RemotingClient RemotingClient { get; private set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="ZyanConnection"/> class.
    /// </summary>
    public ZyanConnection(ZyanConnectionConfig config = null)
    {
        Config = config ?? new ZyanConnectionConfig();
        Config.Serializer = Config.Serializer ?? new BinarySerializerAdapter();
        Config.ProxyBuilder = Config.ProxyBuilder ?? new ZyanProxyBuilder(this);

        RemotingClient = new RemotingClient(Config);
        RemotingClient.AfterConnect += RemotingClient_AfterConnect;
        RemotingClient.AfterDisconnect += RemotingClient_AfterDisconnect;
        RemotingClient.Reconnected += RemotingClient_Reconnected;
        if (Config.AutoConnect)
        {
            RemotingClient.Connect();
        }
    }

    /// <summary>
    /// Connects to the remote server.
    /// </summary>
    public void Connect() => RemotingClient.Connect();

    /// <summary>
    /// Connects to the remote server asynchronously.
    /// </summary>
    public Task ConnectAsync() => RemotingClient.ConnectAsync();

    /// <summary>
    /// Disconnects from the remote server.
    /// </summary>
    public void Disconnect(bool quiet = false) => RemotingClient.Disconnect(quiet);

    /// <summary>
    /// Disconnects from the remote server asynchronously.
    /// </summary>
    public Task DisconnectAsync(bool quiet = false) => RemotingClient.DisconnectAsync(quiet);

    private void RemotingClient_AfterConnect() => AfterConnect?.Invoke();

    private void RemotingClient_AfterDisconnect() => AfterDisconnect?.Invoke();

    private void RemotingClient_Reconnected(object sender, ReconnectedEventArgs args) =>
        Reconnected?.Invoke(this, args);

    /// <summary>
    /// Occurs after client is connected.
    /// </summary>
    public event Action AfterConnect;

    /// <summary>
    /// Occurs after the client is disconnected.
    /// </summary>
    public event Action AfterDisconnect;

    /// <summary>
    /// Occurs when connection is restored.
    /// </summary>
    public event EventHandler<ReconnectedEventArgs> Reconnected;

    /// <summary>
    /// Releases the resources asynchronously.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        RemotingClient.Reconnected -= RemotingClient_Reconnected;
        RemotingClient.AfterDisconnect -= RemotingClient_AfterDisconnect;
        RemotingClient.AfterConnect -= RemotingClient_AfterConnect;

        await RemotingClient.DisposeAsync()
            .ConfigureAwait(false);

        // work around the race condition in WatsonTcp's
        // see: https://github.com/dotnet/WatsonTcp/issues/303
        System.Threading.Thread.Sleep(10);
    }

    /// <summary>
    /// Releases the resources.
    /// </summary>
    public void Dispose() => DisposeAsync().JustWait();

    /// <summary>
    /// Creates a local proxy object of a specified remote component.
    /// </summary>
    /// <typeparam name="T">Remote component interface type</typeparam>
    /// <param name="uniqueName">Unique component name</param>
    /// <returns>Proxy</returns>
    public T CreateProxy<T>(string uniqueName = "") =>
        RemotingClient.CreateProxy<T>(uniqueName);

    /// <summary>
    /// Shuts down the proxy and disconnects its event handlers from server.
    /// </summary>
    /// <param name="proxy">Proxy to disconnect.</param>
    public void ShutdownProxy(object proxy) =>
        RemotingClient.ShutdownProxy(proxy);

    /// <summary>
    /// Creates a service invoker that provides access to remoting
    /// services without generating a proxy.
    /// </summary>
    /// <typeparam name="T">Remote component interface type</typeparam>
    /// <param name="uniqueName">Unique component name</param>
    /// <returns>Service invoker</returns>
    public IServiceInvoker<T> CreateInvoker<T>(string uniqueName = "") where T: class =>
        RemotingClient.CreateInvoker<T>(uniqueName);
}