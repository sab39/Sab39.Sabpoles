# Willingnesses, costs and aging

Read `sabpoles.md` and `Docs/how-it-works.md` first, if you haven't already.

Stuart's ideas, not yet built, in no particular order within each group.

## Mating attempts

Sabpoles wear themselves out trying to mate (see Open questions). Trying pushes the two apart, harder if nothing
came of it. Stuart has no definite conclusion yet about what else to do, but these are possibilities:

- a cooldown that gets longer over time, like the backoff used when retrying failed network calls;
- some memory of each partner, so that attempts get less likely with ones that haven't reciprocated;
- attempts to mother getting less likely with fertility distance;
- attempts that aren't reciprocated feeling bad rather than good, but costing much less.

## Pregnancy and birth

- **What counts as complexity:** so far, how many hidden neurons, rods and cones there are, and having muscles and a
  tail. Later, extra features such as armour, jaws, energy storage capacity and the ability to eat meat.

**Provisional choices.** Stuart decided that pregnancies should last longer and cost more the bigger and more complex
the child, that its whole body should be paid for over the pregnancy, and that size at birth should be a gene. How
that's worked out is Claude's, to get something working, so it's open:

- every number: seconds per unit of area, how much each part adds, how much of what the child could exert is charged,
  and the premium for genetic distance;
- complexity adding up evenly, rather than super-linearly as in the principle below;
- size at birth being a fraction of the child's adult radius, and the child's own gene rather than its mother's;
- a mother who can't fill her newborn giving it whatever she has left.

## Costs and aging

- **Principle: each factor's cost grows super-linearly, and factors are independent.** This goes for
  energy costs and any other kind there might be. If a unit of tail length costs X and a unit of size
  costs X, the two together cost 2X, but two units of tail length cost more than 2X. Stuart is leaning
  towards exponential growth rather than, say, quadratic, tuned so that early increases from the
  default are relatively cheap: one eye is cheap, two are moderately expensive, three are a lot more
  expensive, and so on.

  Tentatively, with the maths still to be worked out: it's a feature's cost per use that grows
  super-linearly, so swimming would cost "muscle cost" times thrust, where muscle cost is what grows
  super-linearly with muscle strength.

  Not every cost has to be energy. Not decided, but what goes up super-linearly with eyes, for instance,
  could be what using them costs, what they add to a pregnancy, how unlikely another is to evolve in the
  first place, and so on.
- **Willingness to mate costs energy**, as willingness to eat does now, so that the pressure isn't
  purely to maximise it.
- **One simpler cost for eating.** Probably replace today's two costs (upkeep for eating efficiency,
  and willingness to eat while touching no plant) with one that's always paid: in proportion to
  eating efficiency, varying with willingness to eat but never dropping quite to zero. The incentives
  should be much the same without a special case for touching a plant, as long as eating gains more
  than it costs.
- **Willingnesses only cost the active.** What makes a willingness cost anything is whether the
  sabpole is currently doing something that takes energy, not whether the willingness itself is being
  acted on. That's deliberate: minimal founders (`founders-and-world.md`) are meant to exist basically for
  free, floating around doing nothing and still able to mate, with their willingnesses always at maximum.
  Descendants only start paying for that as they get more complex and able to do things.

## Open questions

- Whether charging for neurons changing state is right when they drive nothing. A minimal founder's
  nourishment sense keeps changing its turn output, so it pays for that although it has no tail to turn
  with. Stuart doesn't see an obvious general solution yet.
- Whether fins should cost a bit less. In `gentle` worlds run for an hour, fins average about 22% of a
  population, against 51% for tails and 28% for eyes. Stuart's thinking is that a tail costs nothing except
  when turning, while fins cost whenever they're used, so how they're wired matters as much as the cost:
  when founders swam all the time rather than only off plants, fins averaged about 12%.
- How to stop sabpoles wearing themselves out trying to mate. In new `gentle` worlds, founders that drift
  together keep trying, and mostly failing, until few have the energy to try at all. Births all but stop, and
  most of these worlds fall back to founding within 20 minutes. Mating takes most of the energy they ever
  spend. See Mating attempts for possibilities.
- How exactly willingness should turn into trying to mate, and how cooldowns fit in. For now it tries whenever
  it's more willing than not, ignoring energy. Only that it should be direct, and probably ignore energy, is
  Stuart's.
- How willingness to eat should control eating. For now it scales how fast it eats, which is Claude's choice.
- How hard mating should push the two apart. That it should, and much harder when it fails, is Stuart's, but the
  numbers are guesses.
