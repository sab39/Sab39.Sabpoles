# Brains, eyes and mutation

Read `sabpoles.md` and `Docs/how-it-works.md` first, if you haven't already.

What's planned for brains, eyes and how both mutate. How they work now is in `Docs/how-it-works.md`.

## Next: making the brains real

Stuart's plan for the next step, not yet built or worked through in detail beyond the starting brain
in `Docs/how-it-works.md`:

- **Inputs:** eyes (built, as three), energy level (built), pregnancy level, movement speed, turn speed, and
  maybe each of those compared to its recent average.
- **Outputs:** thrust, turn, the willingnesses, and satisfaction (all built).
- **Connections exist or they don't.** A connection that exists can have any weight, including zero,
  and one that doesn't isn't the same as one with a weight of zero. Connections come and go only by
  structural mutation and inheritance (below), never during life.
- **Complexity** gets a visual representation and has a cost.

The rest is Stuart's ideas, not yet built, in no particular order within each group.

## Inputs and neurons

- **`fix` replaces bias.** A built-in input that's always at maximum. A neuron's bias becomes the
  weight of a connection from `fix`, so it can be learned rather than only inherited.
- **Outputs can feed other neurons**, and a neuron can connect to itself.
- **Event inputs.** Neurons that fire on collision; on eating; on mating, more strongly when it's
  paired and most strongly when it succeeds; and maybe on another sabpole's unsuccessful attempt to
  mate with this one. They exist in every brain, but connections to them have to evolve.
- **Operator neurons.** Neurons with other operations than the ordinary one, such as outputting a
  value based on its input's rate of change, or combining inputs in different ways.
- **Plasticity.** Each connection has a plasticity: how much it can change during learning. A child's
  is partly inherited, and partly based on how far apart the birth and learned values are in the
  parent.

## Neuron names and structural mutation

The current proposed structure, to replace the node IDs described in `Docs/how-it-works.md`. Every neuron's name
is built from how it came to exist, in postfix notation, so it's unique within a brain, repeatable,
and describes its provenance.

- **Built-in neurons** are three lowercase letters. Uppercase letters are for structure: `N`, `A`,
  `B`, `E`, `R` and `C`. More of both can be added later.
  - Outputs: `mov` (move), `trn` (turn), `mom` (mother), `dad` (father), `bab` (give birth), `eat`,
    `sat` (satisfaction).
  - Inputs: `fix` (always at maximum), `nrg` (energy), `plt` (plants being touched), `mat` (mating
    attempt), `prg` (pregnancy), `bmp` (bump), and others not named yet.
- **Connections** are an ordered pair of neurons and a weight: `fix-mov(1.0)` is constant movement.
- **Formed from scratch** is a number and `N`, after the two neurons it formed between: `fixmov1N` is
  the first neuron formed on `fix-mov`. The number is the lowest, from 1, for which no neuron in the
  brain has that name anywhere in its own: if `fixmov1N`, `fixmov1NA` or `fixmov1Ntrn1N` exists, the
  next is `fixmov2N`. Operator neurons might get letters other than `N`.
- **Split** is `A` or `B` on the end: `fixmov1N` becomes `fixmov1NA` and `fixmov1NB`. Two neurons are
  related by splitting only if their names differ just by `A`s and `B`s on the end; one name merely
  starting with the other isn't enough, since `fixmov1Ntrn1N` is a different neuron from `fixmov1N`.
- **Eyes** are a number and `E`, with `R` after it for the eye's rods and a number and `C` for each of
  its cones: `1ER`, `1E1C`, `1E2C`. Connections come from the rods and cones, not from the eye as a
  whole; today's founders' eyes are all cones, so theirs come from `1E1C`, `2E1C` and `3E1C`.
  Splitting the eye gives `1EAR` and `1EA1C`, `1EBR` and `1EB1C`; splitting a cone gives `1E1CA` and
  `1E1CB`. A new eye, or a new cone in an existing eye, takes the next free number, as new neurons
  do. Eye naming isn't fully figured out yet.

The possible mutations to the structure:

- add a connection with a low weight between two existing neurons;
- form a new neuron in the middle of a connection, replacing it: `fix-mov(1.0)` becomes
  `fix-fixmov1N(1.0)` and `fixmov1N-mov(1.0)`;
- split a neuron that isn't an input or output, sharing out the weights as splits do now;
- split an eye or a cone, or add a new one;
- if there turn out to be different neuron operators and they're part of a neuron's identity, change
  a neuron's operator, which changes the last `N` (or other operator letter) in its name, since that
  one is always its own;
- drop a connection with a low weight.

A neuron that's left disconnected disappears during mating. That goes by reachability, since loops
and self-connections mean a disconnected neuron can still have inputs and outputs: it has to be
reachable from an input, and an output has to be reachable from it.

## Eyes

- **Separate cones and rods.** An eye can have several cones tuned to different hues, and its rods
  and each cone are separate outputs rather than only a composite. Each cone has a gene for how far
  its hue is absolute or relative to the sabpole's own.
- **New eyes as data.** What a newly evolved eye looks like is data-driven, as founders are. One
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

- **Mutability as a gene** itself.
- **Fertile distance as a gene.** How genetically distant a partner can be for mating to be fertile,
  as a probability rather than a hard cutoff. Whether an attempt leads to pregnancy goes by the
  genetic distance and the mother's value of this gene; the father's doesn't count.
- **Distant children cost more.** The greater the genetic distance between child and mother, the more
  the pregnancy costs. Distance can also mean the child is born with less than full energy: the
  mother still pays in full, and the surplus becomes nourishment in the area. Far enough apart, the
  child might not be viable at all.
- **Pathway structure in reproduction.** Gain and loss of pathways, and merging and dropping of
  neurons and eyes as mutations in their own right, during reproduction.
- **Structural mutation odds.** It's easy for a mutation to add connections, or remove connections
  with very low weight, but not easy to add a neuron or to split one. A new hidden neuron always starts out
  connected, by forming on a connection or by splitting from another neuron and sharing its
  connections. A brand new eye can appear (see "New eyes as data").

## Open decisions

An arbitrary choice is fine for any of these to get something working: see "Open decisions" in
`sabpoles.md`.

- What a child gets when only one parent has a neuron or connection. Tentatively and arbitrarily, all
  of it or none of it, by chance. Forming a neuron replaces a connection, so if each difference is
  left to chance separately, a child can get both the connection and the neuron that replaced it, or
  neither.
- How differences in structure count towards genetic distance. Distance is an average over every
  inherited number, so one difference counts for much more in a small brain than in a big one.
- How neurons that have split differently in each parent are lined up, and whether there's still a
  point at which parents' structures are too different to breed. Today that's more than one split
  between them for any node.
- How the distance between birth and learned values sets a child's plasticity. Random noise moves
  weights away from their birth values too, not only learning, and further the more plastic they are
  and the older the parent is.
- How changing a neuron's operator avoids giving it a name that's already taken (see Neuron names and
  structural mutation): either numbers are shared across all operators, or the neuron also takes a
  new number, the next free one for its new operator. Stuart is undecided, leaning to the latter.
- Whether compatibility should compare the brains parents would pass on, learning included, or
  only what they were born with. For now it's the former, to be revisited.
