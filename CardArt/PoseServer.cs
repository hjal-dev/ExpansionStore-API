using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace ExpansionStore.CardArt
{
    public class PoseServer
    {
        public const string GONE = "gone";

        private readonly TcpListener _listener = new TcpListener(IPAddress.Loopback, 0);
        private readonly ConcurrentQueue<string> _lines = new ConcurrentQueue<string>();
        private readonly BlockingCollection<byte[]> _outgoing = new BlockingCollection<byte[]>();
        private volatile TcpClient _client;
        private volatile bool _stopped;

        public PoseServer()
        {
            Token = Guid.NewGuid().ToString("N");
            _listener.Start();
            Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
            StartThread(Accept);
            StartThread(Write);
        }

        public int Port { get; private set; }

        public string Token { get; private set; }

        public bool TryTake(out string line)
        {
            return _lines.TryDequeue(out line);
        }

        public void SendText(string json)
        {
            Send(0, 0, 0, Encoding.UTF8.GetBytes(json));
        }

        public void SendFrame(int width, int height, int milliseconds, byte[] pixels)
        {
            Send(width, height, milliseconds, pixels);
        }

        public void Stop()
        {
            if (_stopped)
            {
                return;
            }

            _stopped = true;
            _listener.Stop();
            TcpClient client = _client;
            if (client != null)
            {
                client.Close();
            }
            _outgoing.CompleteAdding();
        }

        private static void StartThread(ThreadStart work)
        {
            Thread thread = new Thread(work);
            thread.IsBackground = true;
            thread.Start();
        }

        private void Send(int width, int height, int milliseconds, byte[] content)
        {
            if (_stopped || _client == null)
            {
                return;
            }

            byte[] message = new byte[16 + content.Length];
            BitConverter.GetBytes(width).CopyTo(message, 0);
            BitConverter.GetBytes(height).CopyTo(message, 4);
            BitConverter.GetBytes(milliseconds).CopyTo(message, 8);
            BitConverter.GetBytes(content.Length).CopyTo(message, 12);
            Buffer.BlockCopy(content, 0, message, 16, content.Length);
            _outgoing.Add(message);
        }

        private void Accept()
        {
            while (!_stopped)
            {
                try
                {
                    using (TcpClient client = _listener.AcceptTcpClient())
                    {
                        client.NoDelay = true;
                        Serve(client);
                    }
                }
                catch (Exception error)
                    when (error is IOException
                        || error is SocketException
                        || error is ObjectDisposedException
                        || error is InvalidOperationException
                    )
                {
                    if (!_stopped)
                    {
                        Thread.Sleep(100);
                    }
                }
            }
        }

        private void Serve(TcpClient client)
        {
            using (StreamReader reader = new StreamReader(client.GetStream(), Encoding.UTF8))
            {
                client.ReceiveTimeout = 3000;
                if (reader.ReadLine() != Token)
                {
                    return;
                }

                client.ReceiveTimeout = 0;
                _client = client;
                try
                {
                    string line = reader.ReadLine();
                    while (line != null)
                    {
                        _lines.Enqueue(line);
                        line = reader.ReadLine();
                    }
                }
                finally
                {
                    _client = null;
                    _lines.Enqueue(GONE);
                }
            }
        }

        private void Write()
        {
            foreach (byte[] message in _outgoing.GetConsumingEnumerable())
            {
                TcpClient client = _client;
                if (client == null)
                {
                    continue;
                }

                try
                {
                    client.GetStream().Write(message, 0, message.Length);
                }
                catch (Exception error)
                    when (error is IOException || error is ObjectDisposedException || error is InvalidOperationException)
                {
                    client.Close();
                }
            }
        }
    }
}
