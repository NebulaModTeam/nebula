# Nebula scenarios

Multiplayer tests against real game instances: a host and clients, each with the scenario agent, driven by Gherkin scenarios.

- `NebulaScenarios.Agent`: BepInEx plugin, inert unless the game starts with `-scenario-agent PORT -scenario-name NAME`. Runs the runner's commands on the main thread, through the menus and game methods a player triggers.
- `NebulaScenarios.Contracts`: the commands. A command without a handler in the agent does not compile.
- `NebulaScenarios`: the runner (Reqnroll on MSTest). Scenarios in `Features/`, steps in `Steps/`.
- `scripts`: start and stop one instance, on Windows (`.ps1`) or under Wine on macOS and Linux (`.sh`).

## Run

1. Start the game once and log in to Steam: new instances copy `Achievement`, `Property` and `options.xml` from its documents folder, and the game quits unless Steam runs logged in.
2. Build Nebula as usual, which puts it into the game's `BepInEx/plugins`, then `dotnet build` in this folder (.NET 10 SDK).
3. Copy `launcher.example.json` to `launcher.json` in this folder; the build copies it to the runner. It runs the Windows scripts; under Wine take the `.sh` lines from its comment.
4. `dotnet test` in this folder. Only the unit tests: `dotnet test --filter FullyQualifiedName~NebulaScenarios.Tests`.

The scripts are tested under Wine on macOS only, not yet on Windows or Linux.

## Instances

`scripts/instance` sets up instance NAME on its first start and starts it like Steam does: Steam running, started if needed, and `SteamAppId` set. The instance is a folder `DSP-Test/NAME` with

- its own `BepInEx` (config, `LogOutput.log`) and links to the game's files, BepInEx core and the Nebula plugins. On Windows junctions and file copies, which need no admin rights.
- its own documents folder through `Configs/path.txt`: instances sharing one lock each other's saves.
- a copy of the agent, refreshed on every start, and the game's `player.log`.

`scripts/stop` ends instance NAME and returns once its process is gone, killing it after a grace period. The runner calls it on a restart, for an instance stuck outside the menu, and for each instance at the end of a run, both after telling the instance to quit.

Settings are environment variables, listed in `common.ps1` and `common.sh`: the game folder, the instances' folder, the documents folder to copy from, Steam, the grace period and `DSP_TEST_PLUGINS`. Under Wine also `WINE`, `WINEPREFIX` and whatever else your Wine needs.

## Checks

- `all peers agree`: a barrier packet goes through the host to every client, then each client's snapshot must equal the host's in every area both have loaded. `GameState` in the agent defines what a snapshot holds.
- `no peer logged an error`: errors and exceptions from any log source since the scenario started.

## Scenarios of other mods

A mod keeps its scenarios in a test project of its own (Reqnroll on MSTest, versions as in `NebulaScenarios.csproj`) that references `NebulaScenarios/NebulaScenarios.csproj` and lists `NebulaScenarios` under `bindingAssemblies` in its `reqnroll.json`, so its features use all steps here.

- Its steps start their games with the public `SessionSteps.Prepare` and read the mod's state with `AskMod { Type, Verb, Args }`: the agent calls the public static `string Run(string verb, string args)` of the class `Type` (full name) of any loaded plugin.
- `DSP_TEST_PLUGINS`: plugin folders separated like `PATH` (`:` on macOS and Linux, `;` on Windows), copied into each instance's `BepInEx/plugins` on every start.
- `LauncherConfig.Load` reads `launcher.json` from the output folder of the running test project; the project reference copies it there, so the file stays in this folder.
- Every When step records the inventories first (`Hooks`), so it needs a running game; the same step as Given does not.
