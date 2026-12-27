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
  mutation never goes away, but there's also a "lose eye" mutation.

## To decide

- Whether an individual mutation can come about as likelier to be passed on by the mother or by the father.
- Whether there's some special case in genetic compatibility for:
  - having had a mutation and then lost what it did, compared with never having had it;
  - two different mutations with the same structural effect but different identities.
- What it means for the save format. Either there are a lot of copies of every mutation, one in every sabpole that has it, within a zip, or each
  sabpole's JSON files stop being self-contained. For now they are, so that dropping a pair of files in adds a sabpole (`save-format.md`).
