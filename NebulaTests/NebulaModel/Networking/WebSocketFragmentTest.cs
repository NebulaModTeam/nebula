using System.Net;
using System.Net.Sockets;
using System.Text;
using NebulaModel.Networking;
using WebSocketSharp.Server;
using TestAssert = Microsoft.VisualStudio.TestTools.UnitTesting.Assert;

namespace NebulaTests.NebulaModel.Networking;

[TestClass]
public class WebSocketFragmentTest
{
    private sealed class Sender : WebSocketBehavior
    {
        protected override void OnMessage(WebSocketSharp.MessageEventArgs e)
        {
            Send(new byte[int.Parse(e.Data)]);
        }
    }

    // Reads the raw frames, because the library only hands over whole messages.
    [TestMethod]
    [DataRow(65535)]
    [DataRow(65536)]
    [DataRow(1000000)]
    public void NoFrameIsLongerThanAReceiverReadsAtOnce(int size)
    {
        NebulaConnection.SetFragmentLength();
        var port = FreePort();
        var server = new WebSocketServer(IPAddress.IPv6Loopback, port); // the library only listens on IPv6 addresses
        server.Log.Output = (_, _) => { }; // the client below closes without a goodbye, which is logged as fatal
        server.AddWebSocketService<Sender>("/socket");
        server.Start();
        try
        {
            using var client = new TcpClient(AddressFamily.InterNetworkV6);
            client.Connect(IPAddress.IPv6Loopback, port);
            client.ReceiveTimeout = 10000;
            using var stream = client.GetStream();
            var writer = new BinaryWriter(stream);
            var reader = new BinaryReader(stream);
            writer.Write(Encoding.ASCII.GetBytes($"GET /socket HTTP/1.1\r\nHost: localhost:{port}\r\nUpgrade: websocket\r\nConnection: Upgrade\r\n" +
                                                 "Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\nSec-WebSocket-Version: 13\r\n\r\n"));
            for (var answer = ""; !answer.EndsWith("\r\n\r\n");)
            {
                answer += (char)reader.ReadByte();
            }

            // A text frame with the wanted size, masked with zeros.
            var text = Encoding.ASCII.GetBytes(size.ToString());
            writer.Write(new byte[] { 0x81, (byte)(0x80 | text.Length), 0, 0, 0, 0 }.Concat(text).ToArray());

            var received = 0;
            bool last;
            do
            {
                last = (reader.ReadByte() & 0x80) != 0;
                int length = reader.ReadByte();
                TestAssert.AreNotEqual(127, length, "a frame with a 64-bit length");
                if (length == 126)
                {
                    length = (reader.ReadByte() << 8) | reader.ReadByte();
                }
                received += reader.ReadBytes(length).Length;
            } while (!last);
            TestAssert.AreEqual(size, received);
        }
        finally
        {
            server.Stop();
        }
    }

    private static int FreePort()
    {
        var listener = new TcpListener(IPAddress.IPv6Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }
}
