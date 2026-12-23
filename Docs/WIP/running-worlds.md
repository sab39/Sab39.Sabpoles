# Running and saving worlds

Read `sabpoles.md` and `Docs/how-it-works.md` first, if you haven't already.

Stuart's ideas, not yet built, in no particular order within each group.

- **Importing a sabpole** from a saved world into the one that's running. Saving and loading whole
  worlds is built: see `Docs/how-it-works.md`, and `save-format.md` for the files.
- **World parameters in the UI**, adjustable before starting and while running, including what a
  founder is. For now they can only be changed by picking a genesis, or by editing a saved file.
- **Speed settings.** Fast, normal, slow and stop (the same as today's pause), plus "zoom": no
  rendering at all, only stats changing over time, with the simulation running as fast as the
  processor can.
- **Stats over time.** The stats "zoom" shows are there when running normally as well.
- **Inspecting a sabpole.** Select one to get a full view of its stats and its neural net.

## Searching for good settings

Stuart wants a script that can run for a long time unattended, such as overnight:

- it's given a set of goals for a world that can be measured;
- it picks settings at random, and tries each lot over several seeds, in random worlds;
- it finds how well each lot of settings meets the goals.

`Utils/Search-StableRules.ps1` does a little of this, but not enough. It tries each lot of settings on only one seed, and all it
judges by is whether founding starts again. That can't judge `gentle`, where founding fades rather than stopping, and the script
only runs `classic`. What the goals should be isn't decided.
