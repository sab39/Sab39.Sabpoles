# Someday: evolving from plants into creatures

Read `sabpoles.md` and `Docs/how-it-works.md` first, if you haven't already.

Stuart's idea, recorded for the future and not planned for any time soon: organisms start out
plant-like and evolve into creatures, so that photosynthesis, herbivore and carnivore become a
spectrum rather than separate kinds.

The minimal founders in `founders-and-world.md` are related but don't replace this: they're still herbivores rather than
photosynthesizing, and plants stay outside the evolutionary system. That's partly for performance,
since simulating every plant as an organism would be completely prohibitive while the browser still
struggles with a hundred or so sabpoles.

- **Starting state.** A photosynthesis gene generates a small amount of energy from ambient
  sunlight, more efficiently the closer the hue is to green. No movement beyond drifting with
  currents in the water. Willingness to mother and to father both at max.
- **Mating at a distance.** Father-side mating can trigger without any touch once value and energy
  are high enough, releasing gametes that float in the currents. Mother-side mating can trigger by
  being touched by a gamete.
- **Seeds and eggs.** Giving birth becomes possible earlier than the child is viable, so the "child"
  is born as a seed or egg.
- **Movement evolves.** Fins for movement and a tail for turning are possible evolutions rather than
  the starting state.
