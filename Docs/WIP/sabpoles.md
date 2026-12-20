# Sabpoles

An evolution sim in the vein of Bibites, built on Sabric with the Aether backend. Repo layout
follows SabbyBird's: `Sab39.Sabpoles.Engine`, `.UI.BlazorSVG`, and the `.UI.BlazorSVG.Web` /
`.Web.Client` host pair, with no `.Core` or plain `.UI`.

What runs so far is the bare minimum to see something: sabpoles in random colours swimming in
straight lines at a fixed speed, colliding with nothing.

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

## World

The arena is a pacman-unbounded topological donut: the edges wrap around.

The standard setup for this kind of sim:

- Plants spawn randomly across the map.
- Creatures have genes controlling their behaviour, eat food, and die when they run out of energy.
- Dead creatures leave carcasses, which meat-eaters can eat.
- Creatures reproduce with slight mutations.

## Brains

Each creature has a simple neural network controlling its behaviour.

**Lifetime learning.** A creature's network learns over its life. Offspring are seeded with weights
somewhere between what their parents had *at birth* and what they had *learned* by the time of
reproduction.

Learning is driven by **satisfaction**, a network output that starts out disconnected. At a neutral
value, learning is just random change. The only sense in which that counts as learning is selection:
a creature that drifts into something better is more likely to survive and breed, which partially
preserves the improvement.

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

**Structural mutation.** Mutations can change:

- physical characteristics;
- network weights;
- topology, by **splitting a node**. A new split is behaviour-preserving: the new node is identical
  to the old, and the two share the original's output weights half each, to the same destinations,
  so the total effect is unchanged.

Every kind of mutation should be reversible, so the inverse operations are wanted too: dropping and
merging nodes and pathways.

**Splitting inputs.** Inputs split the same way nodes do. The first generation has one very basic
eye: a single "I can see something" number, a weighted aggregate of proximity, centrality and size
of everything in the field of view, with no distinctions drawn. Mutations split it into two inputs
that do distinguish, e.g. by:

- angle;
- plant vs creature;
- colour;
- distance;
- two different things in view.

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

They start out as fairly boring blobs with one eyeball, and grow personality by evolving more
complex features, such as eyeballs and fins parameterised by their genes.

They have a colour, and can evolve spots and stripes of other colours. Perceiving spots, stripes
and multiple colours on one creature are themselves input capabilities that can evolve.

## Reproduction

Creatures start out **cosexual**, able both to father and to mother. Reproductive dimorphism could
in principle evolve a population toward being **gonochoric**, with separate sexes.

**Mating.** "Willingness to father" and "willingness to mother" are network outputs, present at all
times. When two creatures collide, each one that is willing and has enough energy tries to mate,
which costs energy. If both try, and between them they make a complementary mother-father pair, the
mother becomes pregnant.

**Pregnancy and birth.** "Willingness to give birth" is another possible output, trading off against
pregnancy duration. The energy cost of pregnancy grows over time, as does the child's size at birth.
The cost of giving birth depends on the child's size and the species' complexity: network node count,
plus extra features such as armour, jaws, energy storage capacity and the ability to eat meat.

**Dimorphism genes.** Three of them: reproductive, physical and behavioural. Each sets how much the
characteristics in its group are inherited from one parent or the other (chosen at random) versus
blended:

- 0%: the child gets the midpoint of the parents' values;
- 100%: the child gets exactly the mother's or the father's value, at random;
- in between: a weighted average.

There may also be genes controlling whether those characteristics tend to stick together (all from
the same parent) or are drawn independently.

**Fertility.** The more different two parents' genes are, the more likely the pairing is infertile.
They still try to mate if willing, and still pay the energy, so there's an advantage to being
selective about whom to try with. Topology differences beyond one split per node or input are
infertile outright.

## Starting creature

A minimal but functional set of behaviours: turn and move toward something visible, eat when
touching food. The willingness and satisfaction outputs have no connections, so they sit at an
"average" or neutral level.

## Open questions

- How satisfaction away from neutral shapes learning.
- How genetic difference between two parents is measured, for fertility.
- What "willing" and "enough energy" mean against continuous outputs.
- How the tadpole shape is represented physically in Aether.
