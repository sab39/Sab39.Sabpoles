# Sabpoles

An evolution sim in the vein of Bibites, built on Sabric with the Aether backend. Repo layout
follows SabbyBird's: `Sab39.Sabpoles.Engine`, `.UI.BlazorSVG`, and the `.UI.BlazorSVG.Web` /
`.Web.Client` host pair, with no `.Core` or plain `.UI`.

What runs so far: sabpoles bounce off each other, graze on growing plants, grow, age, mate, give
birth and starve. Each has a brain fed by two eyes, energy and food, with a few hidden nodes and
satisfaction-driven learning of its weights, but no structural mutation; biases and weights are
inherited and mutated. Scalar traits are inherited through evolvable dimorphism genes; the brain is a plain midpoint blend
plus mutation. The world's tunable
numbers are in `WorldRules`; gene candidates are in `FixedForNow`.

## Repeatable runs and the probe

Every run comes from a seed, and two runs with the same seed come out exactly the same. All
randomness goes through `Randomness`, which the session seeds; the UI takes `?seed=` from the page
address, or picks one and puts it there, and shows the seed and current tick in the top left.

That depends on every tick being worth a fixed 4 ms of simulation, which Sabric's `GameClock`
guarantees: in a lag spike it runs fewer ticks and drops the time it owes, so the simulation falls
behind real time rather than taking a longer step. Other Sabric games drive physics off the frame
timestamp; this one must not, or runs stop being repeatable.

`Sab39.Sabpoles.Probe` runs a seed headlessly, ticked exactly as the clock ticks it, and reports
population, plants, generations, trait spreads, pairwise genetic distance, and what came of every
collision against what the fertility symbol showed. A run in server mode is the same .NET as the
probe; a WebAssembly run in the browser may differ in the last bits of maths functions, which in a
chaotic simulation is enough to diverge eventually.

Long probe runs go in the background, so Stuart can start a run of his own without waiting. They
build and run in Release, which doesn't touch the Debug output his run uses.

## Existing libraries

The fun part of this project is playing with the simulation: tweaking the rules of the world and
seeing what it does. Reinventing wheels isn't a goal here, so existing libraries (for neural
networks or anything else) are welcome wherever they help. Using one is only a problem when it ties
our hands and prevents some behaviour we want.

## Fixed now, maybe a gene later

Many parameters could reasonably be either fixed or genetic. Where that's hard to decide, it's
fixed, and goes on a list of things that might become genes later. The idea is that the list could
be a single class of `const`s whose only job is to hold those values.

Currently on the list:

- How far between birth weights and learned weights an offspring's seed falls.
- How much energy learning costs per unit of satisfaction away from neutral.
- How often the brain steps.
- Where learned-weight drift starts being damped, and how steeply.
- How long the mating cooldown lasts.
- How much a mutation changes each brain bias and weight.
- How much random change learning makes to each weight per step.
- How long the running average of satisfaction remembers.
- How fast aging makes everything dearer and weaker.
- Each eye's field of view and how far it is turned off straight ahead, and how far a sabpole can
  see.

## World

The arena is a pacman-unbounded topological donut: the edges wrap around.

The standard setup for this kind of sim:

- Plants spawn randomly across the map.
- Creatures have genes controlling their behaviour, eat food, and die when they run out of energy.
- Dead creatures leave carcasses, which meat-eaters can eat.
- Creatures reproduce with slight mutations.

**Plants** are always green discs holding energy in proportion to their area. Each grows at a
constant increase in area per second (so radius grows as a square root), stopping for good when it
touches another plant or is being eaten faster than it grows. Plant-spawning attempts never stop: they come at
a fixed rate, each at a random location, and fail if a plant already covers it, so the more of the
map is plant, the fewer succeed. There's no cap on a plant's size. Growth is checked ten times a
second rather than every tick, since finding room compares each growing plant with every other.

Calibrated against the fixed-size plants that came before: a radius-1 plant holds the old 10
energy, an adult founder swimming across one at the starting speed eats on average about 94% of it
(the old plants were eaten whole or not at all). Twice as many starting plants as that calibration
gives (about 250 area in all, against the old 126), and every cost halved from where it was then,
because sabpoles were dying out fast.

## Representation

A sabpole is three things with different lifetimes:

- **Genome**: inherited, and fixed for life. Scalar genes, plus the brain's blueprint (topology and
  birth weights).
- **Body**: derived from the genome and current state, such as mass and energy capacity. Computed,
  not stored.
- **State**: everything that changes during life: energy, age, size, pregnancy, current (learned)
  weights, the running satisfaction average, and each node's last activation.

The genome and brain are plain C#, with no dependency on Sabric. Only the effect that runs brains
and the `Sabpole` game object know about both.

**Scalar genes** are an array of floats, each described by a descriptor: name, valid range,
mutation size, and whether it is linear or circular. Typed accessors (`Hue`, ...) sit on top.
Blending, mutation and genetic distance are generic over the descriptors; distance for fertility
compares each gene scaled by its range. Circular genes such as hue blend the short way round.

Nothing groups genes together. In particular there are no hardcoded dimorphism groups (see
Reproduction).

## Brains

Each creature has a simple neural network controlling its behaviour.

**Node identity by descent.** Every node has an ID recording how it descends: the starting nodes
have fixed IDs, and splitting node `3` gives `3.0` and `3.1`. Nodes in two parents match by prefix,
and "split at most once between them" means their ID depths differ by at most one. Merging is the
inverse of a split. A connection is identified by its endpoint IDs; an absent connection is a weight
of zero, so dropping a pathway is a weight reaching zero and being pruned.

**Evaluation.** Each node is `tanh` of the weighted sum of its inputs' activations from the
*previous* brain step. Recurrence and short-term memory come free, and nothing needs ordering into
layers. The brain steps at a fixed rate, well below the 4ms engine tick. A single effect in the
space reads senses, steps every brain, and applies the outputs as forces.

**Lifetime learning.** A creature's network learns over its life. Offspring are seeded with weights
somewhere between what their parents had *at birth* and what they had *learned* by the time of
reproduction.

Learning is driven by **satisfaction**, a network output that starts out disconnected. The rule is
weight perturbation: every brain step each current weight gets a little noise, and is also nudged
along its previous noise, scaled by satisfaction after diminishing returns. At a neutral value
that is just random change. The only sense in which that counts as learning is selection: a
creature that drifts into something better is more likely to survive and breed, which partially
preserves the improvement.

**Drift damping.** Past a certain distance from a weight's birth value, a perturbation that would
take it further away is reduced, exponentially in how far away it already is. There's no fixed
bound, only a probabilistic one. Where damping starts is relative to the birth value's size (a
quarter of it, plus 0.05), and so is its steepness, so a weight born near zero is likely to stay near
zero while one born large has more room to learn.

What a creature finds satisfying must be able to evolve, not be built in: "mating feels good,
getting bitten feels bad, being well fed feels good, starving feels bad" should all be things that
can emerge.

If satisfaction drives learning, and lifetime learning can change what produces satisfaction, then
the cheapest thing for a creature to learn is to make itself satisfied regardless of what's
happening ("wireheading"). Two measures together counter that:

- **Learning costs energy.** Strongly rewarded or punished learning (satisfaction far from neutral)
  burns energy faster. The cost is charged on raw satisfaction, before diminishing returns, so
  being blissed out has an evolutionary cost.
- **Satisfaction has diminishing returns.** A satisfaction signal in the same direction as its
  recent average is reduced in proportion to that average; a signal in the opposite direction is
  unaffected. So a blissed-out creature's positive satisfaction keeps its sign but shrinks to almost
  nothing, while negative satisfaction keeps its full effect. Being blissed out takes away the
  effect of pleasure without making every change punishing.

As built, only weights learn, not biases. The nudge is satisfaction (after diminishing returns)
times the previous step's noise, and the recent average is an exponential moving average.

**Structural mutation.** Mutations can change:

- physical characteristics;
- network weights;
- topology, by **splitting a node**. A new split is behaviour-preserving: the new node is identical
  to the old, and the two share the original's output weights half each, to the same destinations,
  so the total effect is unchanged.

Every kind of mutation should be reversible, so the inverse operations are wanted too: dropping and
merging nodes and pathways.

**Splitting inputs.** Inputs split too, but unlike a hidden node the two halves are *different*
senses. The first generation has one very basic eye: a single "I can see something" number, a
weighted **sum** over proximity, centrality and size of everything in the field of view, with no
distinctions drawn. Mutations split it into two inputs that do distinguish, e.g. by:

- angle;
- plant vs creature;
- colour;
- distance;
- two different things in view.

A split is behaviour-preserving because the two sub-senses add up to the original and each keeps
the full outgoing weights. What an input split on, and where, is part of the genome.

Some of that might be distilled into an aggregate "how similar does it look to (some combination of
visible characteristics)?" input.

**Combining parents' networks.** Splits (of nodes and of inputs) are rare mutations. Two parents
are fertile only if any given node or input has split at most once between them. That makes their
networks equivalent:

1. The unsplit version of each node is treated as if it were split with equal values, the way a
   split mutation would do it.
2. The child either keeps the split or doesn't.
3. If it doesn't, the parent with the split counts as the average of its two values.

## Body and appearance

Creatures are tadpole-shaped, not purely circular, to fit the name.

They start out as fairly boring blobs with two eyeballs, and grow personality by evolving more
complex features, such as eyeballs and fins parameterised by their genes.

They have a colour, and can evolve spots and stripes of other colours. Perceiving spots, stripes
and multiple colours on one creature are themselves input capabilities that can evolve.

**Growth.** Size changes over a lifetime, along a growth curve controlled by a gene or two. A
newborn's size comes from its growth speed and how long the pregnancy lasted.

**Showing state.** Colour saturation is proportional to energy as a fraction of capacity, so a
sabpole fades as it starves and dies when it turns grey. Pregnancy shows as a smaller circle in the
belly. When it could try to mate (not pregnant, not cooling down), the belly shows a small circle
with a diagonal arrow and a cross pointing towards the tail: the arrow is as long as readiness to
father and the cross as readiness to mother, each being willingness plus energy against the mating
threshold. At full length it would try that role on contact. During the cooldown it doesn't show.

**Showing genes.** Fins on each side grow with muscle strength (by its square root), and the tail's
length is the tail-length gene, both relative to the founders' values. Both go by the gene alone,
so they don't shrink with age. The fins flap while it thrusts, faster and wider the harder, and the
tail swings into the turn while it steers.

**Generation column.** A column to the right of the arena has a marker for every living sabpole, in
its colour, with its generation number in it, rising with age (to the top at 400 s) and shifted
sideways with energy so they don't all pile up.

## Aging

Very slowly but exponentially, everything a creature does becomes more expensive and less
effective: a factor of e to the age over a fixed timescale multiplies every energy cost it pays and
divides its swimming, deliberate turning, eating rate and the satisfaction nudge in learning. The
tail's passive turning isn't weakened, since that's the water dragging on the tail rather than
anything the sabpole does. Nor is the energy a mother hands to her newborn, only the cost of birth.

## Reproduction

Creatures start out **cosexual**, able both to father and to mother. A population might evolve
toward being **gonochoric**, with separate sexes, or might not; whether it does is for evolution to
find out.

**Mating.** "Willingness to father" and "willingness to mother" are network outputs, present at all
times. When two creatures collide, each one that is willing and has enough energy tries to mate,
which costs energy. If both try, and between them they make a complementary mother-father pair, the
mother becomes pregnant. A creature can't try again during a cooldown after trying, nor while
pregnant, whatever its willingness and energy.

For now, a creature tries a role when its willingness for that role plus its energy, each as a
percentage, comes to more than 110, so average willingness means more than 60% energy. If both
could mother, only one does, chosen at random weighted by how far each exceeds 110 for mothering.

**Pregnancy and birth.** "Willingness to give birth" is another possible output, acting as a
threshold on what the pregnancy has cost so far: average willingness means giving birth once the
pregnancy reaches a set cost. The energy cost of pregnancy grows over time, as does the child's size at birth.
The cost of giving birth depends on the child's size and the species' complexity: network node count,
plus extra features such as armour, jaws, energy storage capacity and the ability to eat meat.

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

**Fertility.** The more different two parents' genes are, the more likely the pairing is infertile.
They still try to mate if willing, and still pay the energy, so there's an advantage to being
selective about whom to try with. Distance averages over every inherited number alike: each scalar
gene scaled by its range, and each brain bias and weight (a difference of 2 or more counting as
fully different), so the brain, being most of the numbers, is most of the distance. The brains
compared are the ones each would pass on, partway between birth and what it has learned, so that
similar "personalities" are more compatible; drift damping keeps learning from swamping the genetic
difference. A count above each sabpole of how many others it isn't more likely than not to be
fertile with exists but is switched off, being expensive; the probe reports the same for the whole
population. The population is in the bottom right corner. This is
purely probabilistic, never certain short
of being as far apart as genes can be. The only hard cutoff is structural: topology differences
beyond one split per node or input are infertile outright.

## Starting creature

Just swimming forward turns out to be a viable strategy in this world, so the starting brain does
exactly that, regardless of any input: the second hidden node's bias, through a weight of 1 to
thrust, holds a steady speed against the water's drag. The only other non-zero values are the path
from energy to satisfaction (below), so the willingnesses sit at an "average" level, it doesn't
turn, and the starting brain draws as three lines.

Founders have weak muscles (0.3) and long tails (2), and cruise slowly (5 units a second), so that
each tends to stay in one area rather than roam the whole map: populations in different places then
have a chance to drift apart.

**The starting brain, before splitting.** Until splits exist, the brain stands in for what they
would grow: two eyes instead of one, and four hidden nodes. The inputs are the two eyes, energy
(-1 empty, 0 half full, 1 full), and food (how much plant it overlaps, as a fraction of its own
area, up to 1). Founders are all green, like the plants. Every input connects to every hidden
node, and every hidden node to every hidden node (itself included) and every output. Energy is routed to satisfaction through the
first hidden node (energy to it at 1, its bias 1, it to satisfaction at 0.6), so that even the
founders learn something meaningful: being fed keeps recent changes. Satisfaction is about 0.52
when full, 0.43 at half and neutral when empty, not negative, since burning extra energy while
starving just to learn that starving is bad would be cruel. So two hidden nodes start out different
from the others. Each eye has a 90° field of view, turned 22.5° to its own side so the two overlap
by 45°, and reads the sum over everything in view of proximity times centrality, plants and
sabpoles alike. Zero isn't special yet: every connection exists in every brain, so all brains are
topologically identical and crossing them is a plain blend.

**Showing the brain and eyes.** The two eyes sit centred on the skin, each in the direction its
field of view points, from #aaa seeing nothing to white seeing 1 or more. A small circle in the
front of the body, clear of the belly, has a point on its rim for each node, evenly spaced: inputs
at the front, outputs at the back, hidden nodes between. Each connection whose current weight is at
least 0.1 from zero is a line between its points, kept modest so anything shows at all: positive
from #aaa up to white at 1, negative from #555 down to black at -1. Dots showing each node's live
value might come later.

## Swimming and eating

The water drags against moving and turning, so speed and turning come from thrust and turn outputs
pushing against it. Thrust only pushes forward, as hard as the muscle-strength gene allows.
Swimming costs energy in proportion to thrust times muscle strength, on top of a fixed metabolism.

The tail-length gene mostly scales deliberate turning. As a side effect it also scales the tail's
drag turning a sabpole to face the way it is moving, in proportion to its sideways speed, so after a
collision it swings round passively rather than holding its heading. Deliberate turning works
against that. A tail is more body to keep, so its length adds to the cost of staying alive, and
turning costs energy in proportion to turn times tail length.

**Eating.** Every tick a sabpole touches plants, it decides whether to eat: it does when its energy
is at or below a threshold its willingness sets, 20% at no willingness, 60% at average, and
anything at full willingness. Eating takes plant area at the rate its eating-efficiency gene sets,
from the plants it touches in turn, never more than it has room for, shrinking them; a plant eaten
down to almost nothing goes. Which plants it touches comes straight off its Aether body's contacts.

Eating efficiency has costs too: it adds marginally to the cost of staying alive, and touching no
plant at all costs a tiny amount in proportion to willingness to eat and eating efficiency, so being
ready to eat with nothing to eat is a (small) waste.

## Next: making the brains real

Stuart's plan for the next step, not yet built or worked through in detail beyond the starting brain
above:

- **Inputs:** eyes (built, as two), energy level (built), pregnancy level, movement speed, turn speed, and
  maybe each of those compared to its recent average.
- **Outputs:** thrust, turn, the willingnesses, and satisfaction (all built).
- **Zero weights are absence.** Inputs start with weight 0. A zero weight can't be perturbed to
  nonzero during life, only on reproduction, and becoming nonzero is relatively rare, like a node
  split. On reproduction, zero versus nonzero is treated more like existence versus nonexistence
  than simply averaged, even when behavioural dimorphism is low.
- **Complexity** gets a visual representation and has a cost.

## Ideas not yet built

Stuart's ideas, in no particular order.

- **Neuron and pathway structure in reproduction.** Splitting and combining of neurons, and gain and
  loss of pathways, during reproduction.
- **Evolvable eyes.** Eyes can split during reproduction, and have genes that can evolve: field of
  view, which hue it's most sensitive to, *how* sensitive it is to that hue (how much hue makes a
  difference to whether something is perceived at all), what angle it points in, and its range.
  The eyeball's size, how far it is embedded in the skin, the pupil's size and the colouring vary to
  show those characteristics. The signal depends on how big the thing seen is, as radius over
  distance (its perceived angle), so a creature, being much bigger than a plant, gives a much
  stronger signal.
- **Minimal founders.** Founders start with one very limited eye with no hue sensitivity, and only
  two hidden neurons (today's thrust and satisfaction ones).
- **Structural mutation odds.** It's easy for a mutation to add connections, or remove connections
  with very low weight, but not easy to add one or to split. As well as splitting, a brand new hidden
  neuron can appear, as if "split" from an existing neuron with zero weight to everything; likewise a
  brand new eye with almost no sensitivity to anything.
- **Time and view controls.** Fast-forward, slow motion, zoom, pan and pause.
- **Inspecting a sabpole.** Select one to get a full view of its stats and its neural net.
- **Inherited learnability.** Per-connection "learnability" numbers could be an inherited trait.

## Someday: evolving from plants into creatures

Stuart's idea, recorded for the future and not planned for any time soon: organisms start out
plant-like and evolve into creatures, so that photosynthesis, herbivore and carnivore become a
spectrum rather than separate kinds.

- **Starting state.** A photosynthesis gene generates a small amount of energy from ambient
  sunlight, more efficiently the closer the hue is to green. No movement beyond drifting with
  currents in the water. All three reproductive willingnesses at max.
- **Mating at a distance.** Father-side mating can trigger without any touch once value and energy
  are high enough, releasing gametes that float in the currents. Mother-side mating can trigger by
  being touched by a gamete.
- **Seeds and eggs.** Giving birth becomes possible earlier than the child is viable, so the "child"
  is born as a seed or egg.
- **Movement evolves.** Fins for movement and a tail for turning are possible evolutions rather than
  the starting state.

## Open questions

- How dimorphism is represented and evolves without hardcoded groups of characteristics.
- How willingness, energy and cooldown should really combine into trying to mate, beyond the
  current sum over a threshold.
- How the tadpole shape is represented physically in Aether.
- Whether compatibility should compare the brains parents would pass on, learning included, or
  only what they were born with. For now it's the former, to be revisited.
