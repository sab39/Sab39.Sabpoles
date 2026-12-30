# Performance

Read `sabpoles.md` and `Docs/how-it-works.md` first, if you haven't already.

Why big populations run slowly on screen, and ideas for running them faster. What's already done to draw less is in
`Docs/how-it-works.md` (see "Drawing less").

## The simulation has to get faster first

Stuart wants it optimized before tuning goes on (`ecosystem-stability.md`). Evolution has been refactored since the simulation's speed was last measured, and he expects it to perform very differently now,
so the numbers under "What's known" may not hold any more.

What there is since then is from tuning trials, not profiling, with up to 21 worlds running at once in a process each. A simulated minute took about 10 seconds with 200 sabpoles, and 45 to 58 with around 500 or more. So each sabpole costs more
in a bigger, further evolved population.

What we'd like to know:

- where the time in a tick goes;
- how much of what a sabpole costs is from crowding, and how much from what's evolved in its brain and body;
- how much currents and eddies cost;
- how fast one world runs by itself.

## What's known
- **It was the drawing, not the simulation**, before evolution was refactored. With 112 sabpoles and about 2,600 plants, a debug build
  needs about a quarter of real time for its ticks, and a release build about a tenth. With four times as
  many the simulation counts for more: the probe, a release build, needs over a quarter of real time for
  400-460 sabpoles and about half for 880.
- **The simulation waits for the drawing.** Ticks only run when the browser asks for a frame, on the same
  thread as everything that's drawn. In server mode that thread is the page's own on the server, and asking
  is a message from the browser.
- **The simulation can keep up at a low frame rate**, since a frame runs as many ticks as it was worth.
  So drawing that takes too long should look choppy rather than run slowly.
- **Something makes it stall** at about 110 sabpoles, and after zooming out or a lot of quick dragging.
  From how the clock behaves, that takes several very late frames in a row, not just one.
- **In server mode, what costs is what changes.** Every attribute that comes out different from last
  time is sent to the browser, so a number that changes invisibly costs as much as one that shows.

- **Worlds in the same process hold each other up.** One with about 400 sabpoles ran at 4.3 times real time alone. With 24 at once, each ran at
  0.7 times in one process, and 2.3 times in a process each. Each allocates about half a gigabyte a second.

## Bigger populations

Stuart might want the simulation itself made faster, so that it can handle bigger populations. That's apart from drawing, and matters
to searching for good settings too.

## Open questions

- **What makes it stall.**

Nobody has measured which of the rest matter. They come from reading the code:

- **Redraws per sabpole.** A sabpole announces a change separately for position, velocity, rotation,
  turning speed, energy and size, every tick, and each asks for a redraw. There are about four ticks
  to a frame, so that's many requests for each frame anyone sees. How many turn into real redraws,
  in server mode and in WebAssembly, isn't known.
- **Zoomed right out**, there are about 5,400 squares, each a component, and every plant is a component
  too. Nothing is off screen, so nothing is skipped.
- **Moving the camera** re-renders the ground view, which goes through every visible square, for every
  pointer move. In server mode each pointer move is a message to the server, and each wheel step also
  asks the browser for the view's size and waits for the answer. Whether these queue up behind slow
  redraws isn't known.
- **The fertility tint** redraws every visible spot about twice a second. A spot appearing or going
  shifts every one after it in the list, so all of those are sent again.
- **The generation column** goes through every living sabpole every frame, wherever the camera is.
- **Brains are laid out afresh on every redraw**, though where the points go never changes during a
  life.

## Ideas for running things at the same time

Nothing here is decided or measured, and what takes the time in a tick hasn't been profiled. Server mode and
the probe are ordinary .NET, so they can use every core. WebAssembly normally has only one thread.

- **Drawing apart from the simulation.** Stuart thinks this is a good idea. A slow redraw would make the
  picture choppier rather than hold the simulation up. What's drawn has to be a steady snapshot, never a tick
  half done, and the simulation needs something other than browser frames to drive it.
- **Splitting by job** (Stuart's idea): separate threads for thinking, moving, bumping and mating, living and
  eating, and plants. Each needs the one before it to have finished within a tick, so it only helps for a job
  whose results can wait:
  - thinking happens 20 times a second out of 250 ticks, so what a brain decides could take effect some ticks
    after it looked, like a reaction time;
  - plants and nourishment step 10 times a second, but sabpoles eat plants and nourish the ground in between.
- **Splitting by sabpole.** Thinking and moving suit this best, since each sabpole mostly changes only
  itself. Bumping, eating and the ground are shared.

Whatever is split, the same seed has to go on giving the same run, however many threads there are. In the way
of that:

- **Every random number comes from one sequence**, and learning takes one for nearly every connection each
  time a brain steps, so what each gets depends on the order things happen in.
- **Sabpoles think and move one after another**, so each sees where the ones before it have already moved to.
- **Anything that finishes late** has to take effect a fixed number of ticks later, not whenever it's ready.
