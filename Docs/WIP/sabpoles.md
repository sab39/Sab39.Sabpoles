# Sabpoles

An evolution sim in the vein of Bibites. Read `Docs/how-it-works.md` first, for how it works now; this
folder is what's planned.

## What's planned

The general direction: sabpoles start closer to from scratch, rather than with eyes and behaviour
already wired up, and that starting state can survive and breed purely passively because it has
virtually no costs. Worlds, on the other hand, don't have to start from scratch every time: evolutionary
progress can be captured and transplanted, so evolution can run for longer without needing a single
uninterrupted simulation.

**`to-do.md` lists everything still to be done or under consideration**, starting with what's next. Each area has its own doc in
this folder, with the detail:

- `ecosystem-stability.md`: what worlds are meant to turn into and what they do turn into, how clusters grow apart and merge, and why worlds without balancing boom and crash.
- `brains.md`: brain inputs and neurons, neuron names, eyes, mutation and reproduction.
- `mutations.md`: a big refactoring of evolution, where mutations have an identity of their own, and a general abstraction for organs, inputs, outputs,
  mutations and genes.
- `founders-and-world.md`: minimal founders, founding, currents and nourishment.
- `willingness-and-costs.md`: what willingnesses do, mating attempts, pregnancy, what costs energy, and
  aging.
- `carnivores-and-health.md`: what eating meat, claws and health are meant to lead to, what's still open about them, and armour and cooperation, which aren't built.
- `running-worlds.md`: importing sabpoles, changing what a founder is, warp, the dashboard, and searching for good settings.
- `save-format.md`: the JSON format for saved worlds and sabpoles.
- `performance.md`: where the time goes in the simulation, and why big populations run slowly on screen.
- `plants-into-creatures.md`: a someday idea, not planned for any time soon.

## Also not built yet

- **Feet.** Holding still against the current is by negative thrust, using the tail and fins, which is provisional.
  Later, maybe, creatures could evolve "feet" to dig into the ground and hold still with.
- **Spots and stripes.** Creatures can evolve spots and stripes of other colours. Being
  able to see them evolves too (see "Detecting patterns" in `brains.md`).
- **Reversible mutations.** Every kind of mutation should be reversible, so the inverse operations
  are wanted too. Hidden neurons and weak connections can be lost, and split neurons merged again, but eyes and
  cones that split can't be merged by a mutation.
- **Live values in the brain drawing.** Dots showing each node's live value might come later.

## Open decisions

**An open decision doesn't have to hold anything up.** It's fine to make an arbitrary choice to get
*something* working and revisit it later. The choice stays arbitrary: say so where it's made, keep
the decision listed as open, and don't treat the code doing it that way as a reason to keep it.

This goes for the open decisions and questions in every doc in this folder. The ones that don't
belong to any one area:

- How dimorphism is represented and evolves without hardcoded groups of characteristics.
- How the tadpole shape is represented physically.
