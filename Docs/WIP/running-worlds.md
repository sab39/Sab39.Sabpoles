# Running and saving worlds

Read `sabpoles.md` and `Docs/how-it-works.md` first, if you haven't already.

Stuart's ideas, not yet built, in no particular order within each group.

- **Importing a sabpole** from a saved world into the one that's running. Saving and loading whole
  worlds is built: see `Docs/how-it-works.md`, and `save-format.md` for the files.
- **Changing what a founder is** on the settings screen, before starting a world and while it's running. For now that takes
  loading settings from a file with other founders in it: see `Docs/how-it-works.md`.
- **Warp that stops by itself.** An option to switch to another speed, or pause, when the population goes up or down
  sharply. The aim is to be able to warp until a population starts to crash, and then play with the settings to try to
  stop it.
- **Whether the genetic groups on the dashboard show species.** Stuart wants to see them emerging. What counts as a separate group is Claude's: at least
  three sabpoles, twice as different from the rest as they are from each other.
- **Inspecting a sabpole.** Select one to get a full view of its stats and its neural net.

## Searching for good settings

Stuart wants a script that can run for a long time unattended, such as overnight:

- it's given a set of goals for a world that can be measured;
- it picks settings at random, and tries each lot over several seeds, in random worlds;
- it finds how well each lot of settings meets the goals.

It should also be able to do what's wanted of warp: run a world until its population starts to boom or crash, and then try
different settings from there, so that Claude can experiment at tipping points too.

`Utils/Search-StableRules.ps1` does a little of this, but not enough. It tries each lot of settings on only one seed, and all it
judges by is whether founding starts again. That can't judge `gentle`, where founding fades rather than stopping, and the script
only runs `classic`. What the goals should be isn't decided.
