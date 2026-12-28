# Mutations with identity

Read `sabpoles.md` and `Docs/how-it-works.md` first, if you haven't already.

A big refactoring of how evolution and mutation work that Stuart is thinking of, prompted by the results of the last runs. None of it is built. These are his
ideas, noted down quickly, so they're a direction rather than a finished design.

## The ideas

- **Mutations have identity**, rather than being simply structural. Genetic difference is based heavily on the difference between the sets of
  mutations each parent has.
- **Types of mutation differ** in how likely they are and how much weight they carry towards genetic diversity. An individual mutation
  can also randomly have slightly different values from the defaults for its type.
- **Mutations happen independently to each body part, neuron, eye and connection** a sabpole has, so more complex sabpoles are more likely
  to mutate.
- **A mutation both parents have is always inherited, and one only one of them has is 50/50.** That replaces both mutations being likelier to be
  kept than dropped, and children being about as complex as their more complex parent.
- **Mutations can undo other mutations.** One that both parents have is never lost, but another can come on top that undoes it: a "new eye"
  mutation never goes away, but there's also a "lose eye" mutation. So mutations themselves are only ever gained.
- **Adding is likelier than taking away, but only by weighting.** How likely a mutation is depends on what kind it is, and kinds that take something
  away will be weighted to be less likely than ones that add something. Nothing hardcoded makes it that way.
- **Gene values still blend and drift**, and differences between them count only slightly towards genetic distance.
- **A mutation is a thing of its own, not just an aspect of the feature it adds**, so it can do several things at once, in whatever way it describes:
  - adding an eye with its receptors, or flippers with a first connection for how they're used;
  - forming a neuron in the middle of a connection, which removes the connection and adds a neuron and two new ones;
  - splitting a neuron, with a specific process for halves that go into an `H` or `L`, which might settle the special case for them in `brains.md`.

## Hue

- **Hue changes with each mutation, and only with mutations.** It isn't a gene that drifts, so each specific genome has a canonical colour.
- Each mutation might have a change in hue of its own, so that the same set of mutations always gives the same colour, however they came together.
  Stuart's inclination is for it to be random, normally distributed around zero with a standard deviation of about 10 degrees.
- Individual sabpoles might be born with a slight randomness to their hue. Other sabpoles see it too, which discourages evolving to recognise
  exactly one hue, since that would resist mutations. It probably follows the same distribution as a single mutation's change in hue, so that a
  difference of only a couple of mutations generally isn't noticeable, which is deliberate.

## Founders

- **What a founder starts with has fixed identities.** It might even be a single pseudo-mutation that sets up a founder's initial state.
- **There's a mutation that does nothing** except count towards genetic distance and change hue. Over time, at random, a world's founder template gets
  that mutation. So founders that come in later, because the population has sunk, are genetically distinct from the first ones, which if nothing else will help with
  showing species emerging.

## A general abstraction

Stuart is thinking this might be the point to make a general abstraction for organs, inputs, outputs, mutations and genes:

- **An organ** is anything that affects how the body works. It needn't be a visible part: being able to digest meat would be one, as if there were an
  organ that does it.
- **Mutations** can add organs and genes.
- **Organs** can carry genes, inputs, outputs, and potentially other organs nested in them, so that eyes can contain rods and cones.
- **Some organs are unique**: a sabpole only gets one set of flippers and one tail. When two mutations both add one, it's still only added once.
- **A connection's weight is almost just a gene** of a connection as an organ, but it needs a special rule for how learning comes into inheriting it.

A major advantage is being able to add new kinds of mutations and new organs, and to experiment with new capabilities and behaviours.

**In code**, it's a new project, `Sab39.Sabpoles.Evolution`, prototyped before it's hooked up to anything. Stuart wants to be closely involved in designing
its API and code.

- Its `Entities` folder has the base types for mutations, organs, receptors (inputs) and effectors (outputs), all built on `Sab39.Core.Entities`. What's
  true of a whole type is in static members, such as `IMutation<TSelf>`'s, and everything else reads it from the one `IMutationType` object for that
  type. A type can have a class of its own for that, with `[Mutation<TMutationType>]`, or be made by hand without any static members.
- Each type has an `Identifier`, which defaults to its fully qualified type name. A custom type can use something else.
- A gene's type probably isn't abstract, and might even be a struct.
- Folders and namespaces go by theme rather than by kind of type: Brain, with neurons and neural connections as organs and the mutations that create and
  change them; Movement, with fins and a tail and what they can do; Eating; Reproduction; Vision; and so on.

## To decide

- Whether an individual mutation can come about as likelier to be passed on by the mother or by the father.
- Whether there's some special case in genetic compatibility for:
  - having had a mutation and then lost what it did, compared with never having had it;
  - two different mutations with the same structural effect but different identities.
- What happens when a child inherits a mutation but not the one it depends on, such as a connection from an eye it doesn't have. Claude suggested it
  could be carried but dormant, and wake up in a descendant that has both. Stuart finds that interesting but has no strong feelings either way.
- Whether there's an inheritance rule for a unique organ that comes from each parent by a different mutation.
- How genetic distance adds up, and what it does, as sabpoles get more complex and so mutate more. It might be more about costs than fertility, so that
  more complex sabpoles need to evolve ways to store more energy, to be able to carry a pregnancy at a greater distance.
- How often the mutation that does nothing happens in ordinary evolution.
- What it means for the save format. Either there are a lot of copies of every mutation, one in every sabpole that has it, within a zip, or each
  sabpole's JSON files stop being self-contained. For now they are, so that dropping a pair of files in adds a sabpole (`save-format.md`).
