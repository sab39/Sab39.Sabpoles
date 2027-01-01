# Performance

Read `sabpoles.md` and `Docs/how-it-works.md` first, if you haven't already.

Why big populations run slowly on screen, and ideas for running them faster. What's already done to draw less is in
`Docs/how-it-works.md` (see "Drawing less").

## Where a tick's time goes

One world by itself, a release build, without drawing, with about 490 sabpoles, runs at 22 times real time. From Visual Studio's profiler, attached once it had warmed up. That's from before the water was worked out only when a sabpole lives, and plants stepped 5 times a second rather than 10, which made it about a fifth faster:

| | |
|---|---|
| Moving, the water where each sabpole is included, which is most of it | 23% |
| Eyes | 21% |
| Thinking apart from eyes, nearly half of it learning | 16% |
| Living: costs, growing, eating and carrying children | 10% |
| Bumping into each other | 9% |
| Plants, nourishment and founding | 7% |
| Working out the currents and eddies | 4% |
| Telling the UI's objects what's changed, whether or not anything's watching | 2% |
| `PopulationHistory` taking stock once a simulated second | 2% |

**With corpses, stomachs and claws**, an hour-old world with 430 sabpoles, 40 of them with eyes and about half with senses of smell, runs at 13 times real time by itself. Before fertility was remembered for each pair, its time went on:

| | |
|---|---|
| Smell, nearly all of it for mates | 21% |
| Eyes | 14% |
| Moving | 13% |
| Living | 12% |
| Learning | 10% |
| Bumping into each other | 7% |
| `PopulationHistory` | 2% |
| Corpses decaying and drifting | under 1% |

**An eight-hour-old world** with 535 sabpoles, averaging 10 neurons and 127 connections each, spent its time on these, before learning went through several connections at once and bodies remembered what organs they have. Together those made worlds 7 to 15% faster, the older the more, and allocate about a third as much:

| | |
|---|---|
| Learning, nearly all of it judging what's being tried out | 20% |
| Smell | 15% |
| Living | 11% |
| Eyes | 10% |
| Each step of the brain | 8% |
| Moving | 8% |
| Making children, mostly whether each organ gets each mutation | 7% |
| `PopulationHistory`, nearly two thirds of it how much each brain's learned | 4% |
| Bumping into each other | 3% |

- **Older worlds are slower mostly because of their brains.** That world took about 1.2 times as long for each sabpole as it did at three hours, when they averaged 6 neurons and 90 connections. In ones without much bigger brains, it hardly changes with age.
- **Smelling for mates goes through everyone in reach** every time the brain steps, once for fathers and mothers together (`NearbyMates`), since nearly everybody ends up with both senses. It typically finds about 15 others in 16 squares, half of them in range, and smells one. Smell was about 17% of the time in a three-hour-old world, and smelling for mates 10%, a quarter of that working out how different new pairs are. So it costs more the more sabpoles have those senses, and the further they reach.
- **Eyes cost a lot for the few that have them:** one roughly doubled what a sabpole cost before looking was made about twice as fast, and only one in seven or so has any.
- **Learning goes through every connection**, so it costs more as brains grow. With blank wires, sabpoles have about 48 connections each by the third hour, and take about twice as long each to simulate as in the first. Without, it's 20, and about one and a half times. It hasn't been profiled since, nor since nudges came four times a second rather than with every step of the brain.
- **Many worlds at once slow each other down**, even in a process each, so trials run several times slower than this.
- **Measuring it:** use Visual Studio's profiler, which works from the command line. `VSDiagnostics.exe start 1 /attach:PID /loadConfig:...\AgentConfigs\CpuUsageBase.json`, then `stop 1 /output:FILE.diagsession`, and `expandDiagSession FILE.diagsession` to unpack it. It's in `Team Tools\DiagnosticsHub\Collector` in
  Visual Studio's folder. The result opens in Visual Studio, or `expandDiagSession` gets an `.etl` file out of it, which the TraceEvent library can read. Let a world run for a while before attaching, since .NET hasn't optimized everything
  until then, and don't run other worlds at the same time.
  `dotnet-trace` would do as well, and doesn't need administrator rights either, but isn't installed. Stuart's fine with installing it.
- **Debug builds used to be about five times slower.** The three simulation projects are optimized even in debug builds now, which makes them as fast as release ones.
- **A change that's only for speed should leave worlds exactly the same.** Run the same seeds, and some evolved saves, before and after it, and compare every file in what they save.

## What's known

- **It was the drawing, not the simulation**, that made big populations slow on screen, when that was last looked into. That was before evolution was refactored.
- **The simulation waits for the drawing.** Ticks only run when the browser asks for a frame, on the same
  thread as everything that's drawn. In server mode that thread is the page's own on the server, and asking
  is a message from the browser.
- **The simulation can keep up at a low frame rate**, since a frame runs as many ticks as it was worth.
  So drawing that takes too long should look choppy rather than run slowly.
- **In server mode, what costs is what changes.** Every attribute that comes out different from last
  time is sent to the browser, so a number that changes invisibly costs as much as one that shows.
- **Worlds in the same process hold each other up**, mostly over memory. With 24 at once, each ran three times slower in one process than in a process each, when each allocated about half a gigabyte a
  second. Now it's about 0.2.

## Bigger populations

Stuart might want the simulation itself made faster, so that it can handle bigger populations. That's apart from drawing, and matters
to searching for good settings too.

## Open questions

Nobody has measured which of these matter. They come from reading the code:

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
  - plants and nourishment step 5 times a second, but sabpoles eat plants and nourish the ground in between.
- **Splitting by sabpole.** Thinking and moving suit this best, since each sabpole mostly changes only
  itself. Bumping, eating and the ground are shared.

Whatever is split, the same seed has to go on giving the same run, however many threads there are. In the way
of that:

- **Every random number comes from one sequence**, and learning takes one for each brain four times a second, to pick all its nudges from, so what each gets depends on the order things happen in.
- **Sabpoles think and move one after another**, so each sees where the ones before it have already moved to.
- **Anything that finishes late** has to take effect a fixed number of ticks later, not whenever it's ready.
