# How Sabpoles works

What's built now. What's planned is in `WIP/`, starting from `WIP/sabpoles.md`, with everything still to do listed in
`WIP/to-do.md`.

An evolution sim in the vein of Bibites, built on Sabric with physics of its own. Repo layout
follows SabbyBird's, with two more projects under the engine: `Sab39.Sabpoles.Engine`, `.UI.BlazorSVG`, and the `.UI.BlazorSVG.Web` /
`.Web.Client` host pair, with no `.Core` or plain `.UI`. `.Evolution` and the engine have MSTest projects, `.Evolution.Tests` and
`.Engine.Tests`. `.Probe` runs worlds without a UI.

What runs so far: sabpoles bounce off each other, graze on growing plants, eat meat if they've evolved a stomach, claw each other if they've evolved claws, grow, age, mate, give
birth and starve. What each inherits is a set of mutations, which make its body and the organs in it, and values for its genes. Its brain is
fed by its senses and any eyes it has, with satisfaction-driven learning of its weights, though what satisfies them is the same for all of them for
now.

**What's where**, each building on the ones before:

- **`Sab39.Sabpoles.Universe`** is the world that everything exists in, and knows nothing about sabpoles: its rules and random numbers, the grid with its plants and nourishment,
  currents and balancing. Anything that moves is only an `IThing` to it: somewhere, so big, and some colour.
- **`Sab39.Sabpoles.Evolution`** is what sabpoles are, how they evolve and everything they can do. A `Sabpole` is a living one. How evolution works in more detail,
  and what's still to come, is in `WIP/mutations.md`.
- **`Sab39.Sabpoles.Engine`** runs a world: ticks, collisions, plants growing, founding, saving, and the history of the population. It's the only one of the three that knows about Sabric. A `SabpoleObject` is a
  game object that just follows a `Sabpole`, for a UI to show.

**What a sabpole can sense and do, and what that costs, is up to its organs**, so most new abilities take only new classes for organs and the mutations that add them: see "Organs".

## Repeatable runs and the probe

Every run comes from a seed, and two runs with the same seed come out exactly the same. All
randomness goes through its world's `Randomness`, which the session seeds; the UI starts with a choice of
a new world from a seed, with a random one filled in, and a genesis (see World), or loading a saved
one. Either way its settings come next (see Settings), and nothing is simulated until it's started from there. Starting a new
world puts what it started from in the page address, as `?seed=`, `genesis=` and any settings changed from the genesis's, and
an address with a seed goes straight into that run. `?seed=random` picks one and puts it in the address instead, and `speed=` (`paused`, `half`, `normal`, `double` or `warp`) and `show=` (`world` or `dashboard`) say how it starts, so `?seed=random&speed=warp&show=dashboard` goes straight to
watching how a new world does. In server mode, the server stops itself ten seconds after the last page connected to it is closed (`Sabpoles:IdleShutdownSeconds`, 0 for never), or after two minutes if none ever connects. Loading takes them out, since a loaded world can't be repeated from an address. The top
left shows the seed and current tick, along with ticks per second of real time, also as a percentage of normal speed
(250), how many times a second the world is being drawn if it's on screen, and how many sabpoles are alive.

That depends on every tick being worth a fixed 4 ms of simulation, which Sabric's `GameClock`
guarantees: in a lag spike it runs fewer ticks and drops the time it owes, so the simulation falls
behind real time rather than taking a longer step. Other Sabric games drive physics off the frame
timestamp; this one must not, or runs stop being repeatable.

`Sab39.Sabpoles.Probe` runs a seed headlessly, ticked exactly as the clock ticks it, and reports
population, plants, generations, trait spreads, pairwise genetic distance, and what came of every
collision against what the fertility symbol showed. A run in server mode is the same .NET as the
probe; a WebAssembly run in the browser may differ in the last bits of maths functions, which in a
chaotic simulation is enough to diverge eventually.

**Saving and loading.** The Save button downloads the world as a `.sabpoles` file, which is a zip: `world.json`, the history of its
population, every mutation its sabpoles have, and a pair of JSON files for each sabpole, one for what it was born as and one for its state. Load, on the start screen, opens a
saved one, which carries on exactly as the original would have, random numbers included: `SeededRandom` is .NET's own seeded algorithm with its
state exposed. What's in the files is in `WIP/save-format.md`. Only worlds in the current format can be loaded, but settings can be from older ones too. A saved world can be loaded
with another seed in place of its own, for a different run from the same start. A spinner covers the page until it's loaded. Exit goes back to the start screen without saving.

## Settings

**Each world has its own rules and random numbers**, in a `World` that everything in it shares. So any number of runs can go at once
in the same process, on one thread or several, each with different settings and each repeatable.

The rules are settable properties of classes marked `[Settings]`: `WorldRules` in the Universe project for the world itself, and in the Evolution project one for each theme, such as `MovementSettings`.
`world.Get<MovementSettings>()` gives a world's own. A rule defined from another follows it rather than being
settable. `Settings.All` lists them all. Each has a `[Rule]` attribute with its group and its limits, and what it does is
read from the comments on it, so adding a property with both is all it takes to add a setting. A new class of them only has to have a name ending in `Settings`. Every type of
mutation gets a setting for how likely it is by itself.

**The settings screen** comes between choosing a world, new or saved, and it running, with a button to start it. The same settings open over the left of a
running world with the Settings button, and close with it or with the × in their corner. A change takes effect straight away, running or not, except that the size
of the grid's squares can't be changed once there's a world. Any that differ from what the genesis or saved world had are marked,
with a button to put them back.

**Saving and loading only the settings**, from either place. Saving them makes a saved world
with nothing in it yet and no seed, so the file does as a genesis too. They can be loaded from any saved world, however old, leaving everything else in it
behind. That replaces every setting, with the default for any the file doesn't mention, except that a world that's already laid out keeps its grid.

## Speed

Pause, half, normal, double and warp, by the buttons along the top. P pauses, and resumes at the speed it was at.

**Warp** runs the world as fast as it can. It runs ticks in short bursts on the page's own thread rather than when the browser asks for
frames. The world is only drawn once a second then, all of it together (`WorldDrawing`), however fast it's running. Only what the
camera brings into view is drawn sooner.

## The dashboard

**World and Dashboard**, also along the top, switch between the world itself and how its population is doing, at any speed. None of the
world is drawn while the dashboard shows.

**The numbers along the top** stay there while the graphs scroll. After the world's age and how many sabpoles there are, the rest scroll
sideways if they don't fit. A peak is the highest there's been at any time. In the last five simulated minutes, + is how many were
born, * how many founders were spawned and - how many died. Eyes and claws are counted only among those with any.

**The graphs** are two to a row if there's room. Drag one by the handle beside its name to move it, or use the arrow
keys on that, and take it away with its ×. The space after the last of them is for adding another, and for saving which ones are there to a file, loading
it again or going back to the ones there are to start with. The browser remembers them for next time. `Graph.All` lists every one there is, so adding one there is
all it takes for it to be offered. These are there to start with:

- **Sabpoles over time**, in five bands of age. Where the bands divide goes by every age there's been over the whole history, a fifth of
  it in each, rather than by the ages at the time. So early on, before any could be old, it's all one band.
- **Generations over time**, lighter the more there were of a generation, with the median as a white line. The lightest is the most there
  have been of any generation at any time. Past 200 generations, several share each row.
- **Generations now**, in up to 30 bars.

These can be added:

- **over time and now, like generations:** ages, energy, health, body, fin and tail sizes, neurons, connections, eyes, how long pregnancies take, and how
  much of what's changed in each sabpole's brain is really learned. Any type of organ can add more of these, with an `OrganMeasure`;
- **hues**, over time and now, both drawn in the hues themselves, ten degrees at a time, with most sabpoles near the middle. Hues go round in a circle, so which one's in the middle drifts along with the average, smoothed over about ten minutes (`HueMiddles`), and over time there's a scale at each end. That one's a rainbow, each hue going from black for none up to its full colour for the most sabpoles there have ever been of any one;
- **what happens:** births, deaths and founders, life expectancy, causes of death, tries at mating and what came of them, and how many children each has in its
  life. Each point covers the last minute, or longer once there's a lot of history;
- **what energy is spent on**, as shares;
- **the world:** plants, their area, how many have trunks and how many are only trunks, how many separate clusters of them have at least 10 sabpoles living in them, nourishment in the ground, and how many corpses there are;
- **eating meat:** how many have a stomach that works, and how much of their energy came from meat;
- **claws:** how many have any, and how many have a stomach as well;
- **how far weights have moved, learned or not:** on average since birth, and how much of that is in connections that have really learned something (see "Learning against chance"). Another has how many connections learning has pushed far enough past chance;
- **genetics:** how different any two sabpoles are on average, and how many separate groups they're in, which might show species emerging. Comparing
  sabpoles takes a while, so `GeneticSurvey` compares 30 sabpoles, a few pairs a second, and starts again when it's done.

A death's cause is the first of these that fits: giving birth, running out of health, being within a second of being born,
old age, which is being worn out enough that even a well-fed sabpole starts to die of it, and otherwise hunger.

What they show is `PopulationHistory`, which takes stock once a simulated second at every speed. It keeps fewer samples the longer it gets, but
peaks and ages count every one. It's saved with the world and carries on from there when it's loaded.

## The probe's options

The probe's `--genesis` picks what the world starts from, or a saved file to carry
on from, `--set Name=Value` changes a rule before the run, `--list-rules` lists
them, and `--result FILE` appends what came of the run as a line of JSON: outcome, when the
population was established and when founding first started again, how many founders there have been, and every `--snapshot` seconds
the living population by generation, mean energy, how many are ready to mate, how far each is from
its nearest neighbour, and collisions by outcome and deaths since the snapshot before. In `lively`, where founding fades rather
than stopping, being established only means having reached the population where no founders come, and founding starts again
whenever it drops below that. `--save FILE` saves
the world as the run ends, to load or carry on from, and `--save-every S` saves it every S simulated seconds
on the way too, keeping the `--keep N` most recent. Carrying on from any of them gives the same run as never
having stopped. `Utils/Search-StableRules.ps1` runs the probe endlessly with
random seeds and randomly tweaked rules, rebuilding it and rereading the starting values before
each run, for 30 minutes of simulation each or until a population
falls back to re-founding, appending each result to `Utils/stability-sweep.local.jsonl`; Stuart
runs it.

## Searching for good settings

`Utils/Search-GoodSettings.ps1` looks for settings that make good worlds, unattended for as long as it's given, running many worlds at once. Each
has a process of its own, since worlds in the same one hold each other up so much, mostly over memory, that 24 at once get through three times less. The code is in `Sab39.Sabpoles.Probe/Searching`. What counts as good and what it's allowed to change are in `Utils/search.json`:

- **The population** gets to 200, and then settles at anything within one and a half times of 200 to 400, as an average over a minute. The nearer it is to that, the better, but by less than the rest of these. It's allowed one peak above and one dip below on the
  way, but once it's been in range for an hour it can't leave again. Once it's been in range for half an hour, it can't boom or crash either: more than double or halve within half an hour. Falling below 100, where founding starts, ends it at any time.
- **The median generation** has risen in a straight line ever since the world first got past 100 sabpoles, by how well a line fits it. That
  only has to be so from two hours in range, since before that a slow start is too much of the line.
- **Separate clusters or species:** there are at least two of one or the other by the end of each stage, as an average over the last quarter of it. A cluster is plants with no gap between them of 30 or more, with at
  least 10 sabpoles living there. Species are the genetically separate groups that the dashboard counts.
- **Fins, a tail and a brain:** from two hours in range, more than half have fins, a tail and at least three connected neurons (see "Brains"), all at once. An eye as well is a strong bonus, but nothing needs one.
- **Brains** have at least as many neurons and connections by eight hours as when it settled, give or take 5%.

Settings have to get through four stages: 1 hour in range in one world, 2 in two, 4 in three and 8 in four, each world with a seed of its own
and carrying on from the stage before. It starts with random changes to `lively`, then mostly tries variations on the best so far and mixtures of them.
Worlds with nothing changed run alongside, to compare with. When settings get through everything, it tries them again with each change put back,
to see which were needed.

**It can meet the goals by cheating**, such as by making everything free so that nothing ever dies. Rather than trying to rule that out beforehand, a
batch reports what it found and Stuart decides what to lock or limit in `search.json` for the next one, which can start from the best of an earlier one
that's still allowed. So the report has what might give it away: what changed, births and deaths, life expectancy, what they die of and spend energy on,
and whether those with fins, a tail or eyes live longer or have more children than those without. For now the only limit is that founding stops by 100
sabpoles, besides locking balancing, and what only affects speed or looks. Since `lively` has balancing on, whether a new search should is still to be decided:
see `WIP/running-worlds.md`.

Each batch is a folder in `Worlds/Searches` with the report, a save of every world that got anywhere, and its own copy of the probe, so
that building doesn't affect it. It can be stopped and carried on with. `judge`, as the probe's first argument, measures saved worlds by the same goals, from
their history.

## Who runs what

Only probe when Stuart asks: otherwise he does the runs himself, since his own run usually tells
him the same and probing costs usage. A probe run goes in the background, so he can start a run of
his own without waiting, and builds and runs in Release, which doesn't touch the Debug output his
run uses.

## Existing libraries

The fun part of this project is playing with the simulation: tweaking the rules of the world and
seeing what it does. Reinventing wheels isn't a goal here, so existing libraries (for neural
networks or anything else) are welcome wherever they help. Using one is only a problem when it ties
our hands and prevents some behaviour we want.

## Fixed now, maybe a gene later

Many parameters could reasonably be either fixed or genetic. Where that's hard to decide, it's
fixed, and goes on this list of things that might become genes later. Most are settings.

Currently on the list:

- How far between birth weights and learned weights an offspring's fall.
- How often the brain steps.
- How plastic a new connection is, and how steeply drift past that is damped.
- How long the cooldowns after fathering, after giving birth and after deciding whether to mate last, and how long
  how mating went is felt for.
- How near adult size counts as full grown.
- How much genes drift.
- How big the random nudges that learning tries out are, how often they come, how long they last before and while they're judged, how much of each stays regardless, and how strongly
  sabpoles learn.
- How long the running average of satisfaction remembers, and the one that change neurons compare with.
- How long bumping, others' failed tries at mating, getting to where it could eat and giving birth are noticed for, and how fast counts as fast.
- How much energy it takes to age: to make everything dearer and weaker by a factor of e.
- How much it ages in an hour whatever it spends.
- How likely each type of mutation is, and how much rarer another eye is the more there are already.
- What a newly evolved eye, rods, cone, stomach or claw is like.
- How much energy comes of what's in a stomach.
- How much each mutation only one of two sabpoles has counts towards genetic distance.

## World

The arena is a pacman-unbounded topological donut: the edges wrap around, and everything - vision,
eating, bumping, plant room and crowding, nourishment - measures the short way round.

The standard setup for this kind of sim:

- Plants spawn randomly across the map.
- Creatures have genes controlling their behaviour, eat food, and die when they run out of energy.
- Creatures reproduce with slight mutations.

The world is 900 by 600, much bigger than a screen, and is a **grid of 10-unit squares**. Each
square holds the plants growing in it, the corpses lying in it, the sabpoles whose centres are in it (moved to another when they leave it, as
they move), and how nourished its ground is. Anything that needs finding by where it is goes
through the grid, and lookups take a distance rather than assuming everything is within a square's
neighbours, so bigger sabpoles or longer sight just look at more squares. Sabpoles are game objects;
plants and corpses are only data in their squares.

**Physics is our own.** There's no physics library: the little this needs is easier to write than
to make a library wrap. Sabpoles swim against the water's drag (applied as Box2D applies damping) and bounce
off each other as circles, perfectly elastically and without friction, their mass being their area.
Two that start touching get their chance to mate.

**Let there be light.** The world starts empty. Every so often a drop of nourishment lands
somewhere at random, most in the middle and falling off as a bell curve. Plants sprout and grow
where it's fertile, and whenever there's a thicket - enough fresh plant area round one spot, with no
sabpole within a set distance - a batch of founders is spawned into it as babies, at
least some seconds apart. Once the population has reached the starting number, founding
stops. If it falls well short again, founding starts again until it's back to the starting number. But if `FoundingFades`, as in `lively`,
founders fade out as the population grows instead, and back in as it shrinks. In `lively`, they come at their full rate up to 20
sabpoles, slowing evenly to none at 175. What that does to worlds is in
`WIP/ecosystem-stability.md`.

**Drops never stop, and go by how much of the world plants and corpses cover.** How long until the next drop, how much it leaves and how far it reaches are each picked from a
range. The scarcer those are, the more often drops come and the bigger they can get. With none, they come as often as they ever do, and can be as big as the range allows. Each `DropHalvingCover` of
the world that they cover between them halves what's above the least there ever is, `LeastDropping`, where they're a tenth as often and hardly bigger than the smallest. How many sabpoles there are makes no difference.

**Currents.** The water can move: a steady flow, plus a varying part, a pattern that changes over time and
wraps with the world, plus eddies among the plants. The varying part isn't only swirls, so there are places where the water comes together and
what drifts in it gathers. Its pattern comes from the seed and the time alone. Currents carry nourishment from square to square, and sabpoles along with it: at
the water's own speed up to a set mass, and in inverse proportion to mass past that. Plants stay put.
The tail turns a sabpole to face the way it's moving through the water, not over the ground.

**Plants make the water more turbulent, rather than reducing how much it moves.** They block what would sweep sabpoles away into open water, and eddies swirl
them around inside the plants instead, so that founders still bump into each other. It's also meant to keep clusters of plants self-contained until sabpoles
evolve to survive longer journeys: those swept out die in open water, which makes it fertile, and then plants grow there and connect the clusters.

- **The steady and varying parts** each lose speed in proportion to how much of a rough cone upstream is thicket, the nearest counting most, up to `SteadyBlocking` and
  `VariationBlocking` of it. So there are fairly still pools behind clusters of plants. Upstream is wherever that part is coming from there just then, which for the varying part is different from place to
  place and over time. `ShelterReach` and `ShelterSpread` are how long and wide the cone is.
- **What counts as thicket** is anywhere plants cover at least `BlockingPlantCover` of the ground, for blocking, or `EddyPlantCover`, for eddies. Both are about what it takes for founders to
  come. Trunks count as much as plants do, but not twice where a plant is on top of its own. Thinner plants block in proportion. It goes by an average over everything within `PlantSmoothing`, so gaps between plants don't matter.
- **Eddies** come and go wherever there's thicket, each fading in, fading out and gone in about `EddyDuration`. The water in one flows round
  a circle centred among the plants, spiralling in a little. A small circle with dense plants all round is whole, all the way in to its centre. Any other
  is an arc of its circle. The water moves for some way either side of the circle too, `EddyBreadth` of its radius, nearly as fast for most of that. They tend to go the same way round as others nearby.
- **Arcs curve in towards the middle of the thicket**, so that they bring sabpoles back from its edge rather than sweeping them out to it. Each starts near where its circle is furthest out,
  and turns inwards from there. The middle goes by the thicket within `EddyInwardReach`, and `EddyInwardness` is how many of them have to do this.
- **Eddies only overlap so much**, up to `EddyOverlap`, though a new one can take over from one that's fading out.
- **Crowds calm eddies.** Every `EddyHalvingCrowd` sabpoles for each 1,000 square units within `EddyCrowdReach` of where one begins halve how strong it is, and how likely it is to begin at all. So a few sabpoles get
  moved around their thicket for free, but as they multiply they need ways of their own to get around.
- **Eddies never push anything out into open water.** There has to be thicket everywhere one flows, and for `EddyMargin` all round. That's
  checked again every second, and if the plants have gone it fades out early.

The Currents button along the top draws all this over the world: an arrow in every grid square, longer the faster the water is going there, and a line along each eddy, as
strong as the eddy is.

**A genesis** is what a new world starts from: its rules. It's only a saved world with nothing in it yet, so any saved file with no sabpoles does as one too. The built-in ones are
JSON files in `Sab39.Sabpoles.Engine/Genesis`. For now there's only `lively`, whose rules are just the defaults, most of which Stuart arrived at by playing with it. Drops of nourishment are frequent, and vary in size, intensity and how far
apart they are. Founders come one at a time, up to every second, into any thicket picked at random, neither towards other sabpoles nor away from them. Eddies mostly keep them in their thickets and move them around there. It holds the
population in range (see "Balancing the population").

**Founders are the same in every world for now**, made by `Founders` and `FounderMutation` in the Evolution project. They're minimal: tiny, quick to mature, being born at anything from 0.7 to 0.95 of adult size, with no eyes,
fins or tail. Willingness to father and to eat are at maximum, and willingness to mother
goes only by how full of energy they are: 12% when they're a quarter full, half when they're half full, and 88% when they're three quarters full. Currents carry them about, which is how they meet, and with nothing to exert
they live long unless they mate a lot. The numbers are guesses.

Seedlings **sprout from fertile ground**, wherever it is and whether or not any plant is near: tries
at a rate proportional to how much fertile ground there is, each somewhere picked in proportion to
how fertile it is. One takes root as often as the ground there isn't crowded - the square of how
many plants are very near, so a few right on top of the spot stop it - and only if no plant is
already there and the square can spare a seedling's nourishment with a reserve over for it to grow
on. Sprouting also slows by the square of how close the world is to a cap on the number of plants,
and stops at it.

**Fertility comes from nourishment.** Each square's nourishment gets a twentieth of a unit for every unit of plant
area eaten there, a trickle from every sabpole just for being there, a lot from corpses decaying
there, and some back from plants dying there; seedlings and growth use it up. Plants aren't meant to give back enough to keep themselves going, so that drops make up the rest, but
with sabpoles living among them they are. Five times a second
every square loses a fraction of it, and a very little more however much it has (`NourishmentLossPerSecond`), so that open water with nothing feeding it holds none at all. It also blends towards its neighbours, so what's left in one place
smooths out into a wide hill, and it's read blended between square centres so there are no edges.
Fertility rises with nourishment and levels off towards full. The view shows fertile ground as a
faint warm tint behind the plants: a soft spot on each fertile square, fading out over its
neighbours so they blend.

**Each square only gets so much from sabpoles**, however many live or die there: `PresenceNourishmentCap` a second from living, and `DeathNourishmentCap` from corpses, eaten or not, which it takes about `DeathNourishmentCapTime` to be able to have again. So sabpoles in small groups each leave more than those in crowds.

**Plants** are discs holding energy in proportion to their area. Each grows at a constant increase
in area per second (so radius grows as a square root), paying the square under it nourishment for
every bit of area it gains - more the bigger it already is, so how nourished the ground is sets how
big plants get. It stops growing for good when it touches another plant, is being eaten faster than
it grows, or its square can't pay. Then it starts dying: over half a minute it fades from green to
brown on screen, and to grey as far as eyes are concerned, giving its nourishment back to its
square as it goes, though much less if it has a trunk, and then it's gone. A dying plant is still edible but worth less in proportion
to how fresh it still is, and counts for that much less towards a thicket too. Plants grow and die
five times a second rather than every tick.

**Trunks.** A plant that gets to `TrunkFormingRadius` has a trunk, reaching `TrunkRadiusFraction` of the biggest radius it's had. It never shrinks, and stays when the rest has been eaten or has died. It can't be eaten, nothing
else can grow over it, and it counts as a plant for currents, eddies and how often nourishment drops, but not for founders. So thickets last, and go on sheltering what's in them, when they've been grazed bare.

- **Growing back** takes only `RegrowthCooldown` and having `RegrowthNourishment` in the ground, much less than a seedling needs. For its area it uses up `RegrowthCost` as much as other growth does, or whatever there is if that's less, without stopping, and it's `RegrowthSpeed` times as fast as usual until it's as big as it takes to have a trunk that size.
- **Eyes see bare trunks** in the plant's own hue, but as if they were only `TrunkApparentSize` as big as they are.
- **On screen** they're a brown disc, with an outline of them over the plant while it has one.
- **Trunks starve** while they're ready to grow back but there isn't enough nourishment, faster the less there is: hardly at all where there's only just too little, and `TrunkStarvingSpeed` times as fast where there's none. They die once that comes to `TrunkStarvingTime`, so after 2.5 minutes on
  completely bare ground, or 5 where there's half what they need. Growing back starts it again.
- **They give little back**, since growing back is cheap: `TrunkedDyingNourishmentPerArea` as what's above the trunk dies, and `DyingTrunkNourishmentPerArea`, all at once, when the trunk does.

**Corpses.** A sabpole that dies leaves one, as big as it was: a reddish-brown circle that others swim through, redder the richer it is and greyer the poorer (`HalfColourCorpseRichness`), without ever getting as red as can be, to cones as well as on screen. On screen the poorer ones are paler too. It decays evenly over `CorpseDecayTime`, ten minutes, shrinking and leaving `DeathNourishmentPerArea` in the ground for what it loses. The water hardly
moves it, as if it were `CorpseWeight` times as heavy as a sabpole its size. How much there is to get out of it is its area times its richness, which stays the same as it shrinks.

**How rich a corpse is** goes by how much energy the sabpole could hold for its size when it wasn't pregnant, compared with usual (`CorpseRichness`), and how much it still had (`CorpseEnergyRichness`). So it's 1 for a usual one that starved and 4 for one that died full. Most that die by themselves have run out of energy, so killing one that's healthy is worth about three times as much. What's in its stomach doesn't count. All of
that is halved by every `HalfCorpseStomach` of its stomach's size, so a typical carnivore's is worth under a twentieth of a herbivore's. That always gives less energy than it was born with, so those that live on meat can't live on each other. Richness is only a number: what anything gets out of it is up to whatever eats it.

Calibrated against the fixed-size plants that came before: a radius-1 fresh plant holds the old 10
energy, and an adult founder swimming across one at the starting speed eats on average about 94% of
it.

## Representation

A sabpole is three things with different lifetimes:

- **Genome**: its mutations and gene values. What it passes on, apart from what it's learned.
- **Body**: made from the genome before it's born, and fixed for life. It's an organ that all the others are in: fins, a tail, eyes with rods and cones in them, everything it
  senses with and acts by, and the neurons and connections of its brain. `Phenotype` is the genome and body together.
- **State**: everything that changes during life: energy, health, age, size, pregnancy, current (learned)
  weights, what learning is trying out on top of them, the running satisfaction average, and what each neuron last output.

A `Sabpole` has a phenotype, and most of its state. The rest is in its organs and its brain. A body only ever belongs to one sabpole.

**Genes** are properties of organs, each with a range, how much it drifts, and whether it's circular. Every gene has a dimorphism (see Reproduction), except for those of
connections. Circular genes blend the short way round.

## Organs

Everything about what an organ does is in its own class, found by its `[Organ]` attribute. `Sabpole` only gets them all to do it in the right order. An organ takes part in as much of that as it implements:

| | |
|---|---|
| `ISense` | senses something, once for each step of the brain |
| `IMovingOrgan` | pushes its sabpole along, slows it or turns it |
| `IBrakingOrgan` | helps with holding still, the cheapest first |
| `IActiveOrgan` | does something of its own whenever its sabpole lives: see "Living" |
| `ITouchingOrgan` | takes notice of touching another sabpole |

What's true of a whole type is in static members with defaults, and a type of its own can override any of them:

- **Costs** are worked out for all of a sabpole's organs of one type together, from an `OrganCostContext`: what they cost to have, and to use as they're being used, how many parts they count as for pregnancy
  and birth, and how much heavier they make it. That has the world and the sabpole too, so costs can go by anything about either, and help with those that go up faster than evenly. Several types can be counted as one, as
  every kind of neuron is.
- **State** that changes during life is any property marked `[State]`, and is saved.
- **Built in** ones, which every body has, have a `BuiltInId`.

**Eating and reproduction are part of the body itself for now**, in files of their own beside it, as is what feels good and bad.

What still takes more than new classes there: drawing them, which is all in `SabpoleView`, and anything new about the world itself.

## Brains

Each creature has a simple neural network controlling its behaviour.

**What there is.** Each of these has a class of its own in the Evolution project:

- **Every body has receptors** for: always 1, always 0, energy, health, food being touched (-1 for none, up to 1 for as much as its own area: see "Eating"), how fast it's eating, how its last try at mating went (fading), how far along a pregnancy is, bumping another sabpole (fading), another's failed try
  at mating with it (fading), how fast it's moving and how fast it's turning. Each eye's rods, each cone, and which way what the eye sees is, are receptors too, and each sense of smell has two: see "Seeing" and "Smelling". A stomach has one for how full it is.
- **Every body has effectors** for willingness to eat, to mother and to father. **Thrust** comes with fins or a tail, and **turning** with a tail. Each claw has one for how far it's **extended**.

**Connections exist or they don't.** One that exists can have any weight, including zero, and one that
doesn't isn't the same as one at zero. They come and go only by mutation and inheritance, never during
life. A connection can come from anything, effectors included, and go to any neuron or effector, itself
included. There are no biases: a connection from what's always 1 does the same job, and learns like any other.

**Evaluation.** Each neuron is `tanh` of what it makes of its inputs' activations from the
*previous* brain step, times their weights:

- **an adding neuron**, and every effector, adds them up.
- **a multiplying neuron** multiplies what comes from whatever it formed after by one plus everything else. So with nothing else
  coming in it's just like an adding one, and a weak connection from something else changes it only a little. A
  connection of -1 from what's always 1 cancels the one, to multiply by only what else comes in.
- **highest and lowest neurons** take only the highest or lowest. So with only one thing coming in they're just like an adding one, and a connection
  from what's always 0 as well stops a highest one going below 0 or a lowest one above it. What comes from halves of the same thing is added up first, since each only passes
  on half as much.
- **a change neuron** adds them up and takes away the average of that over the last couple of seconds, so it goes by how
  they're changing, and is 0 while they stay the same.

Recurrence and short-term memory come free, and nothing needs ordering into
layers. The brain steps at a fixed rate, 20 times a second, less often than the 4 ms engine tick.
Each sabpole looks just before its brain steps, and swims by its outputs every tick.

**Living.** A sabpole ages, pays for everything but events, heals, grows, carries any child and eats just before each step of its brain rather than every tick, or ten times a second if its
brain is slower than that. A brain's outputs only change when it steps, so what it's willing and trying to do has been the same for all the time it's paying for. How hard it swims, turns and
holds still is added up every tick, so nothing is free for being timed well. Mating and giving birth are paid for when they happen. How the water's moving where it is gets worked out then too, and carries it along the same way until the next time.

A neuron that can't be reached from any receptor but the one that's always 0, or can't reach any effector, is useless: it's still there, but does nothing, costs nothing and
doesn't mutate, and nor do its connections.

**Connected neurons** are those with a way from a receptor and a way to an effector by connections that aren't blank (see "Blank wires"). The rest can't do anything until something's learned. It goes by what a sabpole was born with, so what it's learned only counts in
its children. The dashboard's graphs of neurons show how many are connected beside how many there are in all.

**Lifetime learning.** A creature's network learns over its life. Offspring get weights
somewhere between what their parents had *at birth* and what they had *learned* by the time of
reproduction.

Learning is driven by **satisfaction**. For now what satisfies them is the same for all of them. These add up, to no more than 1 either way,
and each has a setting for how strong it is:

| Feels good | | Feels bad | |
|---|---|---|---|
| Mating that works | 1, fading | Starving: nothing at a quarter full, all of it at empty | 0.6 |
| Giving birth | 1, fading | A child that can't grow for want of energy | 0.3 |
| Eating as fast as it can | 0.3 | Mating that fails | 0.1, fading |
| Getting to where it could eat, from where it couldn't, even if it's too full or isn't willing to | 0.2, fading | | |
| Each smell getting stronger, by `FastScentRise` a second or more | 0.15 | | |
| Each smell, as strong as can be | 0.05 | | |
| A child growing at full speed inside | 0.2 | Losing health: all of it for a fifth or more of what it could have | 1, fading |
| Healing as fast as it can | 0.1 | Being less healthy than it could be at its age: nothing at that, all of it nearly dead | 0.3 |

The rule is
weight perturbation: every `NudgeInterval`, a quarter of a second, each weight gets a little random nudge to try out, so there are always about a dozen at once. Each stays as it is for `NudgeHold`, two seconds, so that it has time to make a difference, and then fades away over `NudgeFade`, one more. As it
fades, it's kept if things feel good, by however much they do, and if they feel bad the weight goes the other way instead. So what it learns is
whatever it was trying for the couple of seconds before things got better. Others start and end at other times, which tells those that made a difference from those that didn't. A tenth of each nudge stays whatever happens, so weights
still drift a little at random.

**How things feel** is how much better or worse than usual satisfaction is, usual being its average over the last ten seconds or so. Nothing that stays the same teaches
anything, but a feeling that passes is followed by a weaker one the other way, as things go back to usual.

**Pain is the exception.** Being hurt by more than half of the health it could have (`AgonizingInjury`) feels worse than usual for as long as it lasts, up to `AgonyDissatisfaction`, whatever usual has come to be. So it isn't something a sabpole gets used to.

**Learning against chance.** Every weight learns from the same feelings, whether or not it had anything to do with them, so learning moves them all, in directions that are only luck unless what was being tried out made things feel better or worse. Each brain keeps track of how far luck alone would have pushed any of its weights
by now, given how things have felt (`Brain.Chance`). It's squared, so that it makes no difference which way, and the same for all of them. A connection has really learned something if learning's pushed it at least `BlankKeptBeyondChance` times as far as that, before plasticity holds any of it back, and its weight has moved at least `BlankKeptWeight` the same way.

**Plasticity.** Each connection has a plasticity: how far its weight can drift from its birth value
before a change that would take it further away is reduced, exponentially in how far away it already
is. There's no fixed bound, only a probabilistic one, except that a connection with no plasticity at
all never changes. A new connection has a quarter of its weight's size
plus 0.05, so one that starts near zero is likely to stay near zero while one that starts large has
more room to learn. After that it's inherited: a child's is the midpoint of its parents' plus a
little drift.

In the end, what a creature finds satisfying must be able to evolve, not be built in: "mating feels good,
getting bitten feels bad, being well fed feels good, starving feels bad" should all be things that
can emerge.

## Mutation

**Everything a sabpole has beyond what every body has comes from a mutation**, each with an identity of its own. Two sabpoles have the same mutation only if they both
inherited it. A child gets every mutation both parents have, and each that only one has half the time. Mutations are never lost, only undone by others.

**An organ that both parents have is always passed on**, even if they got it from different mutations: a child that would have inherited neither gets one of them. Once in a while, about four times in a
thousand, what other mutations do to it means it still doesn't. It's mostly that a neuron is missing, and its connections with it, and only about one child in thirty loses anything that way.

**New mutations.** Each organ a child has gets a chance at each type of mutation that applies to it, so the more complex it is, the more it mutates:

How likely each is is a setting.

**Small brains gain more.** Neurons only come from connections and other neurons, and founders have next to none of either. So with no more than `FullBoostNeurons` hidden neurons, each kind of neuron is `FirstNeuronBoost` times as likely to form, and with no connections, gaining
one is `FirstConnectionBoost` times as likely. Every `NeuronBoostHalving` neurons past that, or `ConnectionBoostHalving` connections, halve how much more that is than usual.

| What it happens to | What can happen |
|---|---|
| The body | gain fins, a tail, a stomach, a sense of smell, an eye or a claw; each eye it has already makes another eye half as likely, and the same goes for claws. A stomach brings fins with it if there aren't any, but each is lost without the other |
| Fins, a tail, a stomach, a sense of smell, a claw | lose them |
| Any receptor, neurons and effectors included | gain a weak connection to something |
| A connection | form a neuron of any kind in the middle of it, or lose it if it's blank or its weight is near zero |
| A neuron | split, or be lost |
| An eye | gain rods or a cone, split, or be lost |
| Rods, a cone | be lost, and an eye with nothing left to see by goes too; a cone can also split |

**Splits are behaviour-preserving.** A neuron's halves have everything that went into it, and each passes on half of what it did. An eye's or cone's halves are half as
sensitive, and connections from which way each half of an eye sees things are half as strong. Losing half of a neuron that split merges it back into one, and losing one that formed on a connection brings the connection back. A change neuron forms beside the
connection rather than replacing it, since it can't pass on what that did.

**Blank wires.** Nothing that evolves comes wired up to do anything in particular. Each new receptor or effector comes with `BlankConnections` connections with weights of zero, to or from random places, and each new neuron with `NeuronBlankConnections` into it and as many out, besides those it formed on. They do nothing
until learning finds a use for them, and are plastic enough for it to (`BlankPlasticity`). One stays at exactly zero in children, without drifting, unless it's really learned something (see "Learning against chance"). Then it's inherited like any other. While it's blank it's
8 times as likely to be lost, by a type of mutation of its own that counts for nothing in hue or distance, and a neuron is only `BlankNeuronChance` times as likely to form on it, with the connection out of it still blank. Neurons that take the highest or lowest get none into them, since even zero would change what those do.

**New eyes** can look any way, but the nearer to straight ahead the likelier: half are within 23 degrees. One starts with rods a third of the time. Otherwise
it's a cone that's as likely to be near the plants' green, meat's reddish brown or the
sabpole's own hue, nearly absolute for the first two and nearly relative to its own for the last (see Seeing). Near is only likelier: any hue and anything from
absolute to relative is possible.

**New claws** can be anywhere, but the nearer to 45 degrees either side of straight ahead the likelier: over half are within 15 degrees of that. They're three quarters as likely as eyes to begin with.

**Mutability** is a gene: how much a child's genes drift is multiplied by the midpoint of its parents', and how likely new mutations are by its own. It goes from 0.1 to 1, and
founders have it at 1. It isn't applied to its own drift, or a low one could hardly ever go back up.

**Hue** isn't a gene. Each mutation shifts it at random, by about 9 degrees times however much that type of mutation counts for in how different sabpoles are (see "Fertility"), so that they look about as different as they are. That's 27 for gaining fins, 9 for losing them, and 4.5 for a connection. That's enough for a few of them to have got to the hues furthest from the founders' after about four hours. Each sabpole has a shift of its own as well that it doesn't pass on. Losing a blank connection doesn't count for anything, so it doesn't shift it at all.

## Body and appearance

Creatures are tadpole-shaped, not purely circular, to fit the name.

They start out as fairly boring blobs with a few eyeballs, and grow personality as their eyeballs
and fins evolve, both being parameterised by their genes. Each has a single colour.

**Growth.** Size changes over a lifetime, along a growth curve controlled by a gene or two. It grows more slowly the
less full of energy it is, so a hungry one waits for food rather than spending the last of its energy on growing. A
newborn's size is a gene of its own, as a fraction of its adult radius. A founder starts at the size its genes would
have it born at.

**Showing state.** Colour saturation is proportional to energy as a fraction of capacity, so a
sabpole fades as it starves and dies when it turns grey. It fades to black instead the worse it's hurt, and a red line round its body throbs, there for more of the time the worse that is. Only being old doesn't do either. Whenever a claw hurts one, a red drop flies off it and fades (`Splashes`), with an area that goes by how much health it lost and how big it is. Pregnancy shows as a smaller circle in the
belly, towards the back and to the right. A stomach shows as an ellipse further forward on the left, as big as its size gene says, filled from the back as far as a line across it, in the same colour as a corpse as rich as what's in it. Claws stick out from the skin as far as they're extended, wider the stronger they are. When it could try to mate (full grown, not pregnant, not cooling down), the belly shows a small circle
with a diagonal arrow and a cross pointing towards the tail: the arrow is as long as readiness to
father and the cross as readiness to mother, each being the chance that it tries that role on contact, certain
at full length. A role cooling down shows as empty.

**Showing genes.** Fins on each side grow with muscle strength (by its square root), and the tail's
length is the tail-length gene, both relative to the founders' values. Both go by the gene alone,
so they don't shrink with age. The fins flap while it thrusts, faster and wider the harder, and the
tail swings into the turn while it steers.

**Generation column.** A column fixed down the right of the screen has a marker for every living
sabpole, in its colour, with its generation number in it, rising as it wears out (to the top about where even a
well-fed one starts dying of age)
and shifted sideways with energy so they don't all pile up. It sits beside the game rather than
over it, opaque, taking whatever width is left once the game is exactly 3:2 at full height (with a
minimum), so on a wide enough window the game fills its area exactly. On any other shape the view
shows a little more one way, and what's drawn round the edges follows the view's real size.

**Camera.** The arena is looked at through a Sabric camera: drag to pan, wheel to zoom about the
pointer, from the whole world down to six times a screenful of 300 by 200. Panning wraps
round the world. The ground - fertility tint and plants - is drawn square by square for whatever the
camera can see plus a margin, squares past the world's edge being the other side's. Sabpoles are drawn as one layer, copied wherever the view runs off an edge. P pauses and resumes;
the camera still moves while paused.

**Drawing less.** In server mode everything that changes on screen has to be sent to the browser, so
as little as possible does:

- **Plants** redraw themselves straight away only when they're eaten. Anything else about a square's
  plants - growing, dying, coming or going - refreshes the square no more than once a second of real
  time, since it changes slowly.
- **A sabpole off screen**, copies included, isn't drawn at all: it takes itself out of the page as
  it leaves, and is drawn again when it or the camera comes back.
- **The smaller a sabpole looks on screen**, the less of it is drawn: below a certain size the brain,
  fertility symbol, mating signs, irises and pupils go, leaving eyes as plain dots that still brighten
  with what they see, and below a smaller one the eyes, fins and pregnancy too,
  leaving the body and tail.
- **Numbers are rounded** to about what can be seen - colours to whole degrees and percentages,
  places in the world to a hundredth of a unit - so that a change too small to see isn't sent.
- **Only a brain's strongest connections** are drawn (see "Showing the brain").

## Health and aging

A sabpole dies if it runs out of either energy or health. Health is a fraction, and **everything a creature does costs one over that as much, and is only that effective**: swimming, holding still, deliberate turning and eating.

**Aging is the most health it can have**, falling exponentially as it wears out. One that's never hurt is always as healthy as it can be. It wears out by spending energy,
as a share of how much it can hold (`AgingExertion`), and, in worlds that have aging by time, by just being alive (`AgingPerHour`). The two add up. So one that hardly
exerts itself ages more slowly, and without aging by time hardly at all. At a wear of 1, it can have 1/e of the health it was born with. It never runs out altogether from that, so the old die of not getting enough energy. What it can hold for that is what it can when it isn't pregnant, plus what it would get from what's in its stomach right then. So a carnivore that's just eaten ages more slowly for exerting itself, and one with nothing in its stomach as fast as a herbivore. Being able to store more energy slows aging for anybody. How much it learns goes by the most health it could have, so being hurt makes no difference to that. Since
eating slows too, age stays deadly even in the richest thicket. The
tail's passive turning isn't weakened, since that's the water dragging on the tail rather than
anything the sabpole does. Nor is the energy a mother hands to her newborn, only the cost of birth.

**Healing** back up to the most it can have takes `HealingTime` from nearly dead if it isn't spending energy on anything else, and longer the more it is (`HealingHalvingExertion`): usually about half as long again. It only happens while it's more than `HealingEnergy` full of energy, or asleep (see "Sleeping"). It costs energy (`HealingCostPerArea`), no dearer for being unhealthy, or the badly hurt could never recover, and it doesn't wear it out. Only
claws hurt sabpoles: see "Claws".

## Reproduction

Creatures start out **cosexual**, able both to father and to mother. A population might evolve
toward being **gonochoric**, with separate sexes, or might not; whether it does is for evolution to
find out.

**Mating.** "Willingness to father" and "willingness to mother" are network outputs, present at all
times. When two creatures collide, each one might try to mate, in either role or both, which costs energy. The
chance for each role is its willingness times how full of energy it is, so a hungry one is less likely to try but still can. Here and for having children, and in its own sense of how much energy it has, what's in its stomach counts as energy, since it will be before long. It's put off mothering as often as the two
would be infertile (`DistantMotheringReluctance`), so it tries less with those very different from it. If both try, and between them they make a complementary mother-father pair, the
mother becomes pregnant. Nothing mates until it's full grown (within 5% of its adult size), and an
adult bumping into a juvenile doesn't try either. Neither role can be tried while pregnant. After trying to father, a
creature can't father again for 5 s; after giving birth, it can't mate in either role for 15 s;
and otherwise, whether it tried or not, it waits 1 s before deciding again.

Mating costs each of a pair 5% of its capacity when it works, and a try that comes to nothing only 1%. If both
could mother, only one does, chosen at random weighted by how ready each is to. Trying pushes the two
apart, four times as hard if nothing came of it, so that a pair that keeps failing doesn't stay together to keep trying.

**Pregnancy and birth.** How long a pregnancy lasts and what it costs go by the child alone. It lasts in
proportion to the child's area at birth, plus a set time for each part it has: each neuron, eye's rods and
cone, each claw, and having fins, a tail and a stomach, though ones smaller than usual count for less, by the square of their size. What eyes have counts for more the more eyes there are (see "What existing costs"). The two add up without compounding, so a part takes as long in a small child as in a big one. So it's about eight seconds for founders, and gets longer by itself as sabpoles evolve. The child grows steadily from nothing over
that time, as long as its mother has the energy.

**It waits for food.** It's born once it's done growing and its mother has enough energy to fill it and still be at least half full herself afterwards (`EnergyAfterBirth`), or is nearly as full as she can
get. Only how much energy she has matters, what's in her stomach included, not whether she's on a plant. The child also only grows at full speed while she'd have that much left after giving birth to it at the size it is now. With less it grows slower, and with only
just enough for the birth or less, not at all, so it doesn't outgrow what she can afford.

She can't hold it back for ever. `PregnancyPatienceFraction` is how much longer than it should take she can make it last: at 1, up to exactly twice as long. The least the child can have
grown by any time starts from nothing and speeds up steadily, reaching full speed just as that runs out. Then it's born whatever that does to her. She goes on paying to carry it while she waits.

The mother pays for all of that growth, and for carrying it: what being alive would cost
it, brain included, plus a quarter of what it would spend swimming and turning as hard as it can. All of that is a little dearer the more genetically different the child is from her,
by the same average that fertility goes by: usually less than a tenth.

She eats for two: she can hold more energy the bigger the child gets, up to 80% of what giving birth would cost her if she hadn't aged, on
top of her own capacity by the time it's born, filling it with energy included. So an older one, who really pays more, still has room for it. How full she is goes by that, so she's
hungrier and paler until she's eaten to match.

Giving birth costs her more on top, in proportion to the child's size, plus a set amount for each part it has in the same
way, which builds up as the child grows. Then she fills the newborn with energy, or gives it all she has left if that isn't enough, which kills her. A child
nearly as big as its mother, as many founders' are, takes more than she could hold if she weren't pregnant, so
she only survives it if she eats while she's carrying it, and there's pressure to be born smaller.

**A stomach pays for children.** Everything that carrying a child, giving birth to it and filling it with energy take comes straight out of its mother's stomach while there's anything in that, on top of what she's digesting anyway.

**Children very different from their mother are born weaker.** She gives as much as ever, but the child gets less of it the more different they are, by twice the average
difference (`DistantChildWeakness`). So at a tenth different it gets 80%, and from half different on it gets nothing and doesn't live. What it doesn't get becomes nourishment
in the ground.

**Dimorphism.** How much a characteristic is inherited from one parent or the other (chosen at
random) versus blended runs on a spectrum:

- fully blended: the child gets the midpoint of the parents' values;
- fully dimorphic: the child gets exactly the mother's or the father's value, at random;
- in between: a weighted average.

Where characteristics sit on that spectrum is itself meant to evolve, without any hardcoded notion
of groups of characteristics. Sustaining true dimorphism may need more than this.

As built: every gene but those of connections has its own dimorphism, from 0 (blended) to 1 (exactly the picked
parent's value), starting at 0.5. For each gene in each child, a parent is picked
at random, and the child gets the parents' blended dimorphism, plus some noise, of the way from
the midpoint to the picked parent's value: so 0.5 averages a 75/25 split, varying gene by gene.
Dimorphism itself blends, and so do connections' weights. A gene that only one parent has, because only it has the organ, isn't blended.

**Fins and tails are there or they aren't.** Neither can be smaller than a set size without being
absent altogether, and nor can rods or a cone, so going from none to some is a leap, big enough to matter, and whether it was
worth having shows in whether it spreads.

**Fertility.** The more different two parents are, the more likely the pairing is infertile: hardly ever if they're much alike, half the time at the mother's `HalfFertileDistance` gene, and nearly always soon after that. How suddenly is `FertilitySteepness`: a tenth less different than that is infertile 12% of the time, and a tenth more 96%. The
father's doesn't count. Founders' is `FoundersHalfFertileDistance`, 0.3, and it drifts slowly.
They still might try to mate, and still pay for trying, so there's an advantage to being
selective about whom to try with. A count above each sabpole of how many others it isn't more likely than not to be
fertile with exists but is switched off, being expensive; the probe reports the same for the whole population.

**How different they are** (`GeneticDistance`) is mostly by which mutations only one of them has, added up. An ordinary one counts for `MutationDistance`, 0.01. Gaining fins, a tail, a stomach, an eye or a claw counts for 3 times that,
gaining a sense of smell or forming a neuron for 2, gaining rods or a cone for 1.5, and gaining or losing a connection for half, as does splitting anything, since that leaves behaviour as it was. It shifts hue by as many times more or less than usual. Losing a connection that's still blank doesn't count at all. Those are only what's usual for each type, which can have some of its mutations count for more or less than others. Each mutation also varies a little of its own, and what it counts for is settled for good when it happens. But it can count for less in some sabpoles than in others, and then two that both have it differ by the difference. Gaining and losing a stomach count for nothing, so one whose stomach is dormant or lost is exactly as different from any other as if it had never gained it. The genes of anything that's useless in either of them don't count. **Only one of them having a stomach that works counts instead**, for `StomachDistance`, whichever mutation it came from and however big it is. So those living on meat and those living on plants can hardly breed with each other. The values of genes that both have
count a little as well: up to 0.1, by how far apart they are on average compared with how fast each drifts. It goes by what they were born with, not what they've learned, so it's the same all their lives, and each sabpole remembers it for every other it's come up with (`Sabpole.GetGeneticDistance`).

## Showing sabpoles

Eyes, fins and tails are drawn relative to usual sizes that are the same in every world, so that sabpoles from different worlds can be compared by eye.

**Showing the eyes.** Each eye is drawn from its own genes:

- **eyeball size** shows range (by its square root);
- **how far it bulges out of the skin** shows field of view: the founders' sit centred on the skin,
  wider fields bulge out and narrower ones sink in;
- **iris size** shows rods and cones together, and **the pupil's share of it** shows the rods'
  share: half the iris's radius for all cones, all of it for all rods, so the iris goes;
- **iris colour** is a gradient across the eye through the hues from the cone hue width one side of
  its cone hue to as far the other, so a picky eye is nearly one colour and an indiscriminate one a
  rainbow;
- **where it looks**: the iris sits 60% of the way towards the front of the eyeball, and the pupil
  60% of the way towards the front of the iris;
- **how much it sees** sets saturation and contrast: seeing nothing, it's nearer a mid grey, with
  the white darker (#aaa), the pupil paler (#555) and the iris duller but still clearly its hue;
  fully stimulated, pure white and black and a fully saturated iris.

Each sits on the skin in the direction its field of view points.

Asleep, its eyes are closed: plain circles in the colour of its skin, with a black line across the face.

**Showing the brain.** A small circle in the
front of the body, clear of the belly, has a point on its rim for each neuron, evenly spaced: inputs
at the front, with each eye's on the side it looks, effectors at the back, neurons between. Each
connection whose current weight is at
least 0.1 from zero is a line between its points, kept modest so anything shows at all: positive
from #aaa up to white at 1, negative from #555 down to black at -1. Only the 12 furthest from zero
are drawn, to keep it readable in bigger brains.

While it's asleep, and so not thinking, there's a fluffy white cloud there instead.

## What existing costs

Existing costs energy by exertion. Only being alive costs almost nothing: a full sabpole that did
nothing would last over an hour. The rest is for:

- **swimming**, by the square of effort (`EffortCostExponent`) and of how strong its muscles are (`SizeCostExponent`). So the smallest fins cost next to nothing, and swimming gently costs little;
- **holding still**, by how hard its fins and tail push, in the same way: from the fins, what the same push costs in swimming, and from
  the tail, half that. Trying to always costs at least a tenth of doing it that hard, so it's some effort even in calm water;
- **turning**, by how hard it pushes and how long its tail is, in the same way;
- **being willing to mate**, which adds up to a tenth to all of those, at full willingness for both roles. So one that isn't doing any of them pays nothing for it.

**Brains** cost just to have, by how many neurons and connections there are, not counting any that can't do anything. How much it thinks, learns or feels makes no difference.

**More of anything costs more for each bit of it.** Each thing goes by its own amount alone, so a lot of one doesn't make another dearer. The curve is exponential, but
nearly straight to begin with. There's a setting for about where each gets steep: 20 neurons (`SteepNeurons`), 100 connections, muscles of 2, a tail of 2 and eating efficiency of 20. That many cost 1.7 times
what they would if each cost the same, twice as many 3.2 times, and three times as many 6.4 times. For muscles and tails it's using them that gets dearer, and for a tail having it too. That's on top of going by the square of their size.

**Eyes** cost just to have as well, with a curve of their own: little for one, but each twice what the one before it does. One adds a tenth to what only
being alive costs, two 30%, four 150%, and so on. They add to how long a child is carried and to giving birth to it in the same way
(`EyeUpkeep` and `EyeCostGrowth`).

Everything but its brain is per unit of body area. That costs a full-grown sabpole the same whatever its size, and one that's
still growing less, in proportion to how much of its full-grown area it has. So it takes the same share of what it can hold, and wears it out as fast, all
its life, but more for a kind with small adults than for one with big ones. Trying to mate, growing and
giving birth cost what they do on top.

**Holding more energy** is a gene, `energyStorage`: how many times as much as usual it can hold for its size, from half to 4, with founders at 1. It costs nothing to have, but makes it heavier: half as heavy again
for twice the storage (`StorageMass`). That makes it slower to get moving, stop and turn, and harder to push around. And its mother has more to fill when it's born.

**A stomach** costs to have by how big it is, how fast it digests, and how good it is at eating meat, which costs as much as being good at eating plants does. Each goes up faster than evenly by itself.

**Claws** cost much more than eyes, by how strong they are and how far they reach, each going up faster than evenly by itself. A claw that's half extended, as they are by default, costs a bit over half what it does fully extended, and a quarter of that when it's withdrawn (`ClawUpkeep` and
`WithdrawnClawUpkeep`). Half extended, a new one costs a typical herbivore about a fifteenth of everything it spends. Extending or withdrawing one costs as well, by how strong it is and the square of how fast it moves (`ClawSpeedCostPerArea`), so a quick lunge costs much more than the same done slowly. So does doing any harm, by how much health it takes and how big whoever it takes it from is (`ClawHarmCostPerArea`): killing another its own size costs about a fortieth of what a stomachful of meat gives.

**Each sense of smell** adds a twentieth to what only being alive costs (`ScentUpkeep`), and nothing to pregnancy or giving birth.

**`EnergyMultiplier`** is one setting for how plentiful energy is: eating plants gives that many times as much, and meat fills a stomach that many times as much. What comes of what's already in a stomach doesn't change. It makes no difference to what anything costs, to how much a sabpole can hold,
or to what a mother gives her newborn. `BalancingStrength` can have plants give more or less for a while: see "Balancing the population".

## Balancing the population

An experiment, on in `lively` at a `BalancingStrength` of 0.2, which is only a light touch, and off at 0. It's for watching what a stable population turns into without having found settings that are stable by
themselves. It has plants give less energy when the population is heading for too many sabpoles, and more when it's heading for too few, by
multiplying `EnergyMultiplier` for plants alone. What meat gives and what anything costs stay the same. Those that live on meat are held back by there being fewer others to die, since they can't live on each other.

**It goes by where the population is heading**, since hunger takes a while to do anything: how many there would be in ten minutes, if births and deaths
went on as they have over the last two or so. As long as that's from 300 to 600, it doesn't push any harder. So 600 and steady is fine, 500 and climbing fast isn't, and
1,300 is left alone if it's already falling fast enough. Outside that, what eating gives is straight away divided by how many times too many it's heading for, or multiplied by how many times too few, to the
power of the strength, and never by more than 50 either way (`BalancingLimit`). So heading for 1,200, it's halved at a strength of 1 and quartered at 2. Founders don't count as growth,
since a new world would seem to be booming.

**It leaves a new world alone until its first boom** (`BalancingAwaitsBoom`): nothing happens until the population is first heading for more than 600, not counting while founders are coming. From then on it works both
ways. What holds a new world back is mostly sabpoles not meeting, which more energy doesn't do much for, except to make it boom faster once they do.

**A slower push builds up** on top of that for as long as the population is heading out of range, and stays as it is while it isn't. Without it, a world that needs a
constant push settles just outside the range, where the quick one is enough. With it, the quick one lets go once the world has settled, and what's left is
how plentiful energy has to be for that world to be stable. It takes `BalancingBuildUpTime`, 25 minutes, to halve what eating gives while it's heading for twice too many.
It doesn't build up while founders are coming, since a world can wait a long time to take off for want of other things than energy, and would boom when it did.

**The two can pull opposite ways**, which most likely means that things have changed, and a boom or a crash has started. So as long as they do, the slower push eases off five times as fast as it
builds up: `BalancingEasingOffTime`, 5 minutes. A world that's sparse for a while builds up extra energy, which it doesn't need once it's booming. And one that's been held down needs all the help it can get once it's falling fast, since
below about 200 sabpoles they hardly ever bump into each other, and so hardly ever mate.

Since neither pushes any harder in range, a world that needs holding down comes to rest at the top of the range rather than in the middle, and slowly.

The dashboard has a graph of how hard it's pushing, and how much of that has built up. All its numbers are settings, both ends of the range included.

## Swimming and eating

The water drags against moving and turning, so speed comes from the thrust output pushing against
it. Thrust only pushes forward, as hard as the fins' strength allows.

When the thrust output is negative, a sabpole holds still instead: its tail and fins slow it over the ground, whether it's the current or
bouncing off another that's moving it, as hard as the output says and never past stopping. The tail does as much as it can first, since
that's cheaper, and the fins only the rest. So a tail is some use for this without fins. Both are much weaker at it than fins are at
swimming: the smallest fins and the shortest tail together push half as hard as the smallest fins swim.

The turn output is how hard a sabpole turns, as the thrust output is how hard it swims: that much of the hardest its tail can. The water's drag settles how fast that turns it, within about a fifth of a second, and stops it as quickly when it isn't trying to.

The tail-length gene mostly scales how hard deliberate turning can push. As a side effect it also
scales the tail's drag turning a sabpole to face the way it is moving, in proportion to its sideways
speed, so after a collision it swings round passively rather than holding its heading. Deliberate
turning works against that. A tail is more body to keep, so its length adds to the cost of staying
alive, and turning costs more the harder it pushes.

**Eating.** Whenever a sabpole lives (see "Living"), it eats if it's touching food and has room. It takes plant area at the rate its
plant-eating-efficiency gene sets times its willingness to eat, so at full speed when it's fully willing and half when it's average,
from the plants it touches in turn, never more than it has room for, shrinking them; a plant eaten
down to almost nothing goes. A dying plant gives energy in proportion to how fresh it still is.

**Eating meat takes a stomach**, which has to evolve. It has genes for its size, how fast it eats corpses, and how fast it digests.

- **Meat goes into the stomach**, by the area eaten times how filling meat is (`MeatFilling`) and how plentiful energy is, until that's full. Any meat's as filling as any other. A full stomach of size 1 has `StomachEnergy` in it for each unit of body area if its richness is 1, which is a setting apart from how filling meat is.
- **How rich a meal is decides how long it lasts.** A stomach keeps track of how rich what's in it is on average, with each bite mixed in, and has that many times as much energy in it. So a stomach full of a healthy herbivore lasts about three times as long as one full of a starved one, and one full of another carnivore hardly lasts at all. It gives energy just as fast either way, but the less rich it is the faster it empties.
- **It's digested over time**, as long as there's room for the energy, a little slower than sabpoles usually spend it (`DigestedEnergyPerArea`). So even one with plenty in its stomach slowly runs down, until it falls asleep: see "Sleeping". Being bad at digesting only makes the stomach empty sooner.
- **Being good at eating plants makes digestion less efficient:** every `DigestionHalvingPlantEating` of plant-eating efficiency halves what it gives.
- **The bigger a stomach is, the better it digests**, sharply better around `HalfDigestingStomach`, 0.5, where it gets half of what it could (`StomachDigestionExponent`). One of 0.4 gets only 7%, and one of 0.6 nearly all.
- **A stomach that works rules out eating plants**, however small it is. That's because every `PlantEatingHalvingStomach`, which is far smaller than any can be, makes it so much worse at it. With that set higher, smaller stomachs would leave it some (`StomachPlantEatingExponent`).
- **A stomach smaller than 0.5 is dormant**, as if it weren't there, its receptor and whatever that's connected to included. So its sabpole lives on plants. One of 0.5 digests half of what's in it, so there's nothing in between that's no good for either. Its size goes on drifting, but never to less than 0.4, so a few of its descendants have one that works again, and it can be lost altogether like any other. New ones start at `NewStomachSize`, 0.6.
- **What's in a stomach is on top of the energy a sabpole can hold**, which is as much as without one.
- **It's heavy when it's full**, by `FullStomachMass` for one of size 1.
- **There's only one mouth**, and one willingness to eat. It eats any meat it can first, and plants with whatever time that leaves.
- **Some of the nourishment in what's eaten**, `EatenMeatNourishment`, goes into the ground under the eater.

What a sabpole senses of touching food, and what feels good about getting to some, goes by how much of each kind it's touching. Whichever it's worse at eating counts for less, in proportion, and meat for nothing without a stomach.

Being able to eat costs a little too, all the time, whether or not there's anything to eat (`EatingUpkeep`). It goes by plant-eating efficiency, and by willingness to eat, though not being
willing at all still costs a quarter as much.

**Claws.** Each has genes for where it is on the skin, how far it reaches, as a multiple of its sabpole's radius, and how strong it is. An effector says how far it's extended, and it's half extended when nothing's telling it otherwise. It hurts any other sabpole, relatives and mates included, that's inside a
circle that big round where it is on the skin:

- **by how much of them is inside**, compared with how big they are, so it takes more to kill bigger ones;
- **by how strong it is**, and how healthy its owner is;
- **by the square of how far it's extended** (`ClawExtensionExponent`), as well as that making the circle bigger. So weak ones only scratch by default, and held out all the way they do much more than twice as much as half way. A new one held out all the way kills in a second or less of touching, and half way takes about a quarter of a minute;
- **more while it's being extended, and less while it's being withdrawn.** Extending one all the way is worth `ClawLungeTime`, a second, of holding it there.

For its first second (`ClawlessTime`), nothing's claws hurt a newborn, nor do its own hurt anybody, since it's born touching its mother. There's nothing to stop claws hurting mates: keeping them in is up to evolution.

**Sleeping.** A sabpole with anything in its stomach falls asleep when it's less than `SleepingEnergy` full of energy, a fifth, and wakes when it's `WakingEnergy` full, 95%, or when its stomach's empty. Those without a stomach never do. Nor does one in the middle of eating meat, until its stomach's nearly full or there's no more in reach.

- **Everything that costs energy shuts down.** It doesn't sense, think or learn, swim, turn, eat, mate or grow, and nor does any child it's carrying. Having its body, brain and all, costs `SleepingUpkeep` of what it usually does. The water still carries it about.
- **It digests `SleepingDigestion` times as fast**, so that carnivores are awake for more than half of their lives, even though what they digest then doesn't keep up with what they spend.
- **Its claws are drawn in and hurt nobody.** That's apart from how far they're extended, so falling asleep and waking up don't count as moving them.
- **It heals, and faster than when it's awake**, since it's spending next to nothing else, however little energy it has. That never takes more than `SleepingHealingShare` of what it's getting from its stomach, so it always gains energy, only slower.
- **Running out of energy all at once doesn't kill it either**, as giving birth could, as long as there's something in its stomach. Just enough to live on comes straight out of that.

**Seeing.** Each eye has its own genes: direction, field of view, range, rods, cones, cone hue
and cone hue width, each with a dimorphism gene. How strongly it sees something goes by the angle that takes up, as its radius over how far away it is,
up to 1, and how near the middle of its view it is. Range is only how far away it can see anything at all. Rods are colour-blind: they respond to how much of
anything is in view. Cones respond to what's near their own hue, falling off as a Gaussian as wide
as the cone hue width, and only as much as its colour is saturated, so a starving sabpole or a
dying plant fades from them as its colour drains.

Each cone also has a gene for how far its hue is relative to the sabpole's own, which only matters to
how it's inherited: a child's cone hue shifts by that much of the way its own hue has from its parent's. At
1, a cone tuned to its own kind stays tuned to its own kind.

**Which way what it sees is** goes to the brain as well: the average way to everything in view, by how strongly the eye's rods and cones respond to each thing between them. It's by the way the sabpole is facing, not the way the eye is: 0 straight ahead, up to
1 clockwise and down to -1 anticlockwise for right behind. It's 0 when there's nothing to see.

Range is capped at 150, and a new eye's is 80, since everything in range has to be looked at. How far an eye sees makes no difference to what it costs.

**Smelling.** There are four senses of smell, each an organ that has to evolve. Each has a receptor for how strong the smell is, from 0 to 1, and one for which way it's coming from, in the same way as for eyes:

- **nourishment:** how fertile the ground is where it is, and which way it gets more nourished fastest;
- **meat:** how much meat there is in the corpses around it. Twice `HalfScentMeat` smells three quarters as strong as anything can, and that fades evenly with distance, up to `MeatScentReach`;
- **fathers and mothers:** how willing other sabpoles are to father, or to mother.

**What sabpoles smell of** is how willing they are, times how likely the two would be to be fertile together, so a better genetic match smells stronger. One that isn't willing at all still smells `LeastPheromone` as strongly as one that couldn't be more so. What's smelt is that
less how far away it is as a fraction of `PheromoneReach`. So it fades evenly with distance, and how far away it can be smelt from is in proportion to how strong it is. Smells from several add up, though never to more than 1, and seem to come from the average of where they are,
by how strongly each is smelt.

**Smells feel good**, for how strong they are and for getting stronger, but getting weaker doesn't feel bad beyond what it takes away. That's only as far as what they're of is any use: fathers as far as it's ready to mother itself, mothers as far as it's ready to father, and meat if it has a stomach that works.
