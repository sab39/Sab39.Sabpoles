# Performance

Read `sabpoles.md` and `Docs/how-it-works.md` first, if you haven't already.

Why big populations run slowly on screen, and ideas for running them faster. What's already done to draw less is in
`Docs/how-it-works.md` (see "Drawing less").

## Where a tick's time goes

One world by itself, a release build, without drawing. With about 270 sabpoles it runs at 20 times real time, and with about 1,200 at 4 times. How a tick's time is shared out:

| | 270 sabpoles | 1,200 sabpoles |
|---|---|---|
| How the water's moving where each sabpole is, mostly eddies | 20% | 21% |
| The rest of moving | 8% | 14% |
| Between ticks, which should be `PopulationHistory` taking stock once a simulated second | 11% | 10% |
| Learning | 10% | 10% |
| Eyes | 5% | 9% |
| Energy costs | 3% | 8% |
| Bumping into each other | 4% | 5% |
| Plants growing and withering | 9% | 1% |

- **Eyes cost a lot for the few that have them:** one roughly doubled what a sabpole cost before looking was made about twice as fast, and only one in seven or so has any.
- **Learning goes through every connection**, so it costs more as brains grow.
- **Many worlds at once slow each other down**, even in a process each, so trials run several times slower than this.
- **Measuring it:** short runs overstate whatever happens rarely, since .NET hasn't optimized it yet, so let a world run for a minute or so first. And .NET's sampling profiler gets the shares wrong, because it can only
  sample at certain points. Timing each phase with a stopwatch works.

## What's known
- **It was the drawing, not the simulation**, that made big populations slow on screen, when that was last looked into. That was before evolution was refactored.- **The simulation waits for the drawing.** Ticks only run when the browser asks for a frame, on the same
  thread as everything that's drawn. In server mode that thread is the page's own on the server, and asking
  is a message from the browser.
- **The simulation can keep up at a low frame rate**, since a frame runs as many ticks as it was worth.
  So drawing that takes too long should look choppy rather than run slowly.
- **Something makes it stall** at about 110 sabpoles, and after zooming out or a lot of quick dragging.
  From how the clock behaves, that takes several very late frames in a row, not just one.
- **In server mode, what costs is what changes.** Every attribute that comes out different from last
  time is sent to the browser, so a number that changes invisibly costs as much as one that shows.
- **Worlds in the same process hold each other up**, mostly over memory. With 24 at once, each ran three times slower in one process than in a process each, when each allocated about half a gigabyte a
  second. Now it's about 0.2.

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

## Separate clocks

Living (paying running costs, growing and eating) happens just before each brain step: see "Living" in `Docs/how-it-works.md`. Stuart is semi-inclined to have brains step on a faster clock than that,
and maybe sensing too. Nothing is decided.

What would have to change for that: how hard it swims, turns and holds still is added up every tick, but how willing it is to eat, father and mother is only read when it pays and eats. With a brain that
steps in between, well-timed pulses of those could be free.

## Ideas for running things at the same time

Nothing here is decided or measured. Server mode and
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
