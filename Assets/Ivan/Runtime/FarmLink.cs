using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Ivan.Recovery
{
    // One bounded, ordered channel in each direction. Unity objects stay on the main thread.
    public sealed class FarmLink : IDisposable
    {
        public sealed class Peer : IDisposable
        {
            readonly TcpClient socket;
            readonly BlockingCollection<string> outgoing = new(256);
            readonly ConcurrentQueue<string> incoming = new();
            volatile bool closed;
            public bool Closed => closed;
            public Peer(TcpClient client)
            {
                socket = client;
                socket.NoDelay = true;
                var stream = socket.GetStream();
                Task.Run(() => Read(stream));
                Task.Run(() => Write(stream));
            }
            void Read(NetworkStream stream)
            {
                try
                {
                    using var reader = new BinaryReader(stream, Encoding.UTF8, true);
                    while (!closed)
                    {
                        int n = reader.ReadInt32();
                        if (n < 1 || n > 1048576 || incoming.Count >= 512)
                            break;
                        byte[] bytes = reader.ReadBytes(n);
                        if (bytes.Length != n)
                            break;
                        incoming.Enqueue(Encoding.UTF8.GetString(bytes));
                    }
                }
                catch (IOException)
                {
                }
                catch (ObjectDisposedException)
                {
                }
                finally
                {
                    Dispose();
                }
            }
            void Write(NetworkStream stream)
            {
                try
                {
                    using var writer = new BinaryWriter(stream, Encoding.UTF8, true);
                    foreach (var msg in outgoing.GetConsumingEnumerable())
                    {
                        var bytes = Encoding.UTF8.GetBytes(msg);
                        writer.Write(bytes.Length);
                        writer.Write(bytes);
                    }
                }
                catch (IOException)
                {
                }
                catch (ObjectDisposedException)
                {
                }
                finally
                {
                    Dispose();
                }
            }
            public bool Receive(out string msg) => incoming.TryDequeue(out msg);
            public void Send(string msg)
            {
                if (closed)
                    return;
                try
                {
                    if (!outgoing.TryAdd(msg))
                        Dispose();
                }
                catch (InvalidOperationException)
                {
                }
            }
            public void Dispose()
            {
                lock (socket)
                {
                    if (closed)
                        return;
                    closed = true;
                    outgoing.CompleteAdding();
                    socket.Close();
                }
            }
        }
        TcpListener listener;
        public void Listen(int port)
        {
            listener = new TcpListener(IPAddress.Any, port);
            listener.Start(4);
        }
        public Peer Accept() => listener != null && listener.Pending() ? new Peer(listener.AcceptTcpClient())
                                                                       : null;
        public static async Task<Peer> Join(string address, int port)
        {
            var client = new TcpClient();
            try
            {
                var connect = client.ConnectAsync(address, port);
                if (await Task.WhenAny(connect, Task.Delay(5000)) != connect)
                    throw new IOException("Host timed out");
                await connect;
                return new Peer(client);
            }
            catch
            {
                client.Close();
                throw;
            }
        }
        public void Dispose() => listener?.Stop();
    }
}
