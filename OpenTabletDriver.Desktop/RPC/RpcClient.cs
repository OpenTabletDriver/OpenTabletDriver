using System;
using System.Diagnostics.CodeAnalysis;
using System.IO.Pipes;
using System.Threading.Tasks;
using Nerdbank.JsonRpc;
using Nerdbank.Streams;

namespace OpenTabletDriver.Desktop.RPC
{
    public class RpcClient<T> : IDisposable, IAsyncDisposable where T : class
    {
        private readonly string pipeName;
        private NamedPipeClientStream? stream;

        public T? Instance { private set; get; }

        private JsonRpc? _rpc;

        [MemberNotNullWhen(true, nameof(Instance))]
        public bool IsConnected => Instance != null && _rpc is { IsDisposed: false };

        public event EventHandler? Connected;
        public event EventHandler? Disconnected;

        public RpcClient(string pipeName)
        {
            this.pipeName = pipeName;
        }

        public async Task Connect()
        {
            this.stream = GetStream();
            await this.stream.ConnectAsync();

            var channel = new JsonRpcMessagePackChannel(stream.UsePipe(), Helpers.DefaultSerializer);
            _rpc = new JsonRpc(channel);

            this.Instance = this._rpc.Attach<T>();
            _rpc.Start();

            OnConnected();
        }

        protected virtual void OnConnected()
        {
            this.Connected?.Invoke(this, EventArgs.Empty);
        }

        // FIXME: This isn't wired up
        protected virtual void OnDisconnected()
        {
            this.Disconnected?.Invoke(this, EventArgs.Empty);
        }

        private NamedPipeClientStream GetStream()
        {
            return new NamedPipeClientStream(
                ".",
                this.pipeName,
                PipeDirection.InOut,
                PipeOptions.Asynchronous | PipeOptions.WriteThrough | PipeOptions.CurrentUserOnly
            );
        }

        #region IDisposable

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                _rpc?.Dispose();
                stream?.Dispose();
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual async ValueTask DisposeAsyncCore()
        {
            _rpc?.Dispose();
            if (stream != null) await stream.DisposeAsync();
        }

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            await DisposeAsyncCore();
            GC.SuppressFinalize(this);
        }

        #endregion
    }
}
