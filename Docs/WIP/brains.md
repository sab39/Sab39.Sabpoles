# Brains, eyes and mutation

What's planned for brains, eyes and how both mutate. How they work now is in `Docs/how-it-works.md`.

## Next: making the brains real

Stuart's plan for the next step, not yet built or worked through in detail beyond the starting brain
in `Docs/how-it-works.md`:

- **Inputs:** eyes (built, as three), energy level (built), pregnancy level, movement speed, turn speed, and
  maybe each of those compared to its recent average.
- **Outputs:** thrust, turn, the willingnesses, and satisfaction (all built).
- **Zero weights are absence.** Inputs start with weight 0. A zero weight can't be perturbed to
  nonzero during life, only on reproduction, and becoming nonzero is relatively rare, like a node
  split. On reproduction, zero versus nonzero is treated more like existence versus nonexistence
  than simply averaged, even when behavioural dimorphism is low.
- **Complexity** gets a visual representation and has a cost.

The rest is Stuart's ideas, not yet built, in no particular order within each group.

## Inputs and neurons

- **Always-maxed input.** A built-in input that's always at maximum, instead of bias or as a partial
  substitute for it (undecided), so that what bias does can be learned rather than only inherited.
- **Event inputs.** Neurons that fire on collision; on eating; on mating, more strongly when it's
  paired and most strongly when it succeeds; and maybe on another sabpole's unsuccessful attempt to
  mate with this one. They exist in every brain, but connections to them have to evolve.
- **More neuron operations**, such as reacting to an input's rate of change, or combining inputs in
  different ways.
- **Inherited learnability.** Per-connection "learnability" numbers could be an inherited trait.

## Neuron names and structural mutation

The current proposed structure, to replace the node IDs described in `Docs/how-it-works.md`. Every neuron's name
is built from how it came to exist, in postfix notation, so it's unique within a brain, repeatable,
and describes its provenance.

- **Built-in neurons** are single letters: outputs such as `m` (move) and `t` (turn), inputs such as
  `h` (health) and `z` (the always-maxed input). They can't use the letters that have a meaning in
  the notation: `n`, `a`, `b`, `e`, `r` and `c`.
- **Connections** are an ordered pair of neurons and a weight: `z-m(1.0)` is constant movement.
- **Formed from scratch** is a number and `n`, after the two neurons it formed between: `zm1n` is the
  first neuron formed on `z-m`. The number is the lowest, from 1, for which no neuron in the brain
  has that name anywhere in its own: if `zm1n`, `zm1na` or `zm1nt1n` exists, the next is `zm2n`.
  More kinds of neuron might get letters other than `n`.
- **Split** is `a` or `b` on the end: `zm1n` becomes `zm1na` and `zm1nb`. Two neurons are related by
  splitting only if their names differ just by `a`s and `b`s on the end; one name merely starting
  with the other isn't enough, since `zm1nt1n` is a different neuron from `zm1n`.
- **Eyes** are a number and `e`, with `r` after it for the eye's rods and a number and `c` for each of
  its cones: `1er`, `1e1c`, `1e2c`. Splitting the eye gives `1ear` and `1ea1c`, `1ebr` and `1eb1c`;
  splitting a cone gives `1e1ca` and `1e1cb`. A new eye, or a new cone in an existing eye, takes the
  next free number, as new neurons do. Eye naming isn't fully figured out yet.

The possible mutations to the structure:

- add a connection with a low weight between two existing neurons;
- form a new neuron in the middle of a connection, replacing it: `z-m(1.0)` becomes `z-zm1n(1.0)`
  and `zm1n-m(1.0)`;
- split a neuron that isn't an input or output, sharing out the weights as splits do now;
- split an eye or a cone, or add a new one;
- if there turn out to be different neuron operators and they're part of a neuron's identity, change
  a neuron's operator, which changes the last `n` (or other operator letter) in its name, since that
  one is always its own;
- drop a connection with a low weight, and with it any neuron left with no inputs or no outputs.

The rule for which parents are compatible (at most one split between them for any node) might be able
to become a bit more flexible with this structure.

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
- **Pathway structure in reproduction.** Gain and loss of pathways, and merging and dropping of
  neurons and eyes as mutations in their own right, during reproduction.
- **Structural mutation odds.** It's easy for a mutation to add connections, or remove connections
  with very low weight, but not easy to add a neuron or to split one. A new hidden neuron always starts out
  connected, by forming on a connection or by splitting from another neuron and sharing its
  connections. A brand new eye can appear (see "New eyes as data").

## Open questions

- How changing a neuron's operator avoids giving it a name that's already taken (see Neuron names and
  structural mutation): either numbers are shared across all operators, or the neuron also takes a
  new number, the next free one for its new operator. Stuart is undecided, leaning to the latter.
- Whether compatibility should compare the brains parents would pass on, learning included, or
  only what they were born with. For now it's the former, to be revisited.
