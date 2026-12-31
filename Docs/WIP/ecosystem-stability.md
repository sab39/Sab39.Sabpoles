# Ecosystem stability

Read `sabpoles.md` and `Docs/how-it-works.md` first, if you haven't already. The tools and trial worlds are in `ecosystem-stability.local.md`.

**Start with "Next" and "Where it's got to".** From "Tried before trunks" on, everything is older: from before trunks, crowds calming eddies, cheap small fins and blank wires, and from "Holding it steady by force" on, mostly from when balancing changed what everything cost. "What happens" and "Why" are from
before pregnancies waited for food, and are about `gentle` worlds.

## Next

All of these are Stuart's, and the first is to be done first.

1. **Two senses of smell.** One goes by how willing to father another sabpole is at the time, and the other by how willing to mother. Each is still there, but weak, when that's zero. Both go by genetic distance too.
   - Not settled: whether each says which way the smell is, as the one for nourishment does, or how strong it is, or both; how it falls off with distance, and how far it reaches; whether being more different makes it stronger or weaker; and how several sabpoles add up.
   - It bears on small groups, which have too few children: see "Clusters". Claude's worry is that it could also draw separate clusters together.
   - Working out how genetically different two sabpoles are is slow. For now it's only done when two bump into each other and one might mother, for a child and its mother, and for the dashboard, among 30 sabpoles at a time.
   - The more receptors there are, the less likely a blank wire is to come from any one of them.
2. **Whether fins and tails still need to come wired up** to scent and food, or whether blank wires are enough by themselves. Fins come with a connection from touching plants to thrust, and a tail with that, and with a neuron that steers by nourishment and energy.
   - That neuron counts as one of the three that the goals ask for, so sabpoles with tails would have one fewer without it.
   - New fins and tails without that wiring would do nothing until something's learned.
3. **Fertility falling off harder with genetic distance**, so that clusters that have grown apart are likelier to become species, and stay distinct even if they come to live in the same place.
   - The chance of being infertile goes up evenly with distance, to certain at the mother's `FertileDistance`. That's a gene, which founders have at 0.77. Its median was still 0.68 to 0.80 in seven saves from one to four hours in.
   - Two sabpoles in the same world were 0.30 to 0.54 apart on average after three or four hours, so most pairs can still breed. There was only ever one genetic group.
   - Being different already does two other things: it puts them off mothering (`DistantMotheringReluctance`), and children are born weaker the more different they are from their mother (`DistantChildWeakness`).

## Where it's got to

### What it's for

All of this is Stuart's:

- **Species are what it's all for.** So a world should end up with at least two species, or at least two separate clusters, which gives different species a chance to evolve, or both.
- **After a couple of hours, more than half of its sabpoles should have fins, a tail and three or more hidden neurons.** If those don't turn out to be an advantage, it's the world that has to be adjusted until they are. Eyes would be a strong bonus, but
  it's fine if they turn out not to be any use in this world.
- **The population shouldn't boom and crash.** Settling a little way outside balancing's range is fine.
- **Dying plants, and living and dying sabpoles, should give back ever so slightly less nourishment than keeps plants going**, with drops making up the rest: big, strong and often while plants are scarce, and small, weak and seldom but never stopping
  while they're common. That's so that there are several isolated populations rather than one in a single thicket. It's fine for plants to keep themselves going
  in a world without sabpoles, as long as they level off rather than spreading without limit. **A cluster of plants with trunks and sabpoles living in it should keep itself going**, but not one without sabpoles.
- **The defaults should go by whatever the evidence favours**, and change as more is found out. Best guesses go into them straight away, and again each time they're refined, so that any world Stuart runs has the benefit of everything found out so far.

### What worlds do now

**Most sabpoles end up with fins, a tail and three neurons**, which is one of the goals. In six worlds for four hours, just before nourishment was capped, 63 to 93% had all three by the end, at least 68% had fins, and 79% had a tail.

- **They usually take off between two and three hours in**, at about generation 70 to 80, but it was anywhere from under one hour to nearly four in those six. Tails mostly spread first. With nourishment capped, over half had fins after 2:10, 2:26 and 2:49 in three worlds, and only 12% after three hours in the fourth.
- **They don't boom or crash**, with balancing at 0.4. Populations go up and down between about 200 and 600.
- **Eyes are on 7 to 20%**, and don't go with having more children. Most of what they're connected to is willingness to eat, father or mother.
- **There are only one or two clusters by the third or fourth hour**, and never two species. That's the goal that's furthest off.

**What got fins and tails there:**

- **Blank wires.** In the same six worlds without them, 0 to 89% had fins, a tail and three neurons after four hours, and over half in only three.
- **Crowds calming eddies.** In trials of an hour, those with fins had more children than those without in none of four worlds with no calming, two with eddies halving every 10 sabpoles for each 1,000 square units, and four at every 4, which is the default. At 2, three worlds in four never got
  past the number that founders keep them at, though those had stronger fins as well.
- **Less food, and balancing hardly doing anything.** Balancing at a strength of 2 made each bite worth a tenth as much or less, so sabpoles starved among plenty of plants, and up to 61% of births killed the mother. At 0.4, with energy worth half as much to start with, it's about 40%.
- **Small fins and tails costing next to nothing**, and using them gently costing little. That hasn't been tested by itself.

**With balancing off altogether**, worlds boomed past 1,000 or sank to the 150 to 170 that founders keep them at. One of 16 with energy at 0.25 or less was between those when it was stopped, at an hour.

**Fins that push twice as hard** (`MaxSwimAcceleration` of 60) didn't help, with or without more food or calmer eddies.

**Comparing how many children those with and without something have had can mislead**, since relatives share both that and their luck. Whether it spreads is a better test.

### Clusters

From following every cluster from minute to minute, in 16 worlds for three hours, four with each of the amounts of nourishment below:

- **They merge.** Of 224 that ever got to 30 sabpoles, 152 merged into another, 50 emptied and 22 were still there. Half of those that emptied did it within five minutes of their peak, with most of their sabpoles counted in another cluster after that. Thickets join up and break apart all the time, so there
  are still 18 to 29 separate ones after four hours, with hardly anybody in all but one or two.
- **Small groups don't have enough children, but they aren't short of food.** They have more plants each, and die no faster:

  | Sabpoles in it | Born, per 100 a minute | Died, per 100 a minute | Plant area each | How full |
  |---|---|---|---|---|
  | 3 to 9 | 2.0 | 9.9 | 21.6 | 46% |
  | 10 to 29 | 8.7 | 10.4 | 10.4 | 58% |
  | 30 to 59 | 10.7 | 10.8 | 6.4 | 62% |
  | 60 to 119 | 10.1 | 9.8 | 5.3 | 65% |
  | 120 to 249 | 11.2 | 10.8 | 4.9 | 64% |
  | 250 or more | 13.5 | 12.7 | 4.3 | 60% |

  That's as it would be if they seldom met, but that hasn't been measured. The least full are mostly newly swept in.
- **Sabpoles leaving more nourishment by living seems to help small groups all the same.** Births less deaths, per 100 a minute:

  | By living, for its area | Cap | By dying, for its area | Cap | 10 to 29 sabpoles | 30 to 59 |
  |---|---|---|---|---|---|
  | 0.001 | none | 2 | none | -3.5 | -1.6 |
  | 0.004 | 0.02 | 3 | 10 | -1.5 | -0.4 |
  | 0.01 | 0.03 | 2 | 6 | -0.4 | 0.6 |
  | 0.008 | 0.03 | 4 | 14 | -2.2 | 0.4 |

  Leaving more by dying doesn't look as if it does. Each of those is from only two to five hours of groups that size, all told. There were two or more clusters for 49 to 53% of the third hour with any of the caps, and 32% without, but that's mostly down to one or two worlds in each.

### Nourishment and plants

- **It takes very little for plants to keep themselves going** if growing costs them nothing. Seedlings pay to grow, and growing back onto a trunk costs half as much, whether or not there's enough to pay it.
- **Plants with trunks have to give a little back when they die.** When they gave back nothing, Stuart saw clusters die off without leaving enough for trunks to grow back. At 0.1, which is the default, plants without sabpoles level off with drops, and die out without them.
- **Drops hardly matter in a crowded world.** They're at their least by then, and brought about 2 units a second when deaths brought 12 to 27.

### Whose is what

**Stuart's:** trunks, plants growing back onto them quickly and cheaply, crowds calming eddies, small fins and tails being cheap with costs that rise faster, turning being how hard to push, eyes going by how big things look, blank wires, and capping what each square gets from sabpoles.

**Claude's:** how each of those is worked out, and all their defaults. That includes going by how crowded it is where an eddy begins, trunks keeping other plants off their ground and giving everything back at once when they die, and capping nourishment over about ten seconds for living and five minutes for dying.

### Tried before trunks

**How much dying sabpoles give back, and how quickly drops tail off** (`DeathNourishmentPerArea` and `DropHalvingPlantCover`). Four worlds each for an hour, by their averages over the last 15 minutes:

| Deaths | Drops halve at | Sabpoles | Clusters | Worlds with two or more |
|---|---|---|---|---|
| 3.25 | 0.0015 | 302 to 483 | 1.0 to 1.9 | 0 |
| 3.25 | 0.002 | 176 to 489 | 1.1 to 2.3 | 2 |
| 3.25 | 0.003 | 465 to 498 | 1.2 to 3.1 | 3 |
| 3.5 | 0.0015 | 465 to 495 | 1.0 to 1.3 | 0 |
| 3.5 | 0.002 | 438 to 487 | 1.3 to 1.9 | 0 |
| 3.5 | 0.003 | 464 to 504 | 1.3 to 2.5 | 2 |

- **0.003 is still the default.** In 18 more worlds with that and 3.25, 7 had two or more clusters after an hour.
- **At 0.0005, five of six worlds stayed at about 150 sabpoles and founders.**
- **An hour isn't long enough to judge by**, since that's before clusters merge and populations slide.

**How much likelier neurons are in small brains** (`FirstNeuronBoost`). Four worlds each for four hours, averaged over the last 15 minutes of each:

| Boost | Sabpoles, by the hour | Median neurons, by the hour | Fins / tail / eyes at four hours |
|---|---|---|---|
| 1 | 450, 359, 269, 302 | 0, 0.3, 0.8, 1 | 17% / 27% / 13% |
| 10 | 455, 310, 277, 251 | 0.5, 2, 3.2, 4.2 | 9% / 14% / 11% |
| 20 | 452, 270, 237, 229 | 1.1, 3, 4.1, 5.2 | 7% / 14% / 14% |
| 40 | 441, 240, 219, 212 | 2.3, 4.1, 4.6, 5.2 | 7% / 17% / 9% |

- **The default is 10.** Populations slide without any boost, but a bigger one makes that sooner and deeper.
- **The one at 1 is from before water was worked out less often**, which made little difference to the others.

What's Claude's: how drops go by plant cover and a tenth being the least, what counts as a cluster, and the exact defaults.

## Holding it steady by force

`BalancingStrength` tips the scales by making energy scarcer or more plentiful: see "Balancing the population" in `Docs/how-it-works.md`.

**Stuart hopes it can eventually be turned off by default, but not any time soon.** Keeping it makes it much easier to play with the mechanics, and get
every feature working as he wants, without constantly fighting the numbers to get a world that lasts.

**Sparse worlds stop meeting.** In five worlds, sabpoles bumped into each other 39 times each every ten minutes on average with 200 to 300 of them, 6 times with 150 to 200, and less than once with under 110.
A bump is likelier to lead to a child in a sparse world, but there are too few of them. One that fell to about 95 stayed there, with energy ten times as plentiful as usual. How closely they cluster seems to matter
as well as how many there are.

**Holding a population down makes it eat more**, since scarcer energy made everything cost more. One world with about 670 sabpoles and energy at a quarter of usual ate nearly every plant within half an hour, and crashed.

**What a world held steady turns into.** With the range from 200, and the slower push only ever easing off as slowly as it builds up: seed 316428088, with `lively`'s settings unchanged, saved at 1:40. After half an hour at founding levels it took off,
peaked at about 650, and then came down slowly:

| Time | Sabpoles | Energy, of usual (built up) | Generation | Neurons | Connections | Fins / tail / eyes |
|---|---|---|---|---|---|---|
| 0:32 | 223 | 1.38 (1.38) | 5 | 3 | 16 | 7% / 4% / 39% |
| 0:43 | 603 | 0.31 (1.07) | 23 | 7 | 31 | 67% / 68% / 83% |
| 0:54 | 652 | 0.31 (0.85) | 43 | 8 | 49 | 94% / 94% / 97% |
| 1:12 | 536 | 0.41 (0.66) | 69 | 11 | 98 | 95% / 97% / 100% |
| 1:40 | 456 | 0.46 (0.56) | 104 | 15 | 200 | 97% / 98% / 100% |

- **The median generation rose in a straight line**, at about 80 an hour, as Stuart hopes for.
- **They evolved bigger bodies as well as fins, tails and eyes:** adult radius went from 1.0 to 1.6, and most have two or three eyes.
- **It hadn't finished settling.** What had built up was still catching up with what the world needed, more slowly the nearer the population got to 400.
- **Lives are short.** Most live 3 or 4 minutes on average. Late on, 41% of deaths were from giving birth, 42% from hunger, 13% newborn and 4% old age.
- **Learning fades.** How far it moves each weight fell from 0.14 to 0.04 as brains grew, which is no further than they drift at random. Why is in
  "Learning and inheritance" in `brains.md`.
- **Connections grow faster and faster**, with no sign of stopping. They cost next to nothing in themselves then.

What's whose: that balancing works through how plentiful energy is, and goes by a smoothed trend as well as how many there are, is Stuart's, as are the range and it being much weaker now, at 0.4 rather than 2. The 0.4 itself is Claude's.
Projecting the trend, leaving founders out of it, the way it scales, and the rest of the numbers are Claude's. So is the slower push that builds up, which Stuart picked over one that
gets steeper further out of range, and its not building up while founders are coming. That it should build up slowly while it
agrees with the quick push, and ease off over five minutes when it doesn't, is Stuart's, as is the range starting at 250.
So is leaving a new world alone, and looking further ahead. That it's until the first boom, and that it's ten minutes, are Claude's.

## Tuning, now that there are eddies

**Worlds took off too fast and overshot** once there were eddies. Stuart's diagnosis: the currents and eddies are right, and other settings had been turned way up to make up for founders constantly being swept away
from their food. So eddies and founder arrivals stay as they are, and what gets tuned is to do with plants, nourishment and energy.

**What it's for:** mainly to get worlds to where balancing can keep them in range. It doesn't have to match how worlds used to grow.
**Evolution being faster is good**, since evolution is the goal of the whole thing.

**Plants feeding on what dies.** Stuart's idea: dying plants give back less nourishment, and dying sabpoles more, so that colonies might be both self-regulating and self-sustaining. If nobody dies there's no food, so more of them starve,
which makes more food, which the survivors can eat.

- **Plants used to keep themselves going.** At a `DyingNourishmentPerArea` of 1 they give back more than growing uses up, so they spread until there are nearly `PlantCap`, whatever else changes. In colonies
  whose middles were stripped bare, about 80% of the nourishment came from dying plants, and the ground was 80 to 90% fertile.
- **There's no middle by that setting alone.** At 0.75 or less, every plant died within about 20 minutes. At 0.85 and 0.9 it only took longer.
- **`DeathNourishmentPerArea` works like a dial**, with dying plants at 0.75. With balancing on, four worlds each: at 3, most fell back to 150 to 230 sabpoles after an hour, though one was growing past 490. At 5, all four levelled off at 560 to
  660 after half an hour, with 300 to 470 plants, and balancing near its limit.
- **It isn't enough by itself.** With balancing off, worlds passed 2,800 sabpoles, most of them within 15 minutes, and were still growing when they were stopped.
- **Lowering `EnergyMultiplier` cuts the overshoot**, by giving balancing less to undo. With deaths at 4, worlds peaked at about 610 at 1.5, 550 at 1 and 450 at 0.5. But the lower it is, the more likely a world is to run short of plants
  before it's established, and fall back to about 150 sabpoles and founders: one in four did at 1 and at 0.5.
- **With deaths at 5 and energy at 0.5**, all eight worlds peaked at 460 to 510 and were at about 470 after most of an hour, with balancing well within its limit by then. That's still above its range of 250 to 400.
- **Others near that**, four worlds each for most of an hour:

  | Deaths | Energy | Peak | Towards the end of the hour | Fell back to founders |
  |---|---|---|---|---|
  | 5 | 0.4 | 460 to 490 | 375 to 465 | none |
  | 5 | 0.3 | 400 to 425 | 305 to 380 | one |
  | 6 | 0.4 | 470 to 520 | 455 to 500 | none |
  | 6 | 0.3 | 445 to 460 | 420 to 455 | none |
- **Two of the defaults still come from those trials**, and are Claude's: 0.5 for `EnergyMultiplier`, and 0.75 for dying plants.

**What does little by itself:** slower plants and seedlings, less nourishment from what sabpoles do, or a third of the `PlantCap`. Each lowered the peak by less than a fifth. That was with balancing raising costs.

**Since balancing changes what eating gives rather than what things cost**, it has less grip: with what were the settings before this, worlds got to about 1,500 in 20 minutes with it at its limit all the way, compared with 640.

**Letting balancing go to a factor of 100 instead of 10** (`BalancingLimit`), which was Stuart's idea, made no difference with deaths at 4 or 5, since it hardly needed to go past 10. It did with the settings before this: they peaked at 840 to 900 instead of
1,400 or more. One of those then crashed, and energy went to 100 times as plentiful. The default is 50 now, which is Stuart's.

**What we'd like to know:**

- whether single colonies live off their own dead, or boom and starve at different times, which totals for the whole world would hide;
- why childbirth is the biggest cause of death, up to 97% of it in a world's first five minutes. It isn't balancing making birth dearer, since it doesn't any more;
- how fast generations go by once a population is in range, and that it isn't only from sabpoles dying young. They reach about 45 in the first hour with the defaults.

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

- **How soon a world takes off depends mostly on the seed.** Founders stopped coming at 80 sabpoles (now 175, so that there are enough of them to meet), and most worlds sat there for some minutes,
  since there were only about 15 conceptions in the first five.
- **Founders have to meet.** They can't swim, so they only do by drifting. When plants blocked all currents alike and there were no eddies, blocking of 2.5 left virtually no
  births, and at 1.5 worlds still had anything from 5 to 72 births in their first 7 minutes.
- **Pregnancies waiting for food didn't stop childbirth killing mothers.** It was 131 of 168 deaths in the first 13 minutes of one world, before learning
  changed.
- **Without balancing, there's hardly any middle.** In 640 variations on `lively`, and in `lively` itself, most worlds either never got to 200 sabpoles in 45 minutes or
  boomed past 1,500. Nothing stops a boom until there are 2,000 or more: of ten left to go on, only one had levelled off when they were stopped, having eaten nearly all its plants.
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

- founders fade out and back in with the population, and drops of nourishment do with how many plants there are;
- pregnant mothers can hold more energy, and `gentle` founders are likelier to conceive on food;
- the chance of trying to mate goes by energy, failed tries are cheap, and trying pushes the two apart;
- hungry sabpoles grow more slowly;
- pregnancies wait for the mother to have enough energy to survive the birth, though not for ever;
- genetic distance is an average, so evolving doesn't make a population infertile;
- plants block the currents that would sweep sabpoles off food, and eddies move them around among the plants instead.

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
  less and less fertile ground, until plants are scarce enough for bigger drops.
- **What should put pressure on sabpoles** in a world that's stable and has plenty of food.
