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
- **Saving the dashboard's history** with the world, in a file of its own within the zip.
- **Arranging the dashboard**: adding, removing and moving graphs, and saving and loading a layout, as a file as settings are, with the
  browser remembering the last one.
- **More graphs for the dashboard**, not there until they're added:
  - ages, energy, body, fin and tail sizes, brain complexity, how many eyes, and how long pregnancies last;
  - life expectancy, as the average age at death, and causes of death, childbirth above all;
  - births, deaths and spawns over time;
  - tries at mating, and how many are reciprocated and succeed;
  - how many children each has mothered and fathered in its life;
  - what energy is spent on, and how much nourishment is in the ground;
  - genetic diversity, and if it can be measured without slowing the simulation much, clusters that would show species emerging;
  - learning: how far weights have drifted at random and how far learning has moved them, both shown, to see whether learning means
    anything or is being drowned out.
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
