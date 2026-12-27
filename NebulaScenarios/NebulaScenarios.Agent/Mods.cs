#region

using System;
using System.Reflection;
using System.Runtime.ExceptionServices;
using HarmonyLib;

#endregion

namespace NebulaScenarios.Agent;

public static class Mods
{
    public static string Ask(string type, string verb, string args)
    {
        var probe = AccessTools.TypeByName(type) ?? throw new InvalidOperationException($"{type} is not loaded");
        try
        {
            return (string)AccessTools.Method(probe, "Run").Invoke(null, [verb, args]);
        }
        catch (TargetInvocationException e)
        {
            ExceptionDispatchInfo.Capture(e.InnerException!).Throw();
            throw;
        }
    }
}
