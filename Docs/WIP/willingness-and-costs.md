# Willingnesses, costs and aging

Read `sabpoles.md` and `Docs/how-it-works.md` first, if you haven't already.

Stuart's ideas, not yet built, in no particular order within each group.

## Willingnesses

- **Willingness to eat controls eating.** It was always meant to, and doesn't now. A sabpole that's
  willing enough should be able to eat until it's full, and founders should start with willingness at
  maximum rather than "average".
- **Willingness to mate acts directly.** The current formula is overcomplicated, to suit founders
  that start at "average", and leaves the link between willingness and actually making an attempt
  obscure. It should be much more direct, and probably not depend on current energy at all, so that
  nothing stops a sabpole mating itself to death except learning or evolving its way out of it.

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
- **Costs come from doing.** Almost all the cost of existence is tied to actively doing something
  that takes energy, such as using muscles or neurons, rather than simply existing. Aging goes by
  energy spent too. So a sabpole with no muscles, tail or hidden neurons pays almost nothing to go on
  living, and barely ages. It's
  tuned so that classic founders still pay about as much to exist as they do now.
- **Willingness to mate costs energy**, as willingness to eat does now, so that the pressure isn't
  purely to maximise it.
- **One simpler cost for eating.** Probably replace today's two costs (upkeep for eating efficiency,
  and willingness to eat while touching no plant) with one that's always paid: in proportion to
  eating efficiency, varying with willingness to eat but never dropping quite to zero. The incentives
  should be much the same without a special case for touching a plant, as long as eating gains more
  than it costs.
- **Willingnesses only cost the active.** What makes a willingness cost anything is whether the
  sabpole is currently doing something that takes energy, not whether the willingness itself is being
  acted on. That's what lets minimal founders (`founders-and-world.md`) keep theirs at maximum for free, with the cost
  arriving once descendants have muscles and neurons and use them.

## Open questions

- How exactly willingness should turn into trying to mate, and how cooldowns fit in, given that it
  should be direct and probably ignore energy (see Willingnesses).
