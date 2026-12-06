#region

using System;
using System.Net;
using NebulaScenarios.Contracts;
using WebSocketSharp;
using WebSocketSharp.Server;

#endregion

namespace NebulaScenarios.Agent;

// Takes commands from the runner on localhost and runs them on the main thread.
public class ControlServer : IDisposable
{
    private readonly WebSocketServer server;

    public ControlServer(int port, ICommandHandler handler)
    {
        // The sweep closes sessions that do not answer its ping within a second; .NET answers only while it receives.
        server = new WebSocketServer(IPAddress.Loopback, port) { KeepClean = false };
        server.AddWebSocketService<ControlService>("/", service => service.Handler = handler);
        server.Start();
    }

    public void Dispose()
    {
        server.Stop();
    }

    private class ControlService : WebSocketBehavior
    {
        public ICommandHandler Handler { get; set; }

        protected override void OnMessage(MessageEventArgs e)
        {
            int id;
            Command command;
            try
            {
                (id, command) = Wire.ReadRequest(e.Data);
            }
            catch (Exception ex)
            {
                Send(Wire.WriteFailure(-1, ex.Message));
                return;
            }
            ScenarioAgent.RunOnMainThread(() =>
            {
                string reply;
                try
                {
                    ScenarioAgent.Log.LogInfo($"Command {command.GetType().Name}");
                    reply = Wire.WriteReply(id, command.Accept(Handler));
                }
                catch (Exception ex)
                {
                    reply = Wire.WriteFailure(id, ex.ToString());
                }
                // The runner may have gone meanwhile.
                if (ConnectionState == WebSocketState.Open)
                {
                    Send(reply);
                }
            });
        }
    }
}
