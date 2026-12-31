# Founders and the world

Read `sabpoles.md` and `Docs/how-it-works.md` first, if you haven't already.

Stuart's ideas, not yet built, in no particular order within each group.

## Founders and founding

- **Minimal founders.** Every world has these for now, made in code rather than from a file (`mutations.md`). What they're
  meant to be:
  - no fins, tail or eyes, and only the neurons their wiring needs, so virtually no cost to existing
    indefinitely;
  - mutability gene (`brains.md`) at maximum;
  - very small even at full size, so currents (below) blow them around easily;
  - quick to mature;
  - willingness to father and to eat at maximum all the time, wired straight to what's always 1, and
    willingness to mother higher the more energy they have, all of which is free for as long as they aren't actively
    doing anything (`willingness-and-costs.md`);
  - only weakly wired to swim, hold still and turn, which now comes with fins and a tail when they evolve: enough for fins or a tail to pay off a little as soon as they evolve, but weak enough that evolution or learning has
    to reinforce it, or can easily replace it. Strong wiring is hard to get rid of, and affects survival in unpredictable ways: stopping dead on reaching a
    plant isn't great for finding mates. How weak is Claude's guess;
  - satisfaction tied to the eating and mating inputs (`brains.md`) rather than to simply having energy.

  Satisfaction doesn't evolve for now, so they don't have any wiring for it. When they did, it only went up to 0.5 for getting onto a plant, and not
  below 0 for coming off one, which Stuart chose: the first to leave room for a big boost from mating.

- **Gentler founding.** Founders come one at a time, easily, and fade in and out with the population.
  The populations they fade between are guesses, and for now worlds end up held where founders stop (see
  `ecosystem-stability.md`). Founders are meant to be plentiful and ongoing until sabpoles have had
  time to evolve. Still to come is founders
  not spawning near a sabpole that isn't breeding-compatible with a founder. For now they're spawned
  in any thicket at random, whoever is near.
- **Refounders come in clusters.** Founders that come back when a population sinks can't rescue it: there's next to no chance of one being
  compatible with a fiftieth-generation descendant. What they might do is start a second, competing species in the same world. So they should
  probably spawn in clusters, to have each other to breed with, even if the original founders don't. Or, if predators have evolved
  (`carnivores-and-health.md`), they might be a convenient source of food.

## Currents

How they work, and what they're meant to do, is under "World" in `Docs/how-it-works.md`. Stuart is happy with how eddies
are now. Other settings need tuning to suit them: see "Tuning, now that there are eddies" in `ecosystem-stability.md`.

**Provisional choices.** That there are eddies, how they behave, and that plants block both parts by how many are upstream, the steady part most, are Stuart's. These are
Claude's:

- the exact default for every setting about currents and eddies, though Stuart is happy with what they come to. That what counts as thicket should be about what it takes for founders to come is his;
- how arcs are made to curve inwards, which Stuart wanted: where on its circle each can start and end, and finding the middle of the thicket by averaging what's nearby;
- a new eddy taking over from one that's fading out, however much they overlap;
- each eddy being anything from half to one and a half times the usual strength and length of life;
- an eddy fading out early when its plants go, and needing thicket for only half `EddyMargin` round it once it's begun.

**How much eddies overlap is a trade-off.** Fewer overlapping means less mixing: with the same speed and amount, limiting overlap to a quarter cut how often sabpoles bumped into each other to a fifth or less. Making the ones there are reach further either side of their circles more than makes up for it, and so does making them faster.

## World

- **Populations apart don't stay apart.** Clusters form in different places, but the currents move and merge
  them, and those living apart were barely more different than those living together. That was before eddies, but clusters still merge with those: see "Why fins hurt and clusters merge" in `ecosystem-stability.md`.
