using System.Buffers.Binary;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Nodes;

namespace ExpansionStore.App.Data;

public class PoseView
{
    public const string Piece = "piece";
    public const string Gear = "gear";
    public const string Person = "person";

    public CardLighting Lighting { get; set; } = CardLighting.Current;
    public double Yaw { get; set; }
    public double Pitch { get; set; }
    public double Roll { get; set; }
    public double Zoom { get; set; } = 1;
    public double X { get; set; }
    public double Y { get; set; }
    public string Show { get; set; } = "";

    public PoseView Copy()
    {
        return (PoseView)MemberwiseClone();
    }

    public JsonObject ToJson()
    {
        JsonObject json = new JsonObject();
        json["lighting"] = System.Text.Json.JsonSerializer.SerializeToNode(Lighting);
        json["yaw"] = Yaw;
        json["pitch"] = Pitch;
        json["roll"] = Roll;
        json["zoom"] = Zoom;
        json["x"] = X;
        json["y"] = Y;
        json["show"] = Show;
        return json;
    }
}

public class PoseFrame
{
    public int Width { get; set; }
    public int Height { get; set; }
    public int Milliseconds { get; set; }
    public byte[] Pixels { get; set; } = Array.Empty<byte>();
}

public class PoseLink : IDisposable
{
    private const int BiggestMessage = 64 * 1024 * 1024;

    private readonly TcpClient _client = new TcpClient();
    private StreamWriter? _writer;
    private volatile bool _closed;

    public event Action<PoseFrame>? FrameCame;
    public event Action<string>? Saved;
    public event Action<string>? NotSaved;
    public event Action<string>? Failed;

    public void Connect(int port, string token)
    {
        _client.NoDelay = true;
        _client.Connect(IPAddress.Loopback, port);
        _writer = new StreamWriter(_client.GetStream(), new UTF8Encoding(false));
        _writer.AutoFlush = true;
        _writer.Write(token + "\n");
        Thread thread = new Thread(Listen);
        thread.IsBackground = true;
        thread.Start();
    }

    public void Open(JsonObject item, PoseView view, int width, int height)
    {
        JsonObject message = new JsonObject();
        message["type"] = "open";
        message["item"] = item;
        message["width"] = width;
        message["height"] = height;
        message["view"] = view.ToJson();
        Send(message);
    }

    public void Show(PoseView view, int width, int height, bool clean = false)
    {
        JsonObject message = new JsonObject();
        message["type"] = "view";
        message["clean"] = clean;
        message["width"] = width;
        message["height"] = height;
        message["view"] = view.ToJson();
        Send(message);
    }

    public void Save(PoseView view, int width, int height)
    {
        JsonObject message = new JsonObject();
        message["type"] = "save";
        message["width"] = width;
        message["height"] = height;
        message["view"] = view.ToJson();
        Send(message);
    }

    public void Dispose()
    {
        _closed = true;
        _client.Close();
    }

    private void Send(JsonObject message)
    {
        if (_closed || _writer == null)
        {
            return;
        }

        try
        {
            _writer.Write(message.ToJsonString() + "\n");
        }
        catch (Exception error) when (error is IOException || error is ObjectDisposedException)
        {
            Lose();
        }
    }

    private void Listen()
    {
        try
        {
            BinaryReader reader = new BinaryReader(_client.GetStream());
            while (!_closed)
            {
                PoseFrame frame = new PoseFrame();
                frame.Width = reader.ReadInt32();
                frame.Height = reader.ReadInt32();
                frame.Milliseconds = reader.ReadInt32();
                int length = reader.ReadInt32();
                if (length < 0 || length > BiggestMessage)
                {
                    throw new IOException("unexpected answer");
                }

                byte[] content = new byte[length];
                reader.BaseStream.ReadExactly(content);
                if (frame.Width == 0)
                {
                    ReadText(Encoding.UTF8.GetString(content));
                }
                else if (length == frame.Width * frame.Height * 4)
                {
                    frame.Pixels = ToWindowsPixels(content, frame.Width, frame.Height);
                    FrameCame?.Invoke(frame);
                }
            }
        }
        catch (Exception error) when (error is IOException || error is ObjectDisposedException || error is InvalidOperationException)
        {
            Lose();
        }
    }

    private void Lose()
    {
        if (!_closed)
        {
            _closed = true;
            Failed?.Invoke("The connection with the game was lost. Close this window and try again.");
        }
    }

    private void ReadText(string text)
    {
        JsonNode? message = JsonNode.Parse(text);
        string? saved = message?["saved"]?.ToString();
        string? notSaved = message?["notSaved"]?.ToString();
        string? problem = message?["problem"]?.ToString();
        if (saved != null)
        {
            Saved?.Invoke(saved);
        }
        else if (notSaved != null)
        {
            NotSaved?.Invoke(notSaved);
        }
        else if (problem != null)
        {
            Failed?.Invoke(problem);
        }
    }

    public static byte[] ToWindowsPixels(byte[] source, int width, int height)
    {
        byte[] pixels = new byte[source.Length];
        int stride = width * 4;
        for (int y = 0; y < height; y++)
        {
            int from = (height - 1 - y) * stride;
            int to = y * stride;
            Span<uint> input = MemoryMarshal.Cast<byte, uint>(source.AsSpan(from, stride));
            Span<uint> output = MemoryMarshal.Cast<byte, uint>(pixels.AsSpan(to, stride));
            BinaryPrimitives.ReverseEndianness(input, output);
        }
        return pixels;
    }
}
