# Sabpoles

An evolution sim in the vein of Bibites. How it works now is in `Docs/how-it-works.md`; this folder is
what's planned.

## What's planned

The general direction: sabpoles start closer to from scratch, rather than with eyes and behaviour
already wired up, and that starting state can survive and breed purely passively because it has
virtually no costs. Worlds, on the other hand, don't have to start from scratch every time: evolutionary
progress can be captured and transplanted, so evolution can run for longer without needing a single
uninterrupted simulation.

Each area has its own doc in this folder:

- `brains.md`: brain inputs and neurons, neuron names, eyes, mutation and reproduction.
- `founders-and-world.md`: minimal founders, founding, currents and nourishment.
- `willingness-and-costs.md`: what willingnesses do, what costs energy, and aging.
- `running-worlds.md`: saving and loading, world parameters, speed and stats.
- `performance.md`: why big populations run slowly on screen.
- `plants-into-creatures.md`: a someday idea, not planned for any time soon.

## Also not built yet

- **Carcasses.** Dead creatures leave carcasses, which meat-eaters can eat.
- **Spots and stripes.** Creatures can evolve spots and stripes of other colours. Being
  able to see them evolves too (see "Detecting patterns" in `brains.md`).
- **Birth cost by complexity.** As well as the child's size, the cost of giving birth depends on the
  species' complexity: network node count, plus extra features such as armour, jaws, energy storage
  capacity and the ability to eat meat.
- **Reversible mutations.** Every kind of mutation should be reversible, so the inverse operations
  are wanted too: dropping and merging nodes and pathways. Dropping a pathway is its weight reaching
  zero and being pruned.
- **Live values in the brain drawing.** Dots showing each node's live value might come later.

## Open questions

- How dimorphism is represented and evolves without hardcoded groups of characteristics.
- How the tadpole shape is represented physically.
