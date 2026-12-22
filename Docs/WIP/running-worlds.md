# Running and saving worlds

Stuart's ideas, not yet built, in no particular order within each group.

- **Saving a world.** Save its complete state, to pick up and resume from repeatably, which means
  saving the RNG's current state and not only the original seed. The save file is a zip in which each
  sabpole is its own pair of JSON files, one for its genome and one for its state, so sabpoles are
  easy to transplant. The browser UI can save a world, load one from an upload, and import a
  sabpole. A proposal for what's in the files is in `save-format.md`.
- **World parameters in the UI**, adjustable before starting and while running, including what a
  founder is.
- **Speed settings.** Fast, normal, slow and stop (the same as today's pause), plus "zoom": no
  rendering at all, only stats changing over time, with the simulation running as fast as the
  processor can.
- **Stats over time.** The stats "zoom" shows are there when running normally as well.
- **Inspecting a sabpole.** Select one to get a full view of its stats and its neural net.

