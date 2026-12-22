# Performance

Why big populations run slowly on screen. What's already done to draw less is in
`Docs/how-it-works.md` (see "Drawing less").

## What's known

- **It's the drawing, not the simulation.** Seed 1298396842 dropped to 20 ticks a second with the UI
  up in server mode, where 250 is keeping up. The probe ran the same seed about 17 times faster than
  real time at its busiest, with 70-79 sabpoles and about 2,500 plants.
- **It gets slow at around 60 sabpoles**, even without much zooming or dragging.
- **Zooming out, or a lot of quick dragging, has set off a massive slowdown** too. Not known: whether
  it recovers after zooming back in and stopping.
- **In server mode, what costs is what changes.** Every attribute that comes out different from last
  time is sent to the browser, so a number that changes invisibly costs as much as one that shows.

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
