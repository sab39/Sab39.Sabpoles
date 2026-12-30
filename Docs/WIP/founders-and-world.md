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
    willingness to mother high on plants and lower off them, all of which is free for as long as they aren't actively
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

How they work now is under "World" in `Docs/how-it-works.md`.

**The idea is that plants make the water more turbulent, rather than reducing how much it moves.** They largely block what sweeps sabpoles away into open
water, in favour of currents that swirl them around inside the plants, so that founders still bump into each other regularly. Blocking alone reduces how much
they meet, which is why `PlantBlocking` had to be turned down, and why the varying part of the current is on a longer timescale than Stuart really wanted.

**It's also meant to keep clusters of plants more self-contained**, until sabpoles evolve to survive longer journeys. For now, those swept out of their
thickets follow the same paths across open water, and die there for lack of plants. That makes the paths fertile, so plants grow along them, until all the areas
with plants are connected. With less swept out, less nourishment should spread into open water.

All of this is to be built in one go and tried out together. **The mechanism comes first, and tuning after**, so how much plants block each kind of current, and
everything about eddies, should be settings to play with.

- **Plants block the steady current much more than now**, and shelter what's behind them from it. How much slower it is anywhere should be in proportion to how
  dense the plants are in a rough cone upstream of there, which would have blocked the flow. That should also leave fairly still pools to leeward of
  clusters of plants.
- **They probably block the varying part more than now too**, once there are eddies, but less than they block the steady part. For now they block both
  equally.
- **Eddies**, a new kind of current that only happens where plants are dense. (The varying part of the current is called eddies in places now, but
  isn't what this means.)
  - By default they're on a much shorter timescale than the varying part, and fairly strong but
    fleeting: each fades in, fades out and is gone.
  - Each is roughly an arc of a circle centred somewhere in the dense plants. The water flows round the circle, spiralling slightly in towards the centre.
  - A small circle that's entirely among the plants is a whole one, and reaches all the way in to its centre. One that's bigger, or partly outside the plants,
    is a shorter arc, and only near its perimeter.
  - **They're always within dense plants, and always point towards dense plants.** The arc always stops well before it would start pushing anything out
    into open water.
  - They can go clockwise or anticlockwise, but are likelier to go the same way as others nearby.
- **Seeing the currents.** An option to draw the eddies, and to draw an arrow in every grid square for which way the current is going, to see what currents do over
  time.
- **Tuning, once it's all in.** Stuart expects a fair amount to need it:
  - the varying part of the current significantly weaker and on a shorter timescale, and the steady part stronger;
  - probably considerably less nourishment from what sabpoles do and from their deaths. He thinks it's as high as it is mainly because it got spread out, and
    because those swept away needed enough plants to survive.

## World

- **Populations apart don't stay apart.** Clusters form in different places, but the currents move and merge
  them, and so far those living apart are barely more different than those living together.
