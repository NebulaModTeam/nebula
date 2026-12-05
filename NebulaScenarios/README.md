# Nebula scenarios

Multiplayer tests against real game instances: a host and clients, each with the scenario agent, driven by Gherkin scenarios.

- `NebulaScenarios.Agent`: BepInEx plugin, inert unless the game starts with `-scenario-agent PORT -scenario-name NAME`. Runs the runner's commands on the main thread, through the menus and game methods a player triggers.
- `NebulaScenarios.Contracts`: the commands. A command without a handler in the agent does not compile.
- `NebulaScenarios`: the runner (Reqnroll on MSTest). Scenarios in `Features/`, steps in `Steps/`.

## Run

1. Build Nebula as usual, then `dotnet build` in this folder (.NET 10 SDK).
2. Each test instance is a game folder with its own `BepInEx/` (config, logs), the agent output `NebulaScenarios.Agent/bin` in `BepInEx/plugins` and its own documents folder in `Configs/path.txt`: instances sharing one lock each other's saves. The documents folder needs the `Achievement` and `Property` data of a played install, or the game stops before the main menu.
3. Copy `launcher.example.json` to `launcher.json` and set how an instance starts.
4. `dotnet test` in this folder. Only the unit tests: `dotnet test --filter FullyQualifiedName~NebulaScenarios.Tests`.

## Checks

- `all peers agree`: a barrier packet goes through the host to every client, then each client's snapshot must equal the host's in every area both have loaded. `GameState` in the agent defines what a snapshot holds.
- `no peer logged an error`: errors and exceptions from any log source since the scenario started.
