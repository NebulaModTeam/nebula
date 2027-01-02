#region

using System.Runtime.Serialization;
using HarmonyLib;
using NebulaModel.Packets.Planet;
using NebulaWorld;
using NebulaWorld.Planet;

#endregion

namespace NebulaPatcher.Patches.Dynamic;

// Shows the planet shield panel for planets a client has not loaded, with values from the server.
// The game draws the panel itself: it gets a stand-in factory that holds only what the panel reads.
[HarmonyPatch(typeof(UIPlanetShieldDetail))]
internal class UIPlanetShieldDetail_Patch
{
    private static PlanetFactory standIn;
    private static PlanetATField shield;

    private static bool IsUnloaded(PlanetData planet)
    {
        return Multiplayer.IsActive && Multiplayer.Session.IsClient && planet != null && planet.factory == null &&
               planet.type != EPlanetType.Gas;
    }

    [HarmonyPrefix]
    [HarmonyPatch(nameof(UIPlanetShieldDetail.DetermineVisible))]
    public static bool DetermineVisible_Prefix(UIPlanetShieldDetail __instance)
    {
        var planet = __instance.planet;
        if (!IsUnloaded(planet))
        {
            return true;
        }

        Multiplayer.Session.Planets.Shields.Request(planet.id);
        var data = Multiplayer.Session.Planets.Shields.Get(planet.id);
        if (data == null || data.GeneratorCount == 0)
        {
            return true; // the game closes the panel for a planet without a factory
        }

        Build(planet, data);
        __instance.factory = standIn;
        __instance.field = shield;
        __instance.powerSystem = standIn.powerSystem;
        __instance.defenseSystem = standIn.defenseSystem;
        __instance.factoryModel = null;
        __instance._Open();
        __instance.Refresh();
        return false;
    }

    // Refresh reads planet.factory, so the stand-in is there only while it runs
    [HarmonyPrefix]
    [HarmonyPatch(nameof(UIPlanetShieldDetail.Refresh))]
    public static bool Refresh_Prefix(UIPlanetShieldDetail __instance, out PlanetData __state)
    {
        __state = null;
        var planet = __instance.planet;
        if (!IsUnloaded(planet))
        {
            return true;
        }
        if (shield == null || shield.planet != planet || __instance.field != shield)
        {
            return false;
        }

        planet.factory = standIn;
        __state = planet;
        return true;
    }

    [HarmonyFinalizer]
    [HarmonyPatch(nameof(UIPlanetShieldDetail.Refresh))]
    public static void Refresh_Finalizer(PlanetData __state)
    {
        if (__state != null)
        {
            __state.factory = null;
        }
    }

    // The button that draws the shield on the planet needs a loaded planet
    [HarmonyPrefix]
    [HarmonyPatch(nameof(UIPlanetShieldDetail.OnShieldButtonClicked))]
    public static bool OnShieldButtonClicked_Prefix(UIPlanetShieldDetail __instance)
    {
        return !IsUnloaded(__instance.planet);
    }

    private static void Build(PlanetData planet, PlanetShieldResponse data)
    {
        if (standIn == null)
        {
            standIn = NewStandIn();
            shield = (PlanetATField)FormatterServices.GetUninitializedObject(typeof(PlanetATField));
            shield.physicsArgs = new uint[2];
        }

        standIn.defenseSystem.fieldGenerators.cursor = data.GeneratorCount + 1;
        standIn.powerSystem.netPool[1].energyCapacity = data.SurplusPerTick;

        shield.planet = planet;
        shield.physicsMeshVertsOriginal = Configs.combat.planetATFieldPhysicsVerts;
        shield.physicsArgs[0] = data.Coverage;
        shield.physicsArgs[1] = data.Protection;
        shield.energy = data.Energy;
        shield.energyMax = data.EnergyMax;
    }

    private static PlanetFactory NewStandIn()
    {
        var factory = (PlanetFactory)FormatterServices.GetUninitializedObject(typeof(PlanetFactory));

        var defense = (DefenseSystem)FormatterServices.GetUninitializedObject(typeof(DefenseSystem));
        defense.fieldGenerators =
            (DataPool<FieldGeneratorComponent>)FormatterServices.GetUninitializedObject(typeof(DataPool<FieldGeneratorComponent>));
        factory.defenseSystem = defense;

        var net = (PowerNetwork)FormatterServices.GetUninitializedObject(typeof(PowerNetwork));
        net.id = 1;
        net.energyExport = 1;
        var power = (PowerSystem)FormatterServices.GetUninitializedObject(typeof(PowerSystem));
        power.netPool = [null, net];
        power.netCursor = 2;
        factory.powerSystem = power;

        return factory;
    }
}
