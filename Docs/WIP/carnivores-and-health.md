# Carnivores, health and cooperation

Read `sabpoles.md` and `Docs/how-it-works.md` first, if you haven't already.

Health, corpses, stomachs and claws are built: see "Health and aging", "World", "Swimming and eating" and "What existing costs" in `Docs/how-it-works.md`.

## What it's for

All of this is Stuart's:

- **Carnivores and herbivores should turn into separate species**, and ideally some of the carnivores get claws too.
- **Scavenging should be worth evolving by itself**, from the corpses of those that nothing killed. What those are worth errs on the side of too much for now.
- **Stomachs should clearly be a disadvantage** to anything that isn't making use of them. So a new one should lead one way or the other: growing, and living on meat because plants are hardly any use any more, or shrinking until it does nothing at all, and living on plants again. One twice as big as the smallest that works should be all in on meat.
- **Eating meat should give a species much more energy overall than plants do**, only not straight away.
- **A species shouldn't be able to live on its own dead children.** So corpses go by how much energy a sabpole could hold, which is less with a stomach, and what's in a dead one's stomach counts for nothing. Corpses that would keep it going as herbivores aren't enough as carnivores.
- **How much meat a corpse has, how filling that is and how much energy comes of it are separate.** A corpse only has a size and a richness. How plentiful energy is changes how full a stomach gets for each bit eaten. How what's in a stomach turns into energy is apart from both, since it might be a gene one day.
- **A sabpole with anything in its stomach should stay full of energy**, unless it's exerting itself unusually hard.
- **There's meant to be pressure on carnivores to get worse at eating plants**, from that making digestion less efficient.
- **Claws are meant to be useless without carnivores**, and too expensive for herbivores to keep. They're only for a carnivore to become a predator.
- **Herbivores can evolve claws, but it isn't meant to pay** without the energy that meat gives, and being able to eat what they kill.
- **Keeping claws in while mating** is for evolution to work out.
- **Pain isn't meant to be something they get used to.**

## What worlds do with it

From four worlds with each of three sets of settings, for four hours: the defaults, a sharper fertility cut-off (`FertilitySteepness` of 8) and scarcer energy (`EnergyMultiplier` of 0.15). They came out much the same as each other. They're from just before losing a blank connection
became a type of mutation of its own, and before scents and neurons counted for more towards genetic distance. Diets go by what each has lived on: carnivores have got at least half of their energy from meat, and herbivores less than a tenth.

- **Nothing's splitting into two species by diet.** At four hours, 24 to 47% are carnivores, 21 to 36% omnivores and 23 to 50% herbivores. Carnivores are as fertile with herbivores as either are among themselves, and about as good at eating plants.
- **Two worlds of the twelve had two genetic groups at the end**, and had for over an hour, one with each of the changed settings. Those had two separate clusters as well for most of that time, and the groups didn't go with diet.
- **Stomachs don't go all the way.** Working ones average about 0.38 at one hour, and then shrink a little, to 0.34 to 0.37 by four. Hardly any ever reach 0.6.
- **Nearly everybody has a stomach, working or dormant**: 95% or more of them by two hours. 52 to 84% have one that works at four.
- **Claws come to nothing.** 0 to 5% of carnivores have any, no stronger than new ones, and one sabpole was killed by them in about 149,000 deaths.
- **They don't boom or crash**: they stay between about 160 and 760 sabpoles. About nine in ten have fins, a tail and three connected neurons by four hours.
- **Eyes are usually on under 12%, but two worlds had them on over half.**

From one hour each, four worlds at a time, before stomachs could be dormant:

- **Corpses have to be worth a lot.** At about a fifth of what they are now, stomachs spread hardly any more than when corpses were worth nothing.
- **How much a stomach gets in the way of eating plants matters more than how fast it digests.** With a stomach that nearly ruled plants out, half as many were omnivores. Halving digestion for good plant-eaters made fewer carnivores.

## Provisional choices

Claude's, to get something working, so they're open:

- every number, other than how much slower a stomach makes eating plants, 40% of usual at a size of 0.4 and about 5% at 0.6, and corpses being worth about 5 times what they were at first, which are Stuart's;
- being hurt going by the most health a sabpole could have at its age, so that being old isn't painful in itself;
- having one mouth: eating meat first, and plants with whatever time that leaves, or only plants if its stomach is full;
- digesting only as much as there's room for the energy from, so none is wasted;
- nourishment from corpses, eaten or not, counting towards the most a square can have from deaths;
- claws' reach going by how big the sabpole is, and withdrawing them costing the same as extending them;
- a newborn's own claws not hurting anybody in its first second either.

## Later

- **Armour as genes**, which could evolve separately for different parts of the body.
- **Helping each other**, speculatively: interactions other than mating that do another sabpole good, such as spending some of its own energy to give another a little healing or energy. There's no mechanic for it yet.