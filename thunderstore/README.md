# Health Bars

The end bosses show you their health. The mini-bosses don't, so you never know whether that elite is nearly dead or
barely scratched.

With this mod, a mini-boss gets a health bar above its head as soon as you damage it. The bar looks like the game's
own health bar and stays until the monster dies.

Which monsters get a bar:

- the elite enemies of the run
- the Hydra's healers
- the Hoarder
- any extra enemy types you add in the settings

End bosses keep the game's own bar. Ordinary enemies get none.

Everyone who wants to see the bars needs the mod. I haven't tested it in co-op yet.

## Settings

In `BepInEx/config/com.stefanws0.spellbrigadehealthbars.cfg`, created on first launch:

- `Enabled`: the mod on or off
- `ExtraTypes`: extra enemy types that also get a bar, comma-separated
- `Width`, `Height`: the bar's size in pixels on a 1080p screen
- `HeightOffset`: how far above the monster the bar floats
- `GameStyle`: the game's own health bar look (on), or a plain dark bar with a red fill (off)
- `ScanInterval`: seconds between looking for new mini-bosses
- `LogEnemyTypes`: log every enemy type's name, handy for filling in `ExtraTypes`
- `LogBarArt`: log the images of the game's health bars, for bug reports
- `TestHotkeys`: Ctrl+B spawns one of the run's elites, for testing (off by default)

Source and bug reports: https://github.com/stefanws0/Spell-brigade-health-bars
