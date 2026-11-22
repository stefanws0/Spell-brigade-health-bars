# Health Bars

A mod for The Spell Brigade: mini-bosses get a health bar above their head once they take damage. It looks like the
game's own health bar and stays until the monster dies.

End bosses are left alone, because the game already shows their health.

Install it from Thunderstore with r2modman or Gale:
[StrayingFox/Health_Bars](https://thunderstore.io/c/the-spell-brigade/p/StrayingFox/Health_Bars/).

## Building

Copy `GamePaths.props.user.example` to `GamePaths.props.user` and point it at your BepInEx folder. Then, with the game
closed:

```bash
dotnet build src/SpellBrigadeHealthBars -c Release -p:DeployToGame=true
```

Tests: `dotnet test tests/SpellBrigadeHealthBars.Tests`. Thunderstore zip: `dotnet build src/SpellBrigadeHealthBars -c Release -t:Package`.

## My other mods

- [Dash](https://github.com/stefanws0/Spell-brigade-dash)
- [Lama Pen](https://github.com/stefanws0/Spell-brigade-lama-pen)
- [Minimap](https://github.com/stefanws0/Spell-Bridge-Minimap)
- [Mouse Ping](https://github.com/stefanws0/Spell-brigade-mouse-ping)
