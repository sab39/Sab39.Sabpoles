# Mutations with identity

Read `sabpoles.md` and `Docs/how-it-works.md` first, if you haven't already.

A big refactoring of how evolution and mutation work, prompted by the results of the last runs. It's in
`Sab39.Sabpoles.Evolution`, and how what's built works is in "Organs", "Mutation" and "Reproduction" in `Docs/how-it-works.md`. The ideas are Stuart's, and they're a direction rather than a finished design.

## What's next

Everything sabpoles could already do is built this way now, besides two things that Stuart dropped for now but wants back. Both are in commit `46d8f64`, the last that had them, to see how they used to work:

- **Satisfaction that evolves**: see "Learning and inheritance" in `brains.md`.
- **Founders from files**, so that a world can have its own, and different geneses with them. He's more interested in what can evolve than in changing where it starts. For now what a founder has is in `FounderMutation` and `Founders`. A
  problem to solve then: every founder's one mutation has the same ID, so founders of different kinds would count as having the same one.

Also:

- **eating and reproduction as organs of their own**, rather than part of the body. Stuart put that off until the rest was done. Stomachs are an organ, but the eating itself is still the body's, for meat as well as plants;
- later, ideally, source-generating how mutations are saved, rather than going by reflection: `save-format.md`.

Stuart expects it to need some deliberate optimization too, since a nice open-ended, generic architecture often doesn't perform as well without it.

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
- **A mutation that removes something names the mutations that added it.** If one it doesn't name adds the same thing, it's still there. So what order
  mutations happened in, and which parent each came from, makes no difference. It needn't undo everything those mutations did: one can remove just one
  of the two neurons that a split made.
- **Adding is likelier than taking away, but only by weighting.** How likely a mutation is depends on what kind it is, and kinds that take something
  away will be weighted to be less likely than ones that add something. Nothing hardcoded makes it that way.
- **Gene values still blend and drift**, and differences between them count only slightly towards genetic distance.
- **A mutation is a thing of its own, not just an aspect of the feature it adds**, so it can do several things at once, in whatever way it describes:
  - adding an eye with its receptors, or flippers with a first connection for how they're used;
  - forming a neuron in the middle of a connection, which removes the connection and adds a neuron and two new ones;
  - splitting a neuron, with a specific process for halves that go into a highest or lowest neuron, which might settle the special case for them in `brains.md`.

## Hue

- **Hue changes with each mutation, and only with mutations.** It isn't a gene that drifts, so each specific genome has a canonical colour.
- Each mutation might have a change in hue of its own, so that the same set of mutations always gives the same colour, however they came together.
  It's random, normally distributed around zero with a standard deviation of about 10 degrees times how much that type of mutation counts towards genetic distance. That those two are one number, and that only gaining something big gets a bump rather than losing it, is Stuart's.
- Individual sabpoles might be born with a slight randomness to their hue. Other sabpoles see it too, which discourages evolving to recognise
  exactly one hue, since that would resist mutations. It probably follows the same distribution as a single mutation's change in hue, so that a
  difference of only a couple of mutations generally isn't noticeable, which is deliberate.

## Founders

- **What a founder starts with has fixed identities.** It might even be a single pseudo-mutation that sets up a founder's initial state.
- **There's a mutation that does nothing** except count towards genetic distance and change hue. Over time, at random, a world's founder template gets
  that mutation. So founders that come in later, because the population has sunk, are genetically distinct from the first ones, which if nothing else will help with
  showing species emerging.

## A general abstraction

Along with that comes a general abstraction for organs, inputs, outputs, mutations and genes:

- **An organ** is anything that affects how the body works. It needn't be a visible part: being able to digest meat would be one, as if there were an
  organ that does it.
- **Mutations** can add organs and genes.
- **Organs** can carry genes, and other organs nested in them, so that eyes can contain rods and cones. Each has a parent and children, and the body
  is the organ that all the rest are in.
- **Receptors (inputs) and effectors (outputs) are kinds of organ.** A neuron is an organ that's both.
- **Organs belong to the living sabpole**, which has them made for it from its mutations.
- **Each organ has an ID, which the mutation that adds it picks.** That can be the mutation's own ID with a number or a meaningful name, a fixed name, or
  one that says what the organ is made from, so that several mutations could add the same thing.
- **Genes are identified by the organ's ID and the name of the property**, so they match between sabpoles that share the mutation. They're properties of
  the organ of type `Gene`, marked with `[Gene]`.
- **A unique organ is one that always has the same ID.** A sabpole only gets one set of flippers and one tail, so when two mutations both add one,
  they're adding the same one.
- **A connection's weight is almost just a gene** of a connection as an organ, but it needs a special rule for how learning comes into inheriting it.

A major advantage is being able to add new kinds of mutations and new organs, and to experiment with new capabilities and behaviours.

**In code**, it's the project `Sab39.Sabpoles.Evolution`. Stuart wants to be closely involved in designing
its API and code. It has unit tests in `Sab39.Sabpoles.Evolution.Tests`, with the ones for saving in `Sab39.Sabpoles.Engine.Tests`, and he'd like to get better at having those for `Sab39.*` code in general.

- Its `Mutations` and `Organs` folders have the base types for each, both built on `Sab39.Core.Entities`. What's
  true of a whole type is in static members, such as `IMutation<TSelf>`'s, and everything else reads it from the one `IMutationType` object for that
  type. A type can have a class of its own for that, with `[Mutation<TMutationType>]`, or be made by hand without any static members.
- Each type has an `Identifier`, which defaults to its class name without any suffix for its family: `GainFinsMutation` is `GainFins`. Save files repeat it a
  lot, so it's short. If two classes have the same name, one has to use something else.
- Every organ that a new child has from what it inherits gets a chance at each type of mutation, by `IMutationType.GetMutationFor`. That's given the sabpole,
  the organ and the `Random` to use, so that runs can be repeated, and returns a new mutation or null.
- What usually decides that is which kind of organ the mutation applies to, such as the body for gaining fins and the fins for losing them, and how
  likely it is. But those are only how the usual `MutationType` does it, so a type of its own can go about it any other way.
- **Mutations are saved by serializing them as they are.** So each has one constructor, which takes its `MutationOrigin` and whatever else there is to it, and a public property for
  each of those. Anything random is picked in `Create`.
- Each mutation has a random hue shift, and each sabpole one of its own that isn't passed on, both with a standard deviation of 10 degrees, times its distance weight for a mutation's.
- **How much a mutation counts towards genetic distance is settled when it's created**, and it keeps that as its `Distance`. By default it's its type's `DistanceWeight`, give or take a little, but a type can give any one mutation a weight of its own by passing it to `CreateOrigin`.
- **It can count for something else in a particular sabpole**, by `GetDistanceIn`, which is given the `Phenotype` that has it. That a dormant stomach counts as never having had one is Stuart's. That a lost one does too was Claude's choice, as was leaving out the genes of every useless organ. Hue doesn't go by any of this: a dormant stomach's mutation still shifts it.
- What a sabpole is born as, genome and body, is its `Phenotype`. What organs can do, sense and cost is up to them: see "Organs" in `Docs/how-it-works.md`.
- **What new organs' genes start as** can go by the world's settings, through `BodyBuilder.World`. Nothing else that a mutation does can, since it has to do the same wherever it ends up.
- **Mutations have an `ApplyTo` that changes the organ they apply to**, with a `BodyBuilder` to add and remove organs, so what one does is completely open-ended.
  - Adding an organ throws if there's already one with that ID, unless it's of the same type and in the same place, when it's the same organ. Nothing notices
    before both are applied, so two mutations that clash can go unnoticed until a descendant has both.
  - The order they're applied in was Claude's choice: each new mutation has a `Sequence` one higher than any its sabpole already had, and they go by that and
    then by ID. One whose organ isn't there waits until it is, and is dormant if that never happens.
  - So order can matter: an organ that's removed and gained again doesn't get back what earlier mutations had added inside it.
  - A sabpole only ever has one body, and each mutation is only applied to it once. `ChildOf` applies what's inherited, blending and drifting each organ's genes
    as it's made, and then applies each new mutation to that same body, so that the next one can see what it did.
- **If two mutations both add the same organ, by ID, a child is guaranteed to get at least one of them** (`SharedOrgans`). It can't foresee everything other mutations do, so now and then one is still missing. It goes for
  anything both add, so parents where one has only fins and the other only a tail never have a child with neither, since both of those add `thrust`.
- **Genes** are in its `Genes` folder. A `Genome` is a sabpole's mutations and a value for each gene of every organ they add, and of the body: what it takes to make it again.
  - `OrganType` sets an organ's genes by reflection just after making it, so its constructor and initializers can't use them. To avoid that, Stuart might
    go back to organs getting them from their `OrganContext`, or use a source generator.
  - A mutation says what the genes of an organ it adds start as. The body's are in `SabpoleBody.StartingGenes`, some of which `Founders`
    picks from a range instead. Both are placeholders until founders come from files.
  - An organ that isn't in the body because its parent isn't there keeps its values, without drifting. One that's removed loses them.
  - An organ can pass on something other than what it inherited, by `GetGeneToPassOn`, which is how some of what a brain has learned gets into its children's connections.
- **For the first pass**, and likely to change later:
  - effectors come with the body parts they're for, and the mutations that add those also add blank wires to them.
    Losing the part loses its effector, and everything connected to that;
  - eating and reproduction are built into the body, rather than being organs of their own, until the basics are working. So every body has their
    receptors and effectors from the start, as it does the receptors for how fast it's moving and turning: `SabpoleBody.BuiltIn`.
- **The brain and eyes** have organs for connections, the five kinds of neuron, eyes, rods and cones, and mutations that gain, lose, form and split them. Unless it
  says otherwise, how was Claude's choice:
  - A connection is part of what it goes to, and goes away with either end. A mutation can put off part of what it does until several organs are there, by
    `BodyBuilder.When`, so a new eye is there even if what it would connect to isn't.
  - Splitting, merging and forming a neuron replace organs with new ones, which start with whatever values the old ones had at the time.
  - Each half knows what it was before it split, so that neurons that take the highest or lowest can still add halves up first.
  - Neurons that can't do anything are still in the body, but marked with `IsUseless`. No mutations happen to them, nothing new connects to them, and they
    shouldn't cost anything. The same goes for stomachs too small to work, and their receptors, except that those can still be lost (`HappensToUseless`).
  - Chances are for each organ, set to come to about what they used to for a simple sabpole.
- **Eyes and neurons that evolved separately are never blended**, unlike before.
- Apart from `Mutations`, `Organs` and `Genes`, folders and namespaces go by theme rather than by kind of type: Brain, with neurons and neural connections as organs and the mutations that create and
  change them; Movement, with fins and a tail and what they can do; Eating, with stomachs; Claws; Healing; Smell; Reproduction; Vision; and so on.

## Whether species emerge

A crude breeding test, with 200 sabpoles, no selection, and about 0.3 new mutations in each child, nearly all from a mutation that does nothing. Distance
was how many mutations one parent has and the other doesn't, and 60 or more was always infertile. After 1000 to 1500 generations, **none of the runs had split into
groups that couldn't breed with each other**:

| Fertility | Who mates | Runs | Average distance at the end |
|---|---|---|---|
| Any two can breed | Anyone | 6 | 128 to 141 |
| Falls evenly from certain at 0 to none at 60 | Anyone, a mother trying one father after another | 10 | 35 to 41 |
| The same | Anyone, with a new pair if one fails | 6 | 25 to 30 |
| The same | Only those nearby | 4 | 38 to 41 |
| Certain below 60 and none from there | Anyone | 4 | 50 to 52 |
| The same | Only those nearby | 4 | 51 to 53 |

So distance settled below the limit rather than going past it and splitting. Being less fertile also kept mutations from building up: about 50 to 110
each where fertility fell evenly over 1500 generations, against about 500 where any two could breed. Whether hue would make species obvious wasn't
tested, since there weren't any.

Stuart doesn't intend to do more experiments like this in the short term. **Claude's ideas for what to try** if that changes, or in real worlds, none of them
tested or decided:

- keeping populations apart for a long time and then letting them mix, or adding a cluster of new founders to an old population;
- many more mutations with a limit to match, since with few of them chance might blur the limit too much for groups to separate;
- a lower limit, compared with how far apart a population would drift if any two could breed;
- a bigger world, compared with how far sabpoles go to mate;
- preferring to mate with those of a similar hue, or selection for different things in different places.

## To decide

- Whether genetic distance is right. Stuart wanted something plausible to begin with, rather than a placeholder. That mutations count most, that types differ, that each varies a little and that genes only count slightly is his. The rest
  is Claude's: every number, that genes count by their average difference, that how far apart they are goes by how fast they drift, and that learning doesn't count. With founders' `HalfFertileDistance` at 0.38, half of pairings are infertile at 38 ordinary
  mutations apart. With no selection, among 20 sabpoles, any two were 0.17 apart after 30 generations and 0.30 after 120, about 0.01 of it from genes.
- What to do about sabpoles having more and more mutations. With no selection, they have about 160 each after 200 generations, many of which do nothing any more, such as
  gaining a connection that's since been lost. Every one of them is applied to each child that inherits it.
- Whether a child's body can be made without applying every mutation it inherits, by taking advantage of already having its parents' bodies. That's Stuart's idea, to explore
  at some later point. He's not certain that it's efficiently possible.
- What happens when one parent has split a neuron and the other has a newer connection to it. For now that connection is dormant in a child that gets both.
- Whether mutations can be unique, as organs can, so that there's never more than one that gains fins, say. That goes against each mutation having a random hue
  shift of its own.
- Whether an individual mutation can come about as likelier to be passed on by the mother or by the father.
- Whether there's some special case in genetic compatibility for:
  - having had a mutation and then lost what it did, compared with never having had it;
  - two different mutations with the same structural effect but different identities.
- What happens when a child inherits a mutation but not the one it depends on, such as a connection from an eye it doesn't have. Claude suggested it
  could be carried but dormant, and wake up in a descendant that has both. Stuart finds that interesting but has no strong feelings either way.
  For now that's what happens to an organ whose parent isn't there: the mutation's still there, but the organ isn't made.
- How genetic distance adds up, and what it does, as sabpoles get more complex and so mutate more. It might be more about costs than fertility, so that
  more complex sabpoles need to evolve ways to store more energy, to be able to carry a pregnancy at a greater distance.
- Whether swimming and holding still should have an effector each. For now it's one, negative for holding still, to be compatible with how it already
  works. That means one with a tail but no fins has an effector that does nothing when it's positive.
- How often the mutation that does nothing happens in ordinary evolution.
