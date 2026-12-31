# Running and saving worlds

Read `sabpoles.md` and `Docs/how-it-works.md` first, if you haven't already.

Stuart's ideas, not yet built, in no particular order within each group.

- **Importing a sabpole** from a saved world into the one that's running. Saving and loading whole
  worlds is built: see `Docs/how-it-works.md`, and `save-format.md` for the files.
- **Changing what a founder is** on the settings screen, before starting a world and while it's running. For now founders are
  the same in every world, until they come from files again (`mutations.md`).
- **Warp that stops by itself.** An option to switch to another speed, or pause, when the population goes up or down
  sharply. The aim is to be able to warp until a population starts to crash, and then play with the settings to try to
  stop it.
- **Whether the genetic groups on the dashboard show species.** Stuart wants to see them emerging. What counts as a separate group is Claude's: at least
  three sabpoles, twice as different from the rest as they are from each other.
- **Inspecting a sabpole.** Select one to get a full view of its stats and its neural net.

## Searching for good settings

`Utils/Search-GoodSettings.ps1` is built: see `Docs/how-it-works.md`.

**To decide before running another search: what to do about balancing.** `lively` has it on now (see "Balancing the population" in `Docs/how-it-works.md`), and the search
starts from `lively` and can't change it. So as it is, a new batch would have its populations held in range by force, and could pass settings that aren't stable
by themselves. One possibility, which is Stuart's: always search with balancing on, but measure success partly by how much balancing is needed, and whether
that ends up constant.

There's no hurry. If balancing works well, Stuart would rather go on building what sabpoles can do and changing the rules of evolution than keep tuning settings for a
population that lasts.

Still to do: it should also be able to do what's wanted of warp: run a world until its population starts to boom or crash, and then try
different settings from there, so that Claude can experiment at tipping points too.

**Provisional choices.** The goals for population, generations and brains, two clusters or two species, over half having fins, a tail and three connected neurons from two hours on, eyes only being a bonus, the four lengths of stage, and working in batches that Stuart
looks at for cheating, are Stuart's. These are Claude's:

- how many worlds each stage takes;
- what counts as a separate cluster, judging that and species at the end of every stage, and more than three being no better;
- averaging over a minute, and how long a world gets to reach the range or get back to it. That it can settle within about one and a half times of it either way, and that booms and crashes matter more, are Stuart's. What counts as either isn't;
- how well a line has to fit the generations, and starting it from when the world first gets past 100 sabpoles, and not judging it before two hours;
- brains only having to be as complex as they were by eight hours;
- how settings are picked and scored, and what goes in the report.
