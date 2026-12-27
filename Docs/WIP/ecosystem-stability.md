# Ecosystem stability

Read `sabpoles.md` and `Docs/how-it-works.md` first, if you haven't already.

**"What happens" and "Why" are from before pregnancies waited for food**, which is meant to stop
so many births killing the mother, and are about `gentle` worlds, from when that was the default.

Worlds boom and then crash, and evolution doesn't survive the crash. This is what's known about why, and what might be
done about it.

## A world that nearly lasted

Seed 696339334, saved as `sabpoles-696339334-1616383.sabpoles`. Its settings are the ones `lively` was based on before plants blocked
currents and held more energy, and eyes, stopping and learning all still worked the old way. For over an hour it did what
Stuart hopes for: a population neither growing out of control nor dying off, births and deaths in balance, and
generations in a bell curve round a median that rose steadily. Then it kept falling. Times are simulated, and read off its graphs:

| Time | Sabpoles | |
|---|---|---|
| 0:26 | 1064 | Its peak |
| 0:30-0:45 | about 800 | Holding steady |
| 0:55-1:07 | 400-500 | Holding steady again |
| 1:11-1:18 | about 200 | Looked as if it might settle here too |
| 1:26 | under 80 | Founders start coming again |
| 1:43 | about 70 | Founders and their children outnumber the evolved line, which is past generation 140 |
| 1:48 | 71 | Saved, with 9 left of the evolved line, which then died out |

In the hour or two after that it mostly stayed at founding levels, with a few short booms nowhere near as big.

## Lately, in `lively`

- **How soon a world takes off depends mostly on the seed.** Founders stopped coming at 80 sabpoles (now 100), and most worlds sat there for some minutes,
  since there were only about 15 conceptions in the first five.
- **Founders have to meet.** They can't swim, so they only do by drifting. With plants blocking currents at 2.5 there were virtually no
  births, so it's at 1.5, where worlds still had anything from 5 to 72 births in their first 7 minutes.
- **Pregnancies waiting for food didn't stop childbirth killing mothers.** It was 131 of 168 deaths in the first 13 minutes of one world, before learning
  changed.
- **Since learning changed, Stuart has seen worlds die out sooner, mostly of hunger.** Founders eating a quarter faster
  and plants holding a quarter more energy didn't help, maybe because eating faster has costs of its own. So instead `EnergyMultiplier` makes everything
  cheaper, learning costs half what it did, and plants sprout and grow faster. Whether the new learning is behind the hunger isn't known.

## What happens

- **A new world booms, then crashes.** It grows to several hundred sabpoles in its first 20 to 40 minutes, then sinks to
  about 80 within the hour and stays there.
- **Founders hold it at 80**, which is where they stop arriving. Food is plentiful there, so there's little pressure to
  evolve, and a steady trickle of founders keeps bringing the starting genes back in.
- **Evolved lines die out in the crash.** One line got to where most of it had both fins and a tail, and had several
  hundred sabpoles, but every run carried on from it lost the line within about an hour. What replaces it is founders and
  their children. In worlds that start fresh, eyes spread, but fins and tails come and go without building up.

## Why

**Pregnancy and birth cause most deaths**, on both sides:

| | Fresh worlds | An evolved line |
|---|---|---|
| Births that kill the mother | 59-72% | 42-54% |
| Deaths that are in childbirth | 42-72% | 41-56% |
| Deaths that are within a second of being born, mostly nearly empty | 15-22% | 13-22% |

Mothers are about 80% full when they give birth, but it usually takes more than that. So the child gets whatever is left,
the mother dies, and if there's hardly anything left so does the child.

**So more births don't help.** Each one adds little more than it takes away, and through a crash births stay high while
deaths keep pace with them.

What it isn't, though each looks likely at first:

- **Hunger.** Sabpoles average 65-95% full, even in a crash. The biggest booms do thin the plants out, but smaller ones
  crash just the same.
- **Infertility.** It stays at 12-20% however complex they get, now that genetic distance is an average.
- **Too many founders for too long.** With founders and drops both gone by 40 sabpoles rather than 80 and 120, worlds
  settle at 40 instead, and some have so little food that they hardly breed.

## What's already there to help

How each works is in `Docs/how-it-works.md`:

- founders and nourishment fade out and back in with the population;
- pregnant mothers can hold more energy, and `gentle` founders are likelier to conceive on food;
- the chance of trying to mate goes by energy, failed tries are cheap, and trying pushes the two apart;
- hungry sabpoles grow more slowly;
- pregnancies wait for the mother to have enough energy to survive the birth, though not for ever;
- genetic distance is an average, so evolving doesn't make a population infertile;
- plants slow the current where they grow, so sabpoles aren't swept off food as easily.

## Holding it in range by force

Stuart wants to be able to tip the scales, as an interim measure rather than a long-term solution, so that it's possible to watch what kind of stable population
a world settles into without first finding settings that settle. That's `BalancingStrength`: see "Balancing the population" in `Docs/how-it-works.md`. That it works through how plentiful energy is, and goes
by a smoothed trend as well as how many there are, is Stuart's. Projecting the trend, leaving founders out of it, the way it scales, and all the numbers but the
200 to 400 and `lively`'s strength of 2 are Claude's. So is the slower push that builds up, which Stuart picked over one that gets steeper further out of range, and its not building up
while founders are coming.

## What might come next

- **Searching for settings that work**, over many worlds and unattended, with `Utils/Search-GoodSettings.ps1`: see "Searching for good settings" in
  `Docs/how-it-works.md`.
- **Litters**, so that a birth that kills the mother can still leave more behind than it took. Claude suggested it, and
  Stuart hasn't said what he thinks.

Whatever changes, Stuart wants a baby nearly as big as its mother to be able to kill her, so that there's pressure for a
difference between size at birth and adult size. That pressure works, but slowly: size at birth falls over dozens of
generations, and founders bring it back up.

## Also open

- **Whether aging is too weak.** Stuart finds it surprising how few sabpoles die of old age, and wonders whether that helps cause the booms. In three
  unchanged `lively` worlds stopped while they were booming, old age was at most 14% of deaths, and giving birth over 60%.
- **Big populations wear out the ground.** Eating gives back only part of a plant's nourishment, so in a long boom there's
  less and less fertile ground until the population falls far enough for drops to start again.
- **What should put pressure on sabpoles** in a world that's stable and has plenty of food.
