# Nebula Multiplayer API

API for [Nebula multiplayer mod](https://dsp.thunderstore.io/package/nebula/NebulaMultiplayerMod/). This API allows mod
developers to support Nebula. You can find setting up guide, examples and
documentation [here](https://github.com/NebulaModTeam/nebula/wiki/Nebula-mod-API)

## Register a multiplayer adapter

If your plugin loads multiplayer support on demand, call `NebulaModAPI.RegisterMultiplayerMod(guid, adapter)`
before hosting or joining. The adapter can be any `IMultiplayerMod` instance. Implement `IMultiplayerModWithSettings`
to exchange settings. Both peers must use the same GUID and compatible settings formats.

A plugin that implements `IMultiplayerMod` takes precedence. Otherwise a registered adapter takes precedence over
the plugin version inferred from a Nebula API dependency. Registering the same instance again succeeds. A different
instance using the same GUID returns `false`.

Register packet handlers separately with `RegisterPackets` during initialization. Keep the adapter alive for the
session and call `UnregisterMultiplayerMod(guid, adapter)` when unloading it. Registration changes apply to the next session.

# FAQ

## Where can I get help using the API?

Please join our [Discord Server](https://discord.gg/UHeB2QvgDa) and ask your question in the `General` channel. We have
a really nice community that will be able to answer your questions.

## How can I contribute?

Please join our [Discord Server](https://discord.gg/UHeB2QvgDa) to ask if someone is already working on the task that
you want to do. Once, you are done with your modification, simply submit a pull request. Contribution documentation can
be found here: [Wiki](https://github.com/NebulaModTeam/nebula/wiki/Setting-up-a-development-environment).

## How can I support the team?

If you like what we do and would like to support us, you can donate through
our [Patreon](https://www.patreon.com/nebula_mod_team). Thanks for the support <3