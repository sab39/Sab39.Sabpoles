# How Sabpoles works

What's built now. What's planned is in `WIP/`, starting from `WIP/sabpoles.md`, with everything still to do listed in
`WIP/to-do.md`.

An evolution sim in the vein of Bibites, built on Sabric with physics of its own. Repo layout
follows SabbyBird's: `Sab39.Sabpoles.Engine`, `.UI.BlazorSVG`, and the `.UI.BlazorSVG.Web` /
`.Web.Client` host pair, with no `.Core` or plain `.UI`.

What runs so far: sabpoles bounce off each other, graze on growing plants, grow, age, mate, give
birth and starve. Each has a brain fed by its eyes, energy and food, with a few hidden neurons and
satisfaction-driven learning of its weights, though what satisfies them is the same for all of them for now. Mutations add and drop connections, and rarely form a
neuron, split a neuron, an eye or a cone, or gain or lose an eye, rods or a cone. Each eye has genes of its own. Scalar traits and eye genes are
inherited through evolvable dimorphism genes; the brain's weights are a plain midpoint blend plus
mutation. A world's tunable
numbers are in `WorldRules`; gene candidates are in `FixedForNow`.

## Repeatable runs and the probe

Every run comes from a seed, and two runs with the same seed come out exactly the same. All
randomness goes through its world's `Randomness`, which the session seeds; the UI starts with a choice of
a new world from a seed, with a random one filled in, and a genesis (see World), or loading a saved
one. Either way its settings come next (see Settings), and nothing is simulated until it's started from there. Starting a new
world puts what it started from in the page address, as `?seed=`, `genesis=` and any settings changed from the genesis's, and
an address with a seed goes straight into that run. Loading takes them out, since a loaded world can't be repeated from an address. The top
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
population, and a pair of JSON files for each sabpole, one for its genome and one for its state, so that sabpoles are easy to
transplant. Load, on the start screen, opens a saved one, which carries on exactly as the
original would have, random numbers included: `SeededRandom` is .NET's own seeded algorithm with its
state exposed. What's in the files is in `WIP/save-format.md`. A saved world can be loaded with another
seed in place of its own, for a different run from the same start. Exit goes back to the start screen
without saving.

## Settings

**Each world has its own rules and random numbers**, in a `World` that everything in it shares. So any number of runs can go at once
in the same process, on one thread or several, each with different settings and each repeatable.

The rules are settable properties of `WorldRules` and `FixedForNow`; a rule defined from another follows it rather than being
settable. `RuleDescriptor` lists them all. Each has a `[Rule]` attribute with its group and its limits, and what it does is
read from the comments on it, so adding a property with both is all it takes to add a setting.

**The settings screen** comes between choosing a world, new or saved, and it running, with a button to start it. The same settings open over the left of a
running world with the Settings button, and close with it or with the × in their corner. A change takes effect straight away, running or not, except that the size
of the grid's squares can't be changed once there's a world. Any that differ from what the genesis or saved world had are marked,
with a button to put them back.

**Saving and loading only the settings**, from either place: every rule, and what a founder is. Saving them makes a saved world
with nothing in it yet and no seed, so the file does as a genesis too. They can be loaded from any saved world, leaving everything else in it
behind. That replaces every setting, with the default for any the file doesn't mention, except that a world that's already laid out keeps its grid.
Loading them into a running world only changes the founders still to come. A new world whose founders aren't
the genesis's can't be repeated from an address, so it isn't put in one.

What a founder is can only be changed by loading it.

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
born, * how many founders were spawned and - how many died. Neurons are only hidden ones, and eyes are counted only among those with any.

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

- **over time and now, like generations:** ages, energy, body, fin and tail sizes, hidden neurons, connections, eyes, how long pregnancies take, and how
  much of each sabpole's drift is learning;
- **what happens:** births, deaths and founders, life expectancy, causes of death, tries at mating and what came of them, and how many children each has in its
  life. Each point covers the last minute, or longer once there's a lot of history;
- **what energy is spent on**, as shares;
- **the world:** plants, their area, and nourishment in the ground;
- **learning against random drift:** how far each connection's weight has been moved since birth by learning, and how far at random, on average;
- **genetics:** how different any two sabpoles are on average, and how many separate groups they're in, which might show species emerging. Comparing
  genomes is slow, so `GeneticSurvey` compares 30 sabpoles, a few pairs a second, and starts again when it's done.

Every death is from running out of energy, so its cause is the first of these that fits: giving birth, being within a second of being born,
old age, which is being worn out enough that even a well-fed sabpole starts to die of it, and otherwise hunger.

What they show is `PopulationHistory`, which takes stock once a simulated second at every speed. It keeps fewer samples the longer it gets, but
peaks and ages count every one. It's saved with the world and carries on from there when it's loaded.

## The probe's options

The probe's `--genesis` picks what the world starts from, or a saved file to carry
on from, `--set Name=Value` changes a rule before the run, `--list-rules` lists
them, and `--result FILE` appends what came of the run as a line of JSON: outcome, when the
population was established and when founding first started again, how many founders there have been, and every `--snapshot` seconds
the living population by generation, mean energy, how many are ready to mate, how far each is from
its nearest neighbour, and collisions by outcome and deaths since the snapshot before. In `gentle`, where founding fades rather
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

- **The population** gets into 200 to 400 and stays there, as an average over a minute. It's allowed one peak above and one dip below on the
  way, but once it's been in range for an hour it can't leave again. Falling below 100, where founding starts, ends it at any time.
- **The median generation** has risen in a straight line ever since the world first got past 100 sabpoles, by how well a line fits it. That
  only has to be so from two hours in range, since before that a slow start is too much of the line.
- **Fins, tails and eyes** are each on over 75% of them, and **brains** have at least as many neurons and connections as when it
  settled, give or take 5%. That only has to be so by eight hours. Until then it only counts towards which settings look promising.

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
fixed, and goes on a list of things that might become genes later: `FixedForNow`, a class whose
only job is to hold those values.

Currently on the list:

- How far between birth weights and learned weights an offspring's seed falls.
- How often the brain steps.
- How plastic a founder's or newly formed connection is, and how steeply drift past that is damped.
- How long the cooldowns after fathering, after giving birth and after deciding whether to mate last, and how long
  how mating went is felt for.
- How near adult size counts as full grown.
- How much a mutation changes each brain weight and each connection's plasticity.
- How big the random nudges that learning tries out are, how long they last, how much of each stays regardless, and how strongly
  sabpoles learn.
- How long the running average of satisfaction remembers, and the one that neurons going by change compare with.
- How long bumping, others' failed tries at mating, getting to where it could eat and giving birth are noticed for, and how fast counts as fast.
- How often a neuron that forms is each kind.
- How much energy it takes to age: to make everything dearer and weaker by a factor of e.
- How much it ages in an hour whatever it spends.
- How often a child gets each kind of change to its brain's structure.
- How often a child gains or loses its muscles, its tail, an eye, or an eye's rods or cones.
- What a newly evolved eye, rods or cone is like.
- How much rarer another eye is the more there are already.
- How much more complex than its more complex parent a child tends to be.
- How much something only one of two sabpoles has counts towards genetic distance.

## World

The arena is a pacman-unbounded topological donut: the edges wrap around, and everything - vision,
eating, bumping, plant room and crowding, nourishment - measures the short way round.

The standard setup for this kind of sim:

- Plants spawn randomly across the map.
- Creatures have genes controlling their behaviour, eat food, and die when they run out of energy.
- Creatures reproduce with slight mutations.

The world is 900 by 600, much bigger than a screen, and is a **grid of 10-unit squares**. Each
square holds the plants growing in it, the sabpoles whose centres are in it (refiled every tick, as
they move), and how nourished its ground is. Anything that needs finding by where it is goes
through the grid, and lookups take a distance rather than assuming everything is within a square's
neighbours, so bigger sabpoles or longer sight just look at more squares. Sabpoles are game objects;
plants are only data in their squares.

**Physics is our own.** There's no physics library: the little this needs is easier to write than
to make a library wrap. Sabpoles swim against the water's drag (applied as Box2D applies damping) and bounce
off each other as circles, perfectly elastically and without friction, their mass being their area.
Two that start touching get their chance to mate.

**Let there be light.** The world starts empty. Every so often a drop of nourishment lands
somewhere at random, most in the middle and falling off as a bell curve. Plants sprout and grow
where it's fertile, and whenever there's a thicket - enough fresh plant area round one spot, with no
sabpole within a set distance - a batch of founders is spawned into it as babies, at
least some seconds apart. Once the population has reached the starting number, drops and founding
stop and the world is left to itself. If it falls well short again, drops start again, and if it
falls further, founding does too, each until it's back to the starting number. That's `classic`: in `gentle` and `lively`, drops and
founders fade out as the population grows instead, and back in as it shrinks. In `gentle`, founders come at their full rate up to 20
sabpoles, slowing evenly to none at 80, and drops at theirs up to 30, slowing to none at 120. What that does to worlds is in
`WIP/ecosystem-stability.md`.

How long until the next drop, how much it leaves and how far it reaches are each picked from a range.

**Currents.** The water can move: a steady flow, plus a pattern of eddies that changes over time and
wraps with the world. It isn't only swirls, so there are places where the water comes together and
what drifts in it gathers. It carries nourishment from square to square, and sabpoles along with it: at
the water's own speed up to a set mass, and in inverse proportion to mass past that. Plants stay put.
Plants block it: the water loses as much of its speed as the fraction of the ground they cover there, square by square, times
`PlantBlocking`. So sabpoles aren't swept off food as easily, and nourishment lingers there too.
The tail turns a sabpole to face the way it's moving through the water, not over the ground. The
pattern, apart from the plants, comes from the seed and the time alone. `classic` has no currents.

**A genesis** is what a new world starts from: its rules, and what a founder is. It's only a saved
world with nothing in it yet, so any saved file with no sabpoles does as one too. The built-in ones are
JSON files in `Sab39.Sabpoles.Engine/Genesis`:

- `classic`: every drop is the same, 12 seconds apart, and founders come five at a time, 15 seconds
  apart, into the best thicket well away from any other sabpole. The probe uses this one unless told
  otherwise.
- `lively`, the default: `gentle` with settings Stuart arrived at by playing with it. The water is slower but changes more often, and carries big sabpoles along less, mating pushes less, sabpoles
  hold 1.8 times as much energy, everything costs a third less (`EnergyMultiplier`), growing, swimming and brains are much cheaper and resting much dearer, drops come a little more often but stop at
  a smaller population, founders come up to every second and don't stop until there are 175 sabpoles, they age faster, some of it by time, and plants sprout and grow a fifth faster and block the current half
  as much again. It holds the population in range (see "Balancing the population"). Its founders are `gentle`'s.
- `gentle`: drops are much more frequent, and vary in size, intensity and how far apart they
  are. Founders come one at a time, every second or two, into any smaller thicket picked at random,
  neither towards other sabpoles nor away from them, so they spread through the world on the currents. The founders are minimal: tiny, quick to mature, being born at anything from 0.7 to 0.95 of adult size, with no eyes,
  muscles or tail. Willingness to father and to eat are at maximum by a connection from `fix`, and willingness to mother
  goes by being on a plant: about a third off one, 70% when it's a quarter covered and over 90% when it's half covered,
  so that they're likelier to conceive where there's food to eat for two. If satisfaction isn't hardcoded, theirs comes from how being on
  a plant is changing, through `pltsat1D`: up to 0.5 for getting onto one, fading to nothing within a few seconds. Coming off one or
  eating it away doesn't feel bad, since `pltsat1Dsat1H` takes the higher of that and `off`. Mating feels good when it works and bad when it doesn't, up to about 0.75 either way, through
  `mat`. So just floating
  about teaches them nothing. They're wired to swim when they're not on a plant and hold
  still when they're more than half on one, and, through `nostrn1X`, to turn towards nourishment when they're less
  than half full and away from it when they're more, harder the further from half. All of it is half-hearted, at most about 30% as hard as they
  can for swimming and holding still and 23% for turning. None of that
  does anything until they evolve muscles and a tail, but then it puts them to some use straight away, while being weak enough for learning and evolution to strengthen
  or replace. Currents carry them about, which is how they meet, and with nothing to exert
  they live long unless they mate a lot. The numbers are guesses.

**What a founder is** is an ordinary genome file, except that any number in it can be a range to pick
from for each founder. A sabpole's genome from a saved world works as one.

Seedlings **sprout from fertile ground**, wherever it is and whether or not any plant is near: tries
at a rate proportional to how much fertile ground there is, each somewhere picked in proportion to
how fertile it is. One takes root as often as the ground there isn't crowded - the square of how
many plants are very near, so a few right on top of the spot stop it - and only if no plant is
already there and the square can spare a seedling's nourishment with a reserve over for it to grow
on. Sprouting also slows by the square of how close the world is to a cap on the number of plants,
and stops at it.

**Fertility comes from nourishment.** Each square's nourishment gets a quarter of a unit for every unit of plant
area eaten there, a trickle from every sabpole just for being there, a lot from every one that dies
there, and some back from plants dying there; seedlings and growth use it up. Ten times a second
every square loses a fraction of it and blends towards its neighbours, so what's left in one place
smooths out into a wide hill, and it's read blended between square centres so there are no edges.
Fertility rises with nourishment and levels off towards full. The view shows fertile ground as a
faint warm tint behind the plants: a soft spot on each fertile square, fading out over its
neighbours so they blend.

**Plants** are discs holding energy in proportion to their area. Each grows at a constant increase
in area per second (so radius grows as a square root), paying the square under it nourishment for
every bit of area it gains - more the bigger it already is, so how nourished the ground is sets how
big plants get. It stops growing for good when it touches another plant, is being eaten faster than
it grows, or its square can't pay. Then it starts dying: over half a minute it fades from green to
brown on screen, and to grey as far as eyes are concerned, giving its nourishment back to its
square as it goes, and then it's gone. A dying plant is still edible but worth less in proportion
to how fresh it still is, and counts for that much less towards a thicket too. Plants grow and die
ten times a second rather than every tick.

Calibrated against the fixed-size plants that came before: a radius-1 fresh plant holds the old 10
energy, and an adult founder swimming across one at the starting speed eats on average about 94% of
it.

## Representation

A sabpole is three things with different lifetimes:

- **Genome**: inherited, and fixed for life. Scalar genes, plus the brain's blueprint (topology,
  birth weights, and each eye's genes).
- **Body**: derived from the genome and current state, such as mass and energy capacity. Computed,
  not stored.
- **State**: everything that changes during life: energy, age, size, pregnancy, current (learned)
  weights, what learning is trying out on top of them, the running satisfaction average, and what each neuron last output.

The genome and brain are plain C#, with no dependency on Sabric. Only the `Sabpole` game object and
the space know about both.

**Scalar genes** are an array of floats, each described by a descriptor: name, valid range,
mutation size, and whether it is linear or circular. Typed accessors (`Hue`, ...) sit on top.
Blending, mutation and genetic distance are generic over the descriptors; distance for fertility
compares each gene scaled by its range. Circular genes such as hue blend the short way round. A
`GeneSet` is a list of traits with a dimorphism gene each: the genome's own genes are one, and every
eye carries values for another (`EyeGenes`), since the number of eyes varies. An eye's genes live
on the brain blueprint with the inputs it feeds, so they split, line up and cross with it. Each of
its cones carries values for a third (`ConeGenes`).

Nothing groups genes together. In particular there are no hardcoded dimorphism groups (see
Reproduction).

## Brains

Each creature has a simple neural network controlling its behaviour.

**Neuron names.** Every neuron's name is built from how it came to exist, in postfix notation, so it's
unique within a brain, repeatable, and describes its provenance. That's what lets two parents' brains
be matched up.

- **Built-in inputs and outputs** are three lowercase letters. Uppercase letters are for structure.
  - Inputs: `fix` (always 1), `off` (always 0), `nrg` (energy), `plt` (plants being touched: -1 for none, up to 1 for as much as its own area), `nos` (which way the ground
    gets more nourished fastest: 0 for straight ahead, up to 1 clockwise and -1 anticlockwise for right
    behind), `mat` (how its last try at mating went: 1 the moment it works and -1 the moment it fails, fading to 0
    within a few seconds), `prg` (how far along a pregnancy is, from 0 to 1), `spd` (how fast it's moving over the ground, from 0 towards 1), `spn` (how fast
    it's turning, 1 for as fast as it can ask to clockwise), `bmp` (1 the moment it touches another sabpole, fading like `mat`), `ate` (how fast it's eating, from 0
    to 1), `adv` (1 the moment another sabpole tries to mate with it and nothing comes of it, fading too). No founder has connections from the last six, so
    those have to evolve.
  - Outputs: `mov` (move), `trn` (turn), `mom` (mother), `dad` (father), `eat`, `sat` (satisfaction).
- **Formed on a connection** is a number and `N`, after the two neurons it formed between: `fixmov1N`
  is the first neuron formed on `fix-mov`. The number is the lowest, from 1, for which no neuron in the
  brain has that name anywhere in its own: if `fixmov1NA` or `fixmov1Ntrn1N` exists, the next is
  `fixmov2N`. Another letter in place of the `N` is another kind of neuron (see Evaluation), numbered separately.
- **Split** is `A` or `B` on the end: `fixmov1N` becomes `fixmov1NA` and `fixmov1NB`. Two neurons are
  related by splitting only if their names differ just by `A`s and `B`s on the end; one name merely
  starting with the other isn't enough.
- **Eyes** are a number and `E`, with `R` after it for the eye's rods and a number and `C` for each of
  its cones: `1ER`, `1E1C`. The rods and each cone are separate inputs. Splitting the eye gives `1EAR`
  and `1EA1C`, `1EBR` and `1EB1C`, and splitting the cone gives `1E1CA` and `1E1CB`. A new eye, or a new
  cone in an eye, takes the next free number, as new neurons do.

**Connections exist or they don't.** One that exists can have any weight, including zero, and one that
doesn't isn't the same as one at zero. They come and go only by mutation and inheritance, never during
life. A connection can come from any neuron, outputs included, and go to any but an input, itself
included. There are no biases: a connection from `fix` does the same job, and learns like any other.

**Evaluation.** Each neuron is `tanh` of what its operator makes of its inputs' activations from the
*previous* brain step, times their weights:

- **`N`**, and every output, adds them up.
- **`X`** multiplies what comes from the neuron it formed after by one plus everything else. So with nothing else
  coming in it's just like an `N`, and a weak connection from something else changes it only a little. A
  connection of -1 from `fix` cancels the one, to multiply by only what else comes in.
- **`H`** takes only the highest and **`L`** only the lowest. So with only one thing coming in they're just like an `N`, and a connection
  from `off` as well stops an `H` going below 0 or an `L` above it. What comes from halves of the same thing is added up first, since each only passes
  on half as much.
- **`D`** adds them up and takes away the average of that over the last couple of seconds, so it goes by how
  they're changing, and is 0 while they stay the same.

Recurrence and short-term memory come free, and nothing needs ordering into
layers. The brain steps at a fixed rate, 20 times a second, less often than the 4 ms engine tick.
Each sabpole looks just before its brain steps, and swims by its outputs every tick.

**Lifetime learning.** A creature's network learns over its life. Offspring are seeded with weights
somewhere between what their parents had *at birth* and what they had *learned* by the time of
reproduction.

Learning is driven by **satisfaction**. **For now that's hardcoded**, by `HardcodedSatisfaction`, so that there are fewer things evolving at once. These add up, to no more than 1 either way,
and each has a setting for how strong it is:

| Feels good | | Feels bad | |
|---|---|---|---|
| Mating that works | 1, fading | Starving: nothing at a quarter full, all of it at empty | 0.6 |
| Giving birth | 1, fading | A child that can't grow for want of energy | 0.3 |
| Eating as fast as it can | 0.3 | Mating that fails | 0.1, fading |
| Getting to where it could eat, from where it couldn't, even if it's too full or isn't willing to | 0.2, fading | | |
| A child growing at full speed inside | 0.2 | | |

With it off, satisfaction is a network output, `sat`, so what feels good can evolve. **While it's on, everything in a brain that's only there for satisfaction might as well
not exist**: `sat`, every connection to or from it, and any hidden neuron that only did anything by way of it. New founders don't have any of that, and it can't evolve. In a sabpole that has some
already, it does nothing, costs nothing, doesn't learn or mutate, isn't drawn or counted, and makes no difference to who it can breed with. Only inheritance, and saving, know it's there: children get it
from their parents as they would anything else, so that turning this on for a few generations doesn't wipe out what had evolved. A world that has always had it on would have to
evolve satisfaction from nothing if it were turned off.

The rule is
weight perturbation: every brain step each weight gets a little random nudge to try out, which fades away over about a second. As it
fades, it's kept if things feel good, by however much they do, and if they feel bad the weight goes the other way instead. So what it learns is
whatever it was trying in the second or so before things got better. A tenth of each nudge stays whatever happens, so weights
still drift a little at random.

**How things feel** is somewhere between two measures, and a gene says where, `satisfactionAbsoluteness`:

- **how much better or worse than usual** satisfaction is, usual being its average over the last ten seconds or so. That's all that counts at 0, where
  every founder starts. Nothing that stays the same teaches anything, but a feeling that passes is followed by a weaker one the other way, as
  things go back to usual;
- **satisfaction itself**, with diminishing returns (below). That's all that counts at 1.

The gene changes very little at a time, so that it takes a lot of generations to get far, by which time satisfaction might have evolved into something
worth going by.

**Plasticity.** Each connection has a plasticity: how far its weight can drift from its birth value
before a change that would take it further away is reduced, exponentially in how far away it already
is. There's no fixed bound, only a probabilistic one, except that a connection with no plasticity at
all never changes. A founder's connection, or a newly formed one, has a quarter of its weight's size
plus 0.05, so one that starts near zero is likely to stay near zero while one that starts large has
more room to learn. After that it's inherited: a child's is the midpoint of its parents' plus a
little mutation.

In the end, what a creature finds satisfying must be able to evolve, not be built in: "mating feels good,
getting bitten feels bad, being well fed feels good, starving feels bad" should all be things that
can emerge.

If satisfaction drives learning, and lifetime learning can change what produces satisfaction, then
the cheapest thing for a creature to learn is to make itself satisfied regardless of what's
happening ("wireheading"). To counter that, **satisfaction has diminishing returns.** A satisfaction signal in the same direction as its
recent average is reduced in proportion to that average; a signal in the opposite direction is
unaffected. So a blissed-out creature's positive satisfaction keeps its sign but shrinks to almost
nothing, while negative satisfaction keeps its full effect. Being blissed out takes away the
effect of pleasure without making every change punishing.

That only does anything as far as the gene has learning go by satisfaction itself. Going by what's usual does the same job more
completely, since being blissed out for good is then no better than usual.

**Mutability** is a gene: every chance and size of a mutation is multiplied by the midpoint of the parents'. It goes from 0.1 to 1, where they're what the rules say, and
founders have it at 1. It isn't applied to itself, or a low one could hardly ever go back up.

**Structural mutation.** After a child's genes are crossed and mutated, each of these can happen, by a
chance of its own:

- a hidden neuron splits (rare);
- an eye splits (rarer the more eyes there are), or one of its cones does (rare);
- a hidden neuron is lost (very rare), undoing however it came about: halves of one that split are merged, and
  otherwise the connection it replaced comes back;
- an eye is lost, or an eye's rods or one of its cones (very rare), along with anything connected to it. An
  eye with nothing left goes altogether;
- an eye it already has gains rods or a cone (rare), or it gains a new eye with one or the other (rarer still, the more eyes there are);
- a neuron forms in the middle of a connection, replacing it (rare): `fix-mov` becomes `fix-fixmov1N`,
  with a weight of 1, and `fixmov1N-mov`, with the weight `fix-mov` had. A quarter are `X`, a quarter `D`, a tenth `H`, a tenth `L` and
  the rest `N`, except that `D` doesn't form on a connection from `fix`, and nothing does on one from `off`. A `D` can't pass on what the connection did, so it
  forms beside it instead of replacing it, with a low weight out of it;
- a connection is added, with a low weight, between two neurons that didn't have one (easy). From `off` that's only to an `H` or `L`, since it
  does nothing anywhere else;
- a connection with a weight near zero is dropped (easy).

Gaining something is one chance for the whole child, but losing something is a chance for each thing there is to lose:
each hidden neuron, eye, rods or cone, and connection near zero. So the more complex a child is, the likelier it is
to lose some of that. And each eye it already has makes another half as likely, whether new or by splitting (`EyeRarityExponent`).

Splits are behaviour-preserving. A hidden neuron's halves have everything that went into it, and
each passes on half of every outgoing weight to the same destinations (itself and its other half
included), so the total effect is unchanged. An eye's halves are the same eye with half the rods and
half the cones each, and each keeps the full outgoing weights, so their signals add up to the
original's. A cone splits the same way as an eye. After that, ordinary mutation moves the halves apart.

**New eyes.** A new eye can look any way, but the nearer to straight ahead the likelier: half are within 23 degrees, and
a fifth look more backwards than forwards. It starts with rods a third of the time. Another third,
it's a cone near the plants' green whose hue is nearly absolute, and the last third a cone near the
sabpole's own hue and nearly relative to it (see Seeing). Near is only likelier: any hue and anything from
absolute to relative is possible. What an eye gains later goes the same way, except that rods only go in an
eye without any. New rods and cones are as strong as the classic founders', with one connection, of low
weight, to somewhere at random.

A hidden neuron that can't be reached from any input but `off`, or can't reach any output, is then dropped. That
goes by following connections, since a loop can be cut off from everything and still have some. So losing one neuron can take
others that depended on it as well.

**Combining parents' networks.** Any two parents' brains can be crossed. First each split only one
parent has is kept or not:

- kept, the unsplit parent counts as if it had made the same split;
- dropped, the split parent's halves are merged back into one, the exact inverse of a split: incoming
  weights and eye genes averaged, outgoing weights summed for a hidden neuron, and for an eye its rods
  and cones summed and outgoing weights averaged.

Then whatever both have is blended, and whatever only one has the child gets just as that parent has it
or not at all. A neuron counts as one thing with its connections and the connection it replaced,
which its name tells: the child gets the one or the other, not both or neither. How this works is
provisional (see the open decisions in `WIP/brains.md`).

The chance of keeping each is the same for everything only one parent has, muscles and tail included, and is
whatever makes the child, on average, as complex as the more complex parent. So if only one parent has anything the
other doesn't, the child gets it all, and if each has as much as the other, it gets half. Mutation then adds a
little, so complexity still tends to go up.

Eyes and cones with the same name count as the same one, so ones that evolved separately are blended if
they happen to have the same number. An eye both parents have is never lost in crossing: if the child would
get neither's rods or cones, it gets the eye whole from one of them.

## Body and appearance

Creatures are tadpole-shaped, not purely circular, to fit the name.

They start out as fairly boring blobs with a few eyeballs, and grow personality as their eyeballs
and fins evolve, both being parameterised by their genes. Each has a single colour.

**Growth.** Size changes over a lifetime, along a growth curve controlled by a gene or two. It grows more slowly the
less full of energy it is, so a hungry one waits for food rather than spending the last of its energy on growing. A
newborn's size is a gene of its own, as a fraction of its adult radius. A founder starts at the size its genes would
have it born at.

**Showing state.** Colour saturation is proportional to energy as a fraction of capacity, so a
sabpole fades as it starves and dies when it turns grey. Pregnancy shows as a smaller circle in the
belly. When it could try to mate (full grown, not pregnant, not cooling down), the belly shows a small circle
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

## Aging

Exponentially, everything a creature does becomes more expensive and less effective as it wears out. It wears out by spending energy,
per unit of its body area at the time, and, in worlds that have aging by time, by just being alive (`AgingPerHour`). The two add up. So one that hardly
exerts itself ages more slowly, and without aging by time hardly at all. A factor of e to its wear multiplies every energy cost it pays and divides its swimming, holding still, deliberate turning, eating rate and how much it learns. Since
eating slows too, age stays deadly even in the richest thicket. The
tail's passive turning isn't weakened, since that's the water dragging on the tail rather than
anything the sabpole does. Nor is the energy a mother hands to her newborn, only the cost of birth.

## Reproduction

Creatures start out **cosexual**, able both to father and to mother. A population might evolve
toward being **gonochoric**, with separate sexes, or might not; whether it does is for evolution to
find out.

**Mating.** "Willingness to father" and "willingness to mother" are network outputs, present at all
times. When two creatures collide, each one might try to mate, in either role or both, which costs energy. The
chance for each role is its willingness times how full of energy it is, so a hungry one is less likely to try but still can. It's put off mothering as often as the two
would be infertile (`DistantMotheringReluctance`), so it tries less with those very different from it. If both try, and between them they make a complementary mother-father pair, the
mother becomes pregnant. Nothing mates until it's full grown (within 5% of its adult size), and an
adult bumping into a juvenile doesn't try either. Neither role can be tried while pregnant. After trying to father, a
creature can't father again for 5 s; after giving birth, it can't mate in either role for 15 s;
and otherwise, whether it tried or not, it waits 1 s before deciding again.

Mating costs each of a pair 5% of its capacity when it works, and a try that comes to nothing only 1%. If both
could mother, only one does, chosen at random weighted by how ready each is to. Trying pushes the two
apart, four times as hard if nothing came of it, so that a pair that keeps failing doesn't stay together to keep trying.

**Pregnancy and birth.** How long a pregnancy lasts and what it costs go by the child alone. It lasts in
proportion to the child's area at birth, plus a set time for each part it has: each hidden neuron, eye's rods and
cone, and having muscles and having a tail. What eyes have counts for more the more eyes there are (see "What existing costs"). The two add up without compounding, so a part takes as long in a small child as in a big one. So it's two or three seconds for `gentle` founders and about 30 seconds
for `classic` ones, and gets longer by itself as sabpoles evolve. The child grows steadily from nothing over
that time, as long as its mother has the energy.

**It waits for food.** The child only grows at full speed while its mother has at least a quarter more energy than giving birth to it
at the size it is now would take. With less it grows slower, and with only just enough or less, not at all, so it doesn't outgrow what she can
afford. She can't hold it back for ever: once it's been as long as it should have taken, the slowest it can grow speeds up steadily,
to full speed after a minute, whatever that does to her. She goes on paying to carry it while she waits.

The mother pays for all of that growth, and for carrying it: what being alive would cost
it, brain included, plus a quarter of what it would spend swimming and turning as hard as it can. All of that is a little dearer the more genetically different the child is from her,
by the same average that fertility goes by: usually less than a tenth.

She eats for two: she can hold more energy the bigger the child gets, up to half of what giving birth will cost her on
top of her own capacity by the time it's born, filling it with energy included. How full she is goes by that, so she's
hungrier and paler until she's eaten to match.

Giving birth costs her more on top, in proportion to the child's size, plus a set amount for each part it has in the same
way, which builds up as the child grows. Then she fills the newborn with energy, or gives it all she has left if that isn't enough, which kills her. A child
nearly as big as its mother, as many `gentle` founders' are, takes more than she could hold if she weren't pregnant, so
she only survives it if she eats while she's carrying it, and there's pressure to be born smaller.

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

As built: every scalar trait has its own dimorphism gene, from 0 (blended) to 1 (exactly the picked
parent's value), starting at 0.5 in the founders. For each trait in each child, a parent is picked
at random, and the child gets the parents' blended dimorphism, plus some noise, of the way from
the midpoint to the picked parent's value: so 0.5 averages a 75/25 split, varying trait by trait.
Dimorphism genes themselves blend, and so does the brain.

**Muscles and tails are there or they aren't.** Neither can be smaller than a set size without being
absent altogether, and nor can rods or a cone, so going from none to some is a leap, big enough to matter, and whether it was
worth having shows in whether it spreads. A child without one gains it at its smallest by a small
chance, and one with it loses it by a smaller one. If only one parent has one, the child has it as that parent does or not
at all, rather than half of it. Rods and cones come by the same chance, eyes by a smaller one, and all of them go by the same chance each.

**Fertility.** The more different two parents' genes are, the more likely the pairing is infertile, in proportion, up to certain at the mother's `fertileDistance` gene. The
father's doesn't count. Founders' is 0.77.
They still might try to mate, and still pay for trying, so there's an advantage to being
selective about whom to try with. Distance is the average over every inherited number alike: each scalar gene
and eye gene scaled by its range, and each brain weight (a difference of 2 or more counting as fully
different). Something only one of them has counts as a small fixed amount plus the size of its weight.
Being an average rather than a sum, it counts one difference for less the more complex they are, so that a
population doesn't make itself infertile just by evolving more to differ in.
The brains compared are the ones each would pass on, partway between birth and what it has learned, so
that similar "personalities" are more compatible; plasticity's limits keep learning from swamping the
genetic difference. It's purely probabilistic, with no hard cutoff for differences in structure. A count above each sabpole of how many others it isn't more likely than not to be
fertile with exists but is switched off, being expensive; the probe reports the same for the whole population.

## Starting creature

This is the classic founder, in `Genesis/classic/founder.genome.json`. Sabpoles are drawn relative to its
eyes, fins and tail, whatever a world's own founders are like.

The starting brain swims ahead at a steady speed: `fixmov1N`'s connection from `fix`, through a weight
of 1 to `mov`, holds it against the water's drag, and the forward eye seeing another sabpole
pushes that neuron up a little, so it speeds up towards one. It also steers towards whichever side
eye sees more, through `fixtrn1N` (left eye at -1, right eye at +1, then +1 to `trn`), so
a founder tends to follow food rather than swim straight out of its thicket. The only other
connections are the path from energy to satisfaction (below) and one from `fix` that keeps willingness to eat at maximum,
so willingness to mother and to father sit at an average 0.5. Founders are spawned as babies scattered
round their thicket, facing any way, and newborns face within a quarter turn of the way their
mother does.

Founders have weak muscles (0.3) and long tails (2), and cruise slowly (5 units a second), so that
each tends to stay in one area rather than roam the whole map: populations in different places then
have a chance to drift apart.

**Three eyes and three hidden neurons.** The founders start with some of what evolution would otherwise
have to grow. The inputs are `fix`, energy (-1 empty, 0 half full, 1 full), food (how much plant it
overlaps: -1 none, 0 half its own area, 1 all of it or more), and the eyes. Founders are all violet. Energy is
routed to satisfaction through `nrgsat1N` (energy to it at 1, `fix` to it at 1, it to satisfaction at
0.6), so that even the founders learn something meaningful: getting fuller than usual keeps what they were trying out, and getting
hungrier goes against it. Satisfaction is about 0.52
when full, 0.43 at half and neutral when empty, not negative, since burning extra energy while
starving just to learn that starving is bad would be cruel. Each side eye has a 90° field of view, turned 30° to its own side so the two
overlap by 30° and together see 150°, a range of 40, cones tuned to the plants' green 40° wide and
no rods, and reads the sum over everything in view of proximity times centrality. A third eye,
`3E`, is the same but looking straight ahead with cones tuned to the founders' own violet, so it
sees other sabpoles and not plants. It feeds the thrust hidden node at 0.5, so seeing another
sabpole close and dead ahead takes a founder from 5 to about 6.2 units a second; turning towards
mates is for evolution and learning to find. It's there because founders otherwise can't
see each other, and late generations were seen circling well fed in small patches with no one to
mate with.

**Showing the eyes.** Each eye is drawn from its own genes, relative to the founders':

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

**Showing the brain.** A small circle in the
front of the body, clear of the belly, has a point on its rim for each neuron, evenly spaced: inputs
at the front, with each eye's on the side it looks, outputs at the back, hidden neurons between. Each
connection whose current weight is at
least 0.1 from zero is a line between its points, kept modest so anything shows at all: positive
from #aaa up to white at 1, negative from #555 down to black at -1. Only the 12 furthest from zero
are drawn, to keep it readable in bigger brains.

## What existing costs

Existing costs energy by exertion. Only being alive costs almost nothing: a full sabpole that did
nothing would last over an hour. The rest is for:

- **swimming**, in proportion to effort times muscle strength;
- **holding still**, in proportion to how hard its fins and tail push: from the fins, what the same push costs in swimming, and from
  the tail, half that. Trying to always costs at least a tenth of doing it that hard, so it's some effort even in calm water;
- **turning**, in proportion to how hard it pushes;
- **being willing to mate**, which adds up to a tenth to all of those, at full willingness for both roles. So one that isn't doing any of them pays nothing for it.

**Brains** cost just to have, by how many hidden neurons and connections there are. How much it thinks, learns or feels makes no difference.

**More of anything costs more for each bit of it.** Each thing goes by its own amount alone, so a lot of one doesn't make another dearer. The curve is exponential, but
nearly straight to begin with. There's a setting for about where each gets steep: 20 neurons (`SteepNeurons`), 100 connections, muscles of 2, a tail of 2 and eating efficiency of 20. That many cost 1.7 times
what they would if each cost the same, twice as many 3.2 times, and three times as many 6.4 times. For muscles and tails it's using them that gets dearer, and for a tail having it too.

**Eyes** cost just to have as well, with a curve of their own: little for one, but each twice what the one before it does. One adds a tenth to what only
being alive costs, two 30%, four 150%, and so on. They add to how long a child is carried and to giving birth to it in the same way
(`EyeUpkeep` and `EyeCostGrowth`).

Everything but its brain is per unit of body area. That costs a full-grown sabpole the same whatever its size, and one that's
still growing less, in proportion to how much of its full-grown area it has. So it takes the same share of what it can hold, and wears it out as fast, all
its life, but more for a kind with small adults than for one with big ones. It's tuned so that classic founders pay about a hundredth of their
capacity a second between them. Trying to mate, growing and
giving birth cost what they do on top.

**Holding more energy** is a gene, `energyStorage`: how many times as much as usual it can hold for its size, from half to 4, with founders at 1. It costs nothing to have, but makes it heavier: half as heavy again
for twice the storage (`StorageMass`). That makes it slower to get moving, stop and turn, and harder to push around. And its mother has more to fill when it's born.

**`EnergyMultiplier`** is one setting for how plentiful energy is. Every cost is divided by it, which comes to the same as plants and what a
sabpole can hold both being worth that many times more. What costs more than what stays the same, and so does how fast anything ages, since that
goes by what things cost before dividing. `BalancingStrength` can make it more or less for a while: see
"Balancing the population". Filling a newborn isn't a cost but energy handed over, so it isn't divided. Mating is divided too, so what's said
of it as a share of what a sabpole can hold is at an `EnergyMultiplier` of 1.

## Balancing the population

An experiment, on in `lively` at a `BalancingStrength` of 2 and off elsewhere, where that's 0. It's for watching what a stable population turns into without having found settings that are stable by
themselves. It makes energy scarcer when the population is heading for too many sabpoles, and more plentiful when it's heading for too few, by
multiplying `EnergyMultiplier`, so every sabpole feels it alike.

**It goes by where the population is heading**, since hunger takes a while to do anything: how many there would be in ten minutes, if births and deaths
went on as they have over the last two or so. As long as that's from 250 to 400, it doesn't push any harder. So 400 and steady is fine, 350 and climbing fast isn't, and
900 is left alone if it's already falling fast enough. Outside that, costs are straight away multiplied by how many times too many or too few it's heading for, to the
power of the strength, and never by more than ten either way. So heading for 800, they're doubled at a strength of 1 and quadrupled at 2. Founders don't count as growth,
since a new world would seem to be booming.

**It leaves a new world alone until its first boom** (`BalancingAwaitsBoom`): nothing happens until the population is first heading for more than 400, not counting while founders are coming. From then on it works both
ways. What holds a new world back is mostly sabpoles not meeting, which more energy doesn't do much for, except to make it boom faster once they do.

**A slower push builds up** on top of that for as long as the population is heading out of range, and stays as it is while it isn't. Without it, a world that needs a
constant push settles just outside the range, where the quick one is enough. With it, the quick one lets go once the world has settled, and what's left is
how plentiful energy has to be for that world to be stable. It takes `BalancingBuildUpTime`, 25 minutes, to double costs while it's heading for twice too many.
It doesn't build up while founders are coming, since a world can wait a long time to take off for want of other things than energy, and would boom when it did.

**The two can pull opposite ways**, which most likely means that things have changed, and a boom or a crash has started. So as long as they do, the slower push eases off five times as fast as it
builds up: `BalancingEasingOffTime`, 5 minutes. A world that's sparse for a while builds up extra energy, which it doesn't need once it's booming. And one that's been held down needs all the help it can get once it's falling fast, since
below about 200 sabpoles they hardly ever bump into each other, and so hardly ever mate.

Since neither pushes any harder in range, a world that needs holding down comes to rest at the top of the range rather than in the middle, and slowly.

The dashboard has a graph of how hard it's pushing, and how much of that has built up. All its numbers are settings, both ends of the range included.

## Swimming and eating

The water drags against moving and turning, so speed comes from the thrust output pushing against
it. Thrust only pushes forward, as hard as the muscle-strength gene allows.

When the thrust output is negative, a sabpole holds still instead: its tail and fins slow it over the ground, whether it's the current or
bouncing off another that's moving it, as hard as the output says and never past stopping. The tail does as much as it can first, since
that's cheaper, and the fins only the rest. So a tail is some use for this without fins. Both are much weaker at it than fins are at
swimming: the smallest fins and the shortest tail together push half as hard as the smallest fins swim.

The turn output is the turning speed a sabpole wants, not a force: it pushes its turning towards
that speed, holding it against the drag, as hard as its tail allows. So asking not to turn brings
it to a stop rather than swinging it past, which pushing by force did, overcorrecting into
oscillations.

The tail-length gene mostly scales how hard deliberate turning can push. As a side effect it also
scales the tail's drag turning a sabpole to face the way it is moving, in proportion to its sideways
speed, so after a collision it swings round passively rather than holding its heading. Deliberate
turning works against that. A tail is more body to keep, so its length adds to the cost of staying
alive, and turning costs energy in proportion to how hard it pushes, so turning steadily costs only
what holding the turn takes.

**Eating.** Every tick a sabpole touches plants and isn't full, it eats. Eating takes plant area at the rate its
eating-efficiency gene sets times its willingness to eat, so at full speed when it's fully willing and half when it's average,
from the plants it touches in turn, never more than it has room for, shrinking them; a plant eaten
down to almost nothing goes. A dying plant gives energy in proportion to how fresh it still is.

Being able to eat costs a little too, all the time, whether or not there's anything to eat (`EatingUpkeep`). It goes by eating efficiency, and by willingness to eat, though not being
willing at all still costs a quarter as much.

**Seeing.** Each eye has its own genes: direction, field of view, range, rods, cones, cone hue
and cone hue width, each with a dimorphism gene. Rods are colour-blind: they respond to how much of
anything is in view. Cones respond to what's near their own hue, falling off as a Gaussian as wide
as the cone hue width, and only as much as its colour is saturated, so a starving sabpole or a
dying plant fades from them as its colour drains. Classic founders have no rods; their side eyes' cones are
tuned to the plants' green, so those barely see the violet founders and steer by food, and their
forward eye's to violet, so it sees only other sabpoles.

Each cone also has a gene for how far its hue is relative to the sabpole's own, which only matters to
how it's inherited: a child's cone hue shifts by that much of the way its own hue has from its parent's. At
1, a cone tuned to its own kind stays tuned to its own kind.

Range is capped at 100, since everything in range has to be looked at. How far an eye sees makes no difference to what it costs.
