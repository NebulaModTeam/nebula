#region

using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

#endregion

namespace NebulaScenarios.Contracts;

// JSON messages between runner and agent: {id, type, body} requests and {id, ok, error, result} replies.
public static class Wire
{
    private static readonly Dictionary<string, Type> commandTypes = typeof(Command).Assembly.GetTypes()
        .Where(t => t.IsSubclassOf(typeof(Command)) && !t.IsAbstract)
        .ToDictionary(t => t.Name);

    public static string WriteRequest(int id, Command command)
    {
        return new JObject { ["id"] = id, ["type"] = command.GetType().Name, ["body"] = JObject.FromObject(command) }
            .ToString(Formatting.None);
    }

    public static (int Id, Command Command) ReadRequest(string json)
    {
        var request = JObject.Parse(json);
        var type = (string)request["type"];
        if (!commandTypes.TryGetValue(type, out var commandType))
        {
            throw new ArgumentException($"Unknown command {type}");
        }
        return ((int)request["id"], (Command)request["body"].ToObject(commandType));
    }

    public static string WriteReply(int id, object result)
    {
        return new JObject { ["id"] = id, ["ok"] = true, ["result"] = JToken.FromObject(result) }.ToString(Formatting.None);
    }

    public static string WriteFailure(int id, string error)
    {
        return new JObject { ["id"] = id, ["ok"] = false, ["error"] = error }.ToString(Formatting.None);
    }

    // Returns the reply id and a reader for its result; the reader throws the agent's error for failed commands.
    public static (int Id, Func<Type, object> Result) ReadReply(string json)
    {
        var reply = JObject.Parse(json);
        return ((int)reply["id"], type => (bool)reply["ok"]
            ? reply["result"].ToObject(type)
            : throw new InvalidOperationException((string)reply["error"]));
    }
}
