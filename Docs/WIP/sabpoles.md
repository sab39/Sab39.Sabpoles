# Sabpoles

An evolution sim in the vein of Bibites. Read `Docs/how-it-works.md` first, for how it works now; this
folder is what's planned.

## Fix first

Things that are built but that Stuart has said are mistakes. They come before anything else when work
on Sabpoles starts again, and **whoever picks it up should remind him of them**, since he tends to forget
which mistakes he's asked to have fixed and which he's only mentioned.

- **Willingness to give birth shouldn't exist**, and how long a pregnancy lasts and what it costs should
  come from the child instead: see "Pregnancy and birth" in `willingness-and-costs.md`.
- **Willingness to eat doesn't control eating**: see "Willingnesses" in `willingness-and-costs.md`.
- **Willingness to mate goes through an overcomplicated formula** rather than acting directly: see the same
  place. How it should work instead is partly still open.

## What's planned

The general direction: sabpoles start closer to from scratch, rather than with eyes and behaviour
already wired up, and that starting state can survive and breed purely passively because it has
virtually no costs. Worlds, on the other hand, don't have to start from scratch every time: evolutionary
progress can be captured and transplanted, so evolution can run for longer without needing a single
uninterrupted simulation.

Each area has its own doc in this folder:

- `brains.md`: brain inputs and neurons, neuron names, eyes, mutation and reproduction.
- `founders-and-world.md`: minimal founders, founding, currents and nourishment.
- `willingness-and-costs.md`: what willingnesses do, mating attempts, pregnancy, what costs energy, and
  aging.
- `carnivores-and-health.md`: carcasses, eating meat, biting, armour, health and cooperation. Not on the
  short-term radar.
- `running-worlds.md`: saving and loading, world parameters, speed and stats.
- `save-format.md`: the JSON format for saved worlds and sabpoles, partly built.
- `performance.md`: why big populations run slowly on screen.
- `plants-into-creatures.md`: a someday idea, not planned for any time soon.

## Also not built yet

- **Energy storage capacity as a gene.** It lets a creature store more energy per unit of its area. In
  return it has more mass, so more inertia, and costs its mother more, since she provides the energy to
  fill it up.
- **Holding still against the current**, actively. First, provisionally, by negative thrust, using muscle
  strength. Later, maybe, creatures could evolve "feet" to dig into the ground and hold still with.
- **Spots and stripes.** Creatures can evolve spots and stripes of other colours. Being
  able to see them evolves too (see "Detecting patterns" in `brains.md`).
- **Reversible mutations.** Every kind of mutation should be reversible, so the inverse operations
  are wanted too: dropping and merging nodes and pathways.
- **Live values in the brain drawing.** Dots showing each node's live value might come later.

## Open decisions

**An open decision doesn't have to hold anything up.** It's fine to make an arbitrary choice to get
*something* working and revisit it later. The choice stays arbitrary: say so where it's made, keep
the decision listed as open, and don't treat the code doing it that way as a reason to keep it.

This goes for the open decisions and questions in every doc in this folder. The ones that don't
belong to any one area:

- How dimorphism is represented and evolves without hardcoded groups of characteristics.
- How the tadpole shape is represented physically.
