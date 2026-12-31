# Willingnesses, costs and aging

Read `sabpoles.md` and `Docs/how-it-works.md` first, if you haven't already.

Stuart's ideas, not yet built, in no particular order within each group.

## Mating attempts

Other ways to stop sabpoles wearing themselves out trying to mate, besides what's built. Stuart has no definite
conclusion about them, but they're possibilities:

- a cooldown that gets longer over time, like the backoff used when retrying failed network calls;
- some memory of each partner, so that attempts get less likely with ones that haven't reciprocated.

## Pregnancy and birth

- **What counts as complexity:** so far, how many hidden neurons, rods and cones there are, and having muscles and a
  tail. Later, extra features such as armour, jaws and the ability to eat meat.

**Provisional choices.** Stuart decided that pregnancies should last longer and cost more the bigger and more complex
the child, that its whole body should be paid for over the pregnancy, and that size at birth should be a gene. How
that's worked out is Claude's, to get something working, so it's open:

- every number: seconds per unit of area, how much each part adds, how much of what the child could exert is
  charged, and the premium for genetic distance;
- complexity adding up evenly, part by part, rather than super-linearly as energy costs do, except for eyes. That what size and complexity cost
  shouldn't compound is Stuart's;
- how pregnancies wait for food: slowing the child's growth down, needing to be half full afterwards, and the curve by which she runs out of
  time. That they should wait, less and less well as time goes on, until the birth happens regardless, is Stuart's. So is that it only goes by whether there's enough energy for both of them to be decently
  well fed afterwards, that how long she can wait is a share of how long it should take and really is that long, and that together they come to about 16 seconds for founders;
- lengthening pregnancies only by how big the child is, and not by how complex;
- how steeply founders' willingness to mother goes by energy. That it goes by that instead of being on a plant is Stuart's;
- size at birth being a fraction of the child's adult radius, and the child's own gene rather than its mother's;
- exactly what the birth cost that a pregnant mother can hold 80% of extra is made of. The 80%, leaving out her age, and that it grows
  through the pregnancy, are Stuart's;
- a mother who can't fill her newborn giving it whatever she has left. That filling it can kill her is Stuart's, so that
  there's pressure for a difference between size at birth and adult size.

## Costs and aging

**Provisional choices.** That sabpoles should age by time as well as by the energy they spend is Stuart's. That the two add up, and how much
of its aging `lively` gets from time, are Claude's.

That one eye should cost little and several a lot, both to have and to be born with, and that each should make another rarer, is
Stuart's. How much one costs, and each costing twice the one before, are Claude's. So is making splitting an eye rarer in the same way.

That a tail should help with stopping, and cheaper than fins, how strong the smallest of each are together, and that it should be some
effort even in calm water, is Stuart's. Sharing that strength evenly between them, the tail costing half as much, and the least effort
being a tenth are Claude's.

That there should be one setting for how plentiful energy is, and that `lively` should have it above 1, is Stuart's.
So is that it goes by how much energy they get from eating, and never by what anything costs. That above 1 was from before there were eddies, when sabpoles were dying of hunger. It's 0.5 now, which is Claude's,
from trials: see "Tuning, now that there are eddies" in `ecosystem-stability.md`.

That a brain should cost by how many neurons and connections it has, super-linearly, and not by how much it thinks or feels, is Stuart's. How much each
costs, where each cost gets steep, and leaving body size out of it since costs already go by area, are Claude's.

That being willing to mate should cost energy but only for sabpoles that are doing something is Stuart's. Making it a share of what swimming, stopping and
turning cost is Claude's. So are the numbers for what being able to eat costs.

That the smallest fins and tails, and using them gently, should cost much less, with costs going up faster with their size and with effort instead, is Stuart's. Going by the square of each, that being from a size of 1 and full
effort, and small ones counting for less in pregnancy and birth too, are Claude's.

That holding more energy should make a sabpole heavier, and cost its mother more, is Stuart's. How much heavier, and what that makes harder, are Claude's.

- **Principle: each factor's cost grows super-linearly, and factors are independent.** This goes for
  energy costs, which are built that way, and any other kind there might be. If a unit of tail length costs X and a unit of size
  costs X, the two together cost 2X, but two units of tail length cost more than 2X.

  Not every cost has to be energy. Not decided, but what goes up super-linearly with eyes, for instance,
  could be what using them costs, what they add to a pregnancy, how unlikely another is to evolve in the
  first place, and so on.
- **Principle: willingness to mate only costs the active.** What makes it cost anything is whether the
  sabpole is currently doing something that takes energy, not whether the willingness itself is being
  acted on. That's deliberate: minimal founders (`founders-and-world.md`) are meant to exist basically for
  free, floating around doing nothing and still able to mate, with their willingnesses always at maximum.
  Descendants only start paying for that as they get more complex and able to do things.

## Open questions

- The numbers in how mating is decided. That the chance should depend on energy without a threshold, simply enough to
  show, that failed tries should be much cheaper, and that mating should feel good or bad, is Stuart's. Willingness times
  energy, waiting a second after deciding not to, and how much each costs and is felt are Claude's.
- How willingness to eat should control eating. For now it scales how fast it eats, which is Claude's choice.
- How hard mating should push the two apart. That it should, and much harder when it fails, is Stuart's, but the
  numbers are guesses.
