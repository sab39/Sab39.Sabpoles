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
- **Genes varying in value count only slightly towards genetic distance.**

## A general abstraction

Stuart is thinking this might be the point to make a general abstraction for body features, inputs, outputs, mutations and genes:

- **A body feature** is anything that affects how the body works. It needn't be a part: being able to digest meat would be one.
- **Mutations** can add body features and genes.
- **Body features** can carry genes, inputs, outputs, and potentially other body features nested in them, so that eyes can contain rods and cones.
- **In code**, there are abstract base classes for a mutation, a body feature, a brain input and a brain output, and a type for a gene, which probably
  isn't abstract and might even be a struct.

A major advantage is being able to add new kinds of mutations and new body features.

## To decide

- Whether an individual mutation can come about as likelier to be passed on by the mother or by the father.
- Whether there's some special case in genetic compatibility for:
  - having had a mutation and then lost what it did, compared with never having had it;
  - two different mutations with the same structural effect but different identities.
- What it means for the save format. Either there are a lot of copies of every mutation, one in every sabpole that has it, within a zip, or each
  sabpole's JSON files stop being self-contained. For now they are, so that dropping a pair of files in adds a sabpole (`save-format.md`).
