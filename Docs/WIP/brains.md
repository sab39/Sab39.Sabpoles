# Brains, eyes and mutation

Read `sabpoles.md` and `Docs/how-it-works.md` first, if you haven't already.

What's planned for brains, eyes and how both mutate. How they work now is in `Docs/how-it-works.md`.

## Inputs and outputs

Built so far: eyes, energy, food and the direction of nourishment as inputs, and every output planned here. One
of those, `bab`, is to go: see "Pregnancy and birth" in `willingness-and-costs.md`. Still to come, all
Stuart's plan:

- **Inputs:** pregnancy level, movement speed, turn speed, and maybe each of those compared to its
  recent average.
- **Complexity** gets a visual representation and has a cost.

The rest is Stuart's ideas, not yet built, in no particular order within each group.

## Inputs and neurons

- **Event inputs.** Neurons that fire on collision; on eating; on mating, more strongly when it's
  paired and most strongly when it succeeds; and maybe on another sabpole's unsuccessful attempt to
  mate with this one. They exist in every brain, but connections to them have to evolve.
- **Operator neurons.** Neurons with other operations than the ordinary one, such as outputting a
  value based on its input's rate of change, or combining inputs in different ways.
- **Plasticity from learning.** A child's plasticity is meant to be partly inherited, and partly based
  on how far apart the birth and learned values are in the parent. So far it's only inherited.

## Neuron names and structural mutation

What's built is in `Docs/how-it-works.md`. Still to come:

- **More built-in inputs:** `mat` (mating attempt), `prg` (pregnancy), `bmp` (bump), and others not
  named yet.
- **Operator neurons** might get letters other than `N`.

The possible mutations to the structure that aren't built:

- if there turn out to be different neuron operators and they're part of a neuron's identity, change
  a neuron's operator, which changes the last `N` (or other operator letter) in its name, since that
  one is always its own.

## Eyes

- **Direction from eyes.** As well as how much it sees, each eye has an output for roughly which way
  the average centre of everything it's seeing is, between all its rods and cones.
- **Rods see further.** Rods have a longer range than cones for the same cost, which gives them some
  evolutionary value of their own.
- **Eyes mostly at the front.** An eye can still be at any angle, but should be likelier at the front. For
  now a new one looks any way at random, and too many end up at the back.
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

- **Principle: gaining is more common than losing.** Any mutation that adds something should be likelier
  than the one that takes it away. A characteristic can always be lost just by those with it dying off;
  it's gaining one that's hard and relies on randomness.
- **Mutability as a gene** itself.
- **Fertile distance as a gene.** How genetically distant a partner can be for mating to be fertile,
  as a probability rather than a hard cutoff. Whether an attempt leads to pregnancy goes by the
  genetic distance and the mother's value of this gene; the father's doesn't count. Today it's a rule,
  the same for all.
- **Distant children cost more.** The greater the genetic distance between child and mother, the more
  the pregnancy costs. Distance can also mean the child is born with less than full energy: the
  mother still pays in full, and the surplus becomes nourishment in the area. Far enough apart, the
  child might not be viable at all.
- **Merging and dropping as mutations** in their own right: neurons are only merged when a child
  drops a split one parent has, and only dropped when they're disconnected.
- **Structural mutation odds.** It's easy for a mutation to add connections, or remove connections
  with very low weight, but not easy to add a neuron or to split one. Built that way, but the actual
  chances in `FixedForNow` are guesses.

## Open decisions

An arbitrary choice is fine for any of these to get something working: see "Open decisions" in
`sabpoles.md`.

**Provisional choices.** These are built the way described, but only to get something working. Claude
proposed them, and Stuart agreed to them on that basis, so each is still open.

- What a child gets when only one parent has something. For now, all of it or none of it, by chance. A
  neuron formed on a connection counts as one thing with the connection it replaced, so the child gets
  the one or the other.
- How differences in structure count towards genetic distance, and whether there's a point at which
  parents' structures are too different to breed. For now something only one has counts as a small
  fixed amount plus the size of its weight, everything is added up rather than averaged, and there's no
  cutoff.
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
- What a newly evolved eye is like, other than the split between rods and the two kinds of cone, which is
  Stuart's: its field of view, range, strength and connection, and how near is near.
- What weights a newly formed neuron's connections get. For now 1 in, and the replaced connection's
  weight out.
- How fertility should go by distance. `InfertilityPerDifference` was set so that the average pair is as
  likely to be infertile as before distance was added up. Pairs vary much more round that average now.
- How muscles and tails come and go. Stuart's point is that going from none to some should be a larger
  leap, so that not everyone ends up with them. The chance of gaining or losing one, the smallest sizes
  and inheriting them all or nothing are provisional.

Still to decide:

- How changing a neuron's operator avoids giving it a name that's already taken (see Neuron names and
  structural mutation): either numbers are shared across all operators, or the neuron also takes a
  new number, the next free one for its new operator. Stuart is undecided, leaning to the latter.
- Whether compatibility should compare the brains parents would pass on, learning included, or
  only what they were born with. For now it's the former, to be revisited.
