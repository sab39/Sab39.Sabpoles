# Carnivores, health and cooperation

Read `sabpoles.md` and `Docs/how-it-works.md` first, if you haven't already.

Health, corpses, stomachs and claws are built: see "Health and aging", "World", "Swimming and eating" and "What existing costs" in `Docs/how-it-works.md`.

## What it's for

All of this is Stuart's:

- **Carnivores and herbivores should turn into separate species**, and ideally some of the carnivores get claws too.
- **Scavenging should be worth evolving by itself**, from the corpses of those that nothing killed. What those are worth errs on the side of too much for now.
- **Stomachs should clearly be a disadvantage** to anything that isn't making use of them.
- **Eating meat should give a species much more energy overall than plants do**, only not straight away.
- **A species shouldn't be able to live on its own dead children.** So corpses go by how much energy a sabpole could hold, which is less with a stomach, and what's in a dead one's stomach counts for nothing. Corpses that would keep it going as herbivores aren't enough as carnivores.
- **There's meant to be pressure on carnivores to get worse at eating plants**, from that making digestion less efficient.
- **Claws are meant to be useless without carnivores**, and too expensive for herbivores to keep. They're only for a carnivore to become a predator.
- **Herbivores can evolve claws, but it isn't meant to pay** without the energy that meat gives, and being able to eat what they kill.
- **Keeping claws in while mating** is for evolution to work out.
- **Pain isn't meant to be something they get used to.**

## Provisional choices

Claude's, to get something working, so they're open:

- every number;
- being hurt going by the most health a sabpole could have at its age, so that being old isn't painful in itself;
- having one mouth: eating meat first, and plants with whatever time that leaves, or only plants if its stomach is full;
- digesting only as much as there's room for the energy from, so none is wasted;
- nourishment from corpses, eaten or not, counting towards the most a square can have from deaths;
- `EnergyMultiplier`, and so balancing, applying to meat when it's digested;
- claws' reach going by how big the sabpole is, and withdrawing them costing the same as extending them;
- a newborn's own claws not hurting anybody in its first second either.

## Later

- **Armour as genes**, which could evolve separately for different parts of the body.
- **Helping each other**, speculatively: interactions other than mating that do another sabpole good, such as spending some of its own energy to give another a little healing or energy. There's no mechanic for it yet.