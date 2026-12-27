#region

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

#endregion

namespace NebulaWorld.Factory;

// Client: a factory arrives in the state of the tick the host sent it at, and misses the ticks since.
// They are run on that factory alone, spread over the next frames.
public class FactoryTickManager : IDisposable
{
    private const long CATCH_UP_MILLISECONDS = 8;

    private readonly Dictionary<int, long> sentTicks = [];
    private readonly Dictionary<int, long> missedTicks = [];
    private readonly Stopwatch stopwatch = new();

    public void Dispose()
    {
        sentTicks.Clear();
        missedTicks.Clear();
        GC.SuppressFinalize(this);
    }

    public void OnFactoryDataReceived(int planetId, long gameTick)
    {
        sentTicks[planetId] = gameTick;
    }

    public void OnFactoryImported(int planetId)
    {
        // From here on the factory runs along. While joining gameTick is still 0, OnTicksSkipped adds the jump to the host's tick.
        missedTicks[planetId] = GameMain.gameTick - sentTicks[planetId];
        sentTicks.Remove(planetId);
    }

    public void OnTicksSkipped(long ticks)
    {
        foreach (var planetId in missedTicks.Keys.ToList())
        {
            missedTicks[planetId] += ticks;
        }
    }

    public bool IsCatchingUp(int planetId)
    {
        return missedTicks.TryGetValue(planetId, out var ticks) && ticks > 1;
    }

    public void CatchUp()
    {
        // Changes from other players that arrived while loading come first
        if (!Multiplayer.Session.IsGameLoaded || !Multiplayer.Session.Network.PacketProcessor.EnablePacketProcessing)
        {
            return;
        }

        stopwatch.Restart();
        for (var i = 0; i < GameMain.data.factoryCount; i++)
        {
            var factory = GameMain.data.factories[i];
            while (IsCatchingUp(factory.planetId))
            {
                if (stopwatch.ElapsedMilliseconds >= CATCH_UP_MILLISECONDS)
                {
                    return;
                }
                // In pairs: belts expect odd and even ticks to alternate, also with the regular ticks before and after
                var ticks = missedTicks[factory.planetId];
                var tick = GameMain.gameTick - ticks / 2 * 2;
                RunTick(factory, tick + 1);
                RunTick(factory, tick + 2);
                missedTicks[factory.planetId] = ticks - 2;
            }
        }
    }

    private static void RunTick(PlanetFactory factory, long tick)
    {
        var logic = GameMain.logic;
        var threadManager = logic.threadController.threadManager;
        var runTask = threadManager.OnTaskLogic;
        var gameTick = GameMain.gameTick;
        var factories = GameMain.data.factories;
        var factoryCount = GameMain.data.factoryCount;

        // GameLogic reads the factories from GameMain.data again before the parallel tasks
        GameMain.data.factories = [factory];
        GameMain.data.factoryCount = 1;
        logic.RefreshFactoryArray();
        // Its index does not fit the array of one factory, and nothing of these ticks is drawn
        logic.localLoadedFactory = null;
        logic.timei = tick;
        GameMain.gameTick = tick;
        Multiplayer.Session.Storage.IsHumanInput = false;
        threadManager.OnTaskLogic = (task, threadOrdinal, threadCount) =>
        {
            if (!IsProductionTask((EGameLogicTask)task))
            {
                return;
            }
            if (task == (int)EGameLogicTask.FactoryInserter && threadOrdinal == -1 && threadCount > 1)
            {
                // Here the main thread also runs trash and enemies
                logic.FactoryTankGameTick();
                return;
            }
            runTask(task, threadOrdinal, threadCount);
        };
        try
        {
            threadManager.ProcessFrame(tick);
        }
        finally
        {
            threadManager.OnTaskLogic = runTask;
            Multiplayer.Session.Storage.IsHumanInput = true;
            GameMain.gameTick = gameTick;
            logic.timei = gameTick;
            GameMain.data.factories = factories;
            GameMain.data.factoryCount = factoryCount;
            logic.RefreshFactoryArray();
            logic.localLoadedFactory = GameMain.data.localLoadedPlanetFactory;
        }
    }

    // Without combat, construction and research, which the host syncs
    private static bool IsProductionTask(EGameLogicTask task)
    {
        return task switch
        {
            EGameLogicTask.FactoryBeforeTick or
            EGameLogicTask.FactoryBeforePower or
            EGameLogicTask.FactoryPowerSystem or
            EGameLogicTask.FactoryTransportInput or
            EGameLogicTask.FactoryFacility or
            EGameLogicTask.FactoryTransport or
            EGameLogicTask.FactoryLabOutput or
            EGameLogicTask.FactoryInserter or
            EGameLogicTask.FactoryStorage or
            EGameLogicTask.FactoryTank or
            EGameLogicTask.FactoryCargoPath or
            EGameLogicTask.FactorySplitter or
            EGameLogicTask.FactoryCargoTrafficMisc or
            EGameLogicTask.FactoryTransportOutput => true,
            _ => false
        };
    }
}
