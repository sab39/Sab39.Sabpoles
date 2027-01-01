# Brains, eyes and mutation

Read `sabpoles.md` and `Docs/how-it-works.md` first, if you haven't already.

What's planned for brains, eyes and how both mutate. How they work now is in `Docs/how-it-works.md`.

How they evolve is in `mutations.md`.

## Inputs and outputs

Still to come:

- **Complexity** gets a visual representation. It already costs something.

The rest is Stuart's ideas, not yet built, in no particular order within each group.

## Inputs and neurons

- **More operator neurons**, besides the ones that multiply, that go by change, and that take the highest or lowest.
- **Plasticity from learning.** A child's plasticity is meant to be partly inherited, and partly based
  on how far apart the birth and learned values are in the parent. So far it's only inherited.

## Structural mutation

What's built is in `Docs/how-it-works.md`. The possible mutations to the structure that aren't built:

- change what kind a neuron is.

## Eyes and scents

- **Rods see further.** Rods have a longer range than cones for the same cost, which gives them some
  evolutionary value of their own.
- **New eyes as data.** What a newly evolved eye looks like is data-driven, rather than by the settings in `VisionSettings`. One
  option, maybe the default, starts it with a cone tuned to the sabpole's own hue and another to
  plant green, for a head start on being useful. A new eye should start out weak, but without both
  the eye and its wiring having to evolve before it does anything: an insensitive eye and a
  near-zero weight on its connections come to much the same thing, so only one of them needs to
  start low. How much of a head start it gets is part of the data, down to none at all, to see what
  can evolve from there.
- **Maybe stronger signals.** What eyes see got much weaker when they started going by how big things look. We might want to bump the signal up, so that it averages out closer to what it was before.
- **Scents that are more like real ones**, for some time later. They'd have some of the downsides of actual scent, such as a delay, and getting less accurate over time and with distance, so that how precise eyes are has value of its own.
- **Detecting patterns.** Once creatures can have patterns (spots and stripes, in `sabpoles.md`),
  eyes should be able to evolve the ability to detect them, and to perceive several colours on one
  creature.

## Mutation and reproduction

- **Principle: the more there is, the likelier some of it is lost**, so that creatures with bigger brains and more eyes
  are likelier to lose some of them.
- **Principle: complexity stays if it pays off, not for its own sake.**
- **Blank wires.** That new organs and neurons come with several random connections at zero that learning can make use of, and that those it doesn't are likelier to be lost, is Stuart's. So is that one is only passed on if it's learned more than chance would, going by squared distances. How many, how plastic they are, how far past chance that has to be, that they don't drift until then, and how much
  likelier they are to be lost are Claude's.
- **Neurons on blank wires.** That they form on those only rarely, and that blank wires should be lost fast enough that more receptors alone don't make for ever more wires, are Stuart's. The numbers for both are Claude's.
- **Structural mutation odds.** It's easy for a mutation to add connections, or remove connections
  with very low weight, but not easy to add a neuron or to split one. Built that way, but the actual
  chances are guesses. That neurons and connections should both be much likelier in a brain that barely has any is Stuart's. How much, and how quickly
  that wears off, are Claude's.

## Learning and inheritance

A bigger question than the rest, for a thread of its own: how learning works, and how that and the structure of brains are inherited.

**What's known about it as it is now:**

- **It's no better than chance in real worlds.** In every trial so far, up to four hours, 4 to 5% of connections were pushed at least twice as far as chance would, which is what luck alone gives. That was so both before and since nudges were held before being judged.
- **It isn't passed on in any way that shows.** From before that, the same connection in different sabpoles was as likely to have been learned one way as the other: 0.1% of how much what they'd learned varied was shared by everybody with it, over 5,765 connections.
- **It does work when a connection really matters.** With a brain where one connection decides how good things feel, and a lot of others that don't, that one was learned past chance in all of 100 brains when it took effect anything from half a second to 2.5 seconds later, and in 90 straight away. From 3 seconds on, none of it was learned.
- **Something learned so well that nothing's left to feel can miss out.** Where feelings were capped, all 100 learned it the right way, but only 7 to 27 got past chance by enough, most likely because there was nothing more to learn from.
- **Why it doesn't in real worlds isn't known.**

**What was wrong**, in the world in `ecosystem-stability.md` at 1:40, while satisfaction still evolved:

- **They were blissed out.** 88% had a satisfaction over 0.9, and it was typically only 0.01 to 0.02 from usual, which is all there was to learn from.
  About 16 connections went to `sat`, adding up to about 2.6, so mating would have moved it by about 0.01, where in a founder it's about 0.76.
- **Trying things out did little**, with `mov`, `dad` and `eat` mostly near their limits, where a nudge to a weight hardly changes them.
- **Hardly any was passed on.** Learning moved each weight about 0.04, and half of that is inherited, where mutation moves them by 0.05.
- **Brains grew by crossing more than by mutation**, since a child was made about as complex as its more complex parent, which isn't so any more.

Satisfaction is the same for all of them now, and the code for evolving it is gone, since it wasn't working well and would need a redesign to be any use. Stuart does want it to evolve in the end.

**What went with satisfaction evolving.** How it worked is in commit `46d8f64`, in `Brain`, `Sabpole`, `Outputs`, `BrainBlueprint` and the founders' genome files:

- an effector for it, which is what learning goes by;
- **diminishing returns.** The cheapest thing for a creature to learn is to make itself satisfied whatever's happening ("wireheading"). So satisfaction in the same direction as its
  recent average is reduced in proportion to that average, and in the opposite direction it isn't. Being blissed out takes away the effect of pleasure, without making every change punishing;
- **a gene for how much learning goes by satisfaction itself**, with those diminishing returns, rather than by how much better or worse than usual it is, which is all it goes by now. Founders
  had it at 0, and it changed very slowly, so that satisfaction might have evolved into something worth going by before it got far.

**Claude's suggestions**, which Stuart thinks might be promising but might have downsides too, so none of them is decided:

- comparing satisfaction with usual before it's squashed by the `tanh`, so that anything constant cancels out;
- trying out nudges to neurons rather than to weights;
- changing how much of what's learned is passed on, compared with mutation.

## Open decisions

An arbitrary choice is fine for any of these to get something working: see "Open decisions" in
`sabpoles.md`.

**Provisional choices.** These are built the way described, but only to get something working. Claude
proposed them, and Stuart agreed to them on that basis, so each is still open.

- What sets a child's plasticity. For now it's the midpoint of its parents' plus a little mutation.
  Still to work out is how the distance between birth and learned values should come into it. Random
  noise moves weights away from their birth values too, not only learning, and further the more plastic
  they are and the older the parent is.
- How learning works, in numbers: how big nudges are and how often they come, a tenth of each staying regardless, and a strength of 5. That each stays for a second or two before it's judged, and then fades by how things feel over the next, past zero if they feel bad, is Stuart's. That random drift should be much less and learning stronger for the same cost, that nudges should
  fade and credit go further back than one step, and that a gene should go very slowly from better or worse than usual towards satisfaction itself,
  is Stuart's.
- What a newly evolved eye is like, other than the split between rods and the two kinds of cone, which is
  Stuart's: its field of view, range and strength, and how near is near.
- What weights a newly formed neuron's connections get. For now 1 in, and the replaced connection's
  weight out.
- How fertility should go by distance. Distance itself is still to be worked out: see `mutations.md`.
- How the mutability gene works: 1, which is as high as it goes and where every founder starts, being what the rules say, 0.1 being the lowest, using the midpoint of the
  parents', and not applying to itself. That there should be one, and that minimal founders should have it at maximum, is Stuart's.
- How much less energy distant children get, and that all of what's lost goes into the ground under the mother.
- What the newer receptors read, and how long they take to fade.
- How strong each feeling is, what counts as starving, and that they add up. What feels good and bad, and roughly how much, is Stuart's.
- How fins and tails come and go. Stuart's point is that going from none to some should be a larger
  leap, so that not everyone ends up with them. The chances of gaining and losing one and the smallest sizes
  are provisional.
- How the operators work: a multiplying neuron multiplying what it formed after by one plus everything else, one that
  goes by change comparing with a recent average and forming beside a connection rather than replacing it,
  and how often each forms.
- How much likelier a new eye is at the front.
- How smells work in numbers: how far they reach, how much an unwilling sabpole smells, that they fade evenly and how several add up, that a good match means a likely fertile one, what each sense costs, and how often they come and go. That there are three that have to
  evolve, each with a strength and a direction, and that better matches and willinger sabpoles smell stronger and from further away, is Stuart's. So is that they reach less far than they did, and eyes further, so that eyes are worth having as well. So is that nothing comes wired up any more.
- That eyes and smells give directions by the way the sabpole is facing.

Still to decide:

- Whether splits can be defined some other way, so that highest and lowest neurons don't need a special case. A split leaves behaviour as it was by having
  each half pass on half as much, so the highest or lowest of the halves on their own isn't what it was of the whole. For now they add up
  what comes from halves of the same thing before choosing. Stuart doesn't love that, and `mutations.md` might settle it.
