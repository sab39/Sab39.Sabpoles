# Brains, eyes and mutation

Read `sabpoles.md` and `Docs/how-it-works.md` first, if you haven't already.

What's planned for brains, eyes and how both mutate. How they work now is in `Docs/how-it-works.md`.

## Inputs and outputs

Still to come:

- **Complexity** gets a visual representation. It already costs something.

The rest is Stuart's ideas, not yet built, in no particular order within each group.

## Inputs and neurons

- **More operator neurons**, besides the ones that multiply, that go by change, and that take the highest or lowest.
- **Plasticity from learning.** A child's plasticity is meant to be partly inherited, and partly based
  on how far apart the birth and learned values are in the parent. So far it's only inherited.

## Neuron names and structural mutation

What's built is in `Docs/how-it-works.md`. The possible mutations to the structure that aren't built:

- change a neuron's operator, which changes the last operator letter in its name, since that one is always
  its own.

## Eyes

- **Direction from eyes.** As well as how much it sees, each eye has an output for roughly which way
  the average centre of everything it's seeing is, between all its rods and cones.
- **Rods see further.** Rods have a longer range than cones for the same cost, which gives them some
  evolutionary value of their own.
- **New eyes as data.** What a newly evolved eye looks like is data-driven, as founders are, rather than
  by the rules in `FixedForNow`. One
  option, maybe the default, starts it with a cone tuned to the sabpole's own hue and another to
  plant green, for a head start on being useful. A new eye should start out weak, but without both
  the eye and its wiring having to evolve before it does anything: an insensitive eye and a
  near-zero weight on its connections come to much the same thing, so only one of them needs to
  start low. How much of a head start it gets is part of the data, down to none at all, to see what
  can evolve from there.
- **Detecting patterns.** Once creatures can have patterns (spots and stripes, in `sabpoles.md`),
  eyes should be able to evolve the ability to detect them, and to perceive several colours on one
  creature.
- **Size in sight.** The signal depends on how big the thing seen is, as radius over distance (its
  perceived angle), so a creature, being much bigger than a plant, gives a much stronger signal.

## Mutation and reproduction

Stuart is thinking of a big refactoring of all this, in `mutations.md`, which would change much of what's here and several of the open decisions below.

- **Principle: gaining is more common than losing.** Any mutation that adds something should be likelier
  than the one that takes it away. A characteristic can always be lost just by those with it dying off;
  it's gaining one that's hard and relies on randomness.
- **Principle: the more there is, the likelier some of it is lost**, so that creatures with bigger brains and more eyes
  are likelier to lose some of them.
- **Principle: complexity stays if it pays off, not for its own sake.** So the rule that makes a child about as complex as its more complex parent is going.
  It was meant to make it less likely for something valuable to be lost, but it was too blunt, and with balancing to keep populations going it isn't
  needed. It's still how it works for now.
- **No limit on losing weak connections.** How many a child loses should be down to chance. For now it's never more than one, however many it has.
- **Structural mutation odds.** It's easy for a mutation to add connections, or remove connections
  with very low weight, but not easy to add a neuron or to split one. Built that way, but the actual
  chances in `FixedForNow` are guesses.

## Learning and inheritance

A bigger question than the rest, for a thread of its own: how learning works, and how that and the structure of brains are inherited.

**What was wrong**, in the world in `ecosystem-stability.md` at 1:40, while satisfaction still evolved:

- **They were blissed out.** 88% had a satisfaction over 0.9, and it was typically only 0.01 to 0.02 from usual, which is all there was to learn from.
  About 16 connections went to `sat`, adding up to about 2.6, so mating would have moved it by about 0.01, where in a founder it's about 0.76.
- **Trying things out did little**, with `mov`, `dad` and `eat` mostly near their limits, where a nudge to a weight hardly changes them.
- **Hardly any was passed on.** Learning moved each weight about 0.04, and half of that is inherited, where mutation moves them by 0.05.
- **Brains grew by crossing more than by mutation**, since a child is made about as complex as its more complex parent.

Satisfaction is hardcoded for now, so that there are fewer things changing at once. Stuart does want it to evolve in the end.

**Claude's suggestions**, which Stuart thinks might be promising but might have downsides too, so none of them is decided:

- comparing satisfaction with usual before it's squashed by the `tanh`, so that anything constant cancels out;
- trying out nudges to neurons rather than to weights;
- changing how much of what's learned is passed on, compared with mutation.

## Open decisions

An arbitrary choice is fine for any of these to get something working: see "Open decisions" in
`sabpoles.md`.

**Provisional choices.** These are built the way described, but only to get something working. Claude
proposed them, and Stuart agreed to them on that basis, so each is still open.

- A neuron formed on a connection counting as one thing with the connection it replaced, so that a child whose parents differ gets
  the one or the other.
- How differences in structure count towards genetic distance, and whether there's a point at which
  parents' structures are too different to breed. For now something only one has counts as a small
  fixed amount plus the size of its weight, and there's no cutoff. That differences count for less the more complex sabpoles
  are is Stuart's, but doing it by averaging everything is Claude's.
- How neurons that have split differently in each parent are lined up. For now each split only one has
  is made in the other or merged back, by chance, one split at a time.
- What sets a child's plasticity. For now it's the midpoint of its parents' plus a little mutation.
  Still to work out is how the distance between birth and learned values should come into it. Random
  noise moves weights away from their birth values too, not only learning, and further the more plastic
  they are and the older the parent is.
- How eyes and cones that evolved separately are told apart. For now they're blended if they have the same
  number, however different they are, so two parents' unrelated eyes can average out to one that's no use.
  Stuart can think of various ways to avoid that, such as the child being likelier to get one parent's or
  the other's, rather than a blend, the more different their values are.
- How learning works, in numbers: nudges lasting a second, a tenth of each staying regardless, a strength of 5, and the gene for what it goes by
  mutating in steps of about 0.005. That random drift should be much less and learning stronger for the same cost, that nudges should
  fade and credit go further back than one step, and that a gene should go very slowly from better or worse than usual towards satisfaction itself,
  is Stuart's.
- What a newly evolved eye is like, other than the split between rods and the two kinds of cone, which is
  Stuart's: its field of view, range, strength and connection, and how near is near.
- What weights a newly formed neuron's connections get. For now 1 in, and the replaced connection's
  weight out.
- How fertility should go by distance. Stuart wants it possible at greater distances than it was, and
  the founders' `fertileDistance` of 0.77 is a guess at that. Being an average, distance no longer grows just with complexity, but
  that also makes it harder for two populations to become too different to breed at all.
- How the mutability gene works: 1, which is as high as it goes and where every founder starts, being what the rules say, 0.1 being the lowest, using the midpoint of the
  parents', and not applying to itself. That there should be one, and that minimal founders should have it at maximum, is Stuart's.
- How much less energy distant children get, and that all of what's lost goes into the ground under the mother.
- What the newer inputs read, their names, and how long they take to fade.
- What counts as only being there for satisfaction, and that it isn't mutated while satisfaction is hardcoded. That it should be as if it weren't there, except that it's
  still inherited, is Stuart's.
- How strong each hardcoded feeling is, what counts as starving, and that they add up. What feels good and bad, and roughly how much, is Stuart's.
- How muscles and tails come and go. Stuart's point is that going from none to some should be a larger
  leap, so that not everyone ends up with them. The chances of gaining and losing one, the smallest sizes
  and inheriting them all or nothing are provisional.

- How the operators work: a multiplying neuron multiplying what it formed after by one plus everything else, one that
  goes by change comparing with a recent average and forming beside a connection rather than replacing it, their
  letters, and how often each forms.
- How much likelier a new eye is at the front.

Still to decide:

- Whether splits can be defined some other way, so that `H` and `L` neurons don't need a special case. A split leaves behaviour as it was by having
  each half pass on half as much, so the highest or lowest of the halves on their own isn't what it was of the whole. For now `H` and `L` add up
  what comes from halves of the same thing before choosing. Stuart doesn't love that, and wants to revisit it, though not right now.
- How changing a neuron's operator avoids giving it a name that's already taken (see Neuron names and
  structural mutation): either numbers are shared across all operators, or the neuron also takes a
  new number, the next free one for its new operator. Stuart is undecided, leaning to the latter.
- Whether compatibility should compare the brains parents would pass on, learning included, or
  only what they were born with. For now it's the former, to be revisited.
