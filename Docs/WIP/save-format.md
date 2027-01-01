# Save format

Read `sabpoles.md` and `Docs/how-it-works.md` first, if you haven't already.

Saving a world is built, and so is loading one, by the code in `Sab39.Sabpoles.Engine/Saving`.

The format is a proposal sketched by Claude for Stuart. The zip of JSON files, with a genome and a
state file for each sabpole, is Stuart's design (`running-worlds.md`), as are plasticity (`brains.md`), each sabpole's place being in its state file, and random IDs. The
rest is open to change.

It's meant to hold everything the engine has now while leaving room for what's planned.

## Files

A saved world is a zip with the extension `.sabpoles`. Loading takes `.zip` too.

```
world.json
history.json
mutations.json
sabpoles/qhvtkzra.genome.json
sabpoles/qhvtkzra.state.json
```

- A sabpole's file name is its ID: 8 random lowercase letters, so that one dropped into another world
  is very unlikely to clash with any already there. Importing a copy of one that's still in the world
  does clash, so the copy needs a new ID.
- IDs are scrambled from the world's seed and how many sabpoles came into it before, so that
  repeating a run gives the same ones. They don't use up any of the world's random numbers.
- Dropping a pair of files in adds a sabpole, with nothing else to edit, as long as the world has all of its mutations: see "Mutations".
- Each file has its own `format` version, since a sabpole's files can be moved between worlds. Only the
  current one, 18, can be read, except that settings can still be read from 9. Stuart isn't worried about old saves, so changes needn't keep old files
  loading until he says otherwise.
- `history.json` is only for the dashboard. Without it, the history starts from when the world is loaded.
- `founder.genome.json` was what a founder is, in format 9. There's nothing in its place yet. It's only read for how big founders were, to convert old settings.

## Mutations

Shortened. Every mutation that any sabpole or unborn child in the world has is here once, and sabpoles refer to them by ID. That's Stuart's decision, since most are shared.

```json
{
  "format": 18,
  "mutations": [
    { "type": "Founder" },
    {
      "type": "GainConnection",
      "connection": { "target": "eat", "weight": 0.08 },
      "origin": { "id": "sqmjxycp", "sequence": 12, "hueShift": -4.1, "distance": 0.47, "organ": "food" }
    }
  ],
  "types": ["FormAddingNeuron", "GainConnection", "..."]
}
```

- `types` are the types of mutation that can happen in the world, by `Identifier`, in the order they get their chances. A loaded world keeps the ones it was saved with, so
  adding another to the code doesn't change how it carries on. One that no longer exists is an error.
- `origin` is what every mutation has. The rest is whatever that type's constructor takes, so **renaming a mutation's property changes the format**.
- **A mutation class is serialized as it is** by `System.Text.Json`, with its type registered from `MutationTypes.All`. That goes by reflection, so a trimmed build would have to keep
  the whole Evolution project. Stuart would ideally like to find a way to source-generate it later. The difficulty is that every class has to be listed somewhere, which marking them
  with `[Mutation]` is meant to avoid.
- **To move a sabpole to another world**, give it a file of its own, `<id>.mutations.json`, with any mutations that world doesn't have. It's the same as this one, but `types` isn't needed.
  Without that, loading says which are missing. Nothing makes one of those yet.

## Genome

What a sabpole was born as. Shortened too.

```json
{
  "format": 18,
  "generation": 9,
  "hueShift": 3.2,
  "mutations": ["founder", "sqmjxycp"],
  "genes": {
    "body": { "adultRadius": { "value": 1.02 }, "birthSize": { "value": 0.81, "dimorphism": 0.52 } },
    "food->eat": { "plasticity": { "value": 0.07 }, "weight": { "value": 0.11 } }
  },
  "dormantGenes": [
    { "organ": "qhvtkzra/rods", "organType": "Rods", "name": "strength", "gene": { "value": 0.9 }, "addedBy": ["qhvtkzra"] }
  ]
}
```

- `hueShift` is the sabpole's own, apart from its mutations'.
- `genes` are by organ, then by name. It has to have every gene of every organ its mutations make, and no others. `dimorphism` is 0.5 if it isn't there.
- `dormantGenes` are for organs that it would have if only what a mutation applies to were there.

## State

```json
{
  "format": 18,
  "position": [100, 90],
  "rotation": 0.1,
  "velocity": [4.8, 0.3],
  "angularVelocity": 0,
  "age": 31.2,
  "exertion": 0.23,
  "radius": 3.6,
  "energy": 28.4,
  "organs": {
    "body": { "advance": 0, "bump": 0.2, "eatingSpeed": 0.9, "fatheringCooldown": 0, "foodOverlap": 0.2, "matingFeeling": -0.3, "...": 0 },
    "abcdefgh": { "average": 0.4 }
  },
  "pregnancy": { "elapsed": 4.2, "distance": 0.06, "child": { "...": "a whole genome" }, "grown": 0.7 },
  "brain": {
    "thinkingDue": 0.012,
    "satisfactionAverage": 0.41,
    "outputs":     { "energy": 0.3, "eat": 0.63 },
    "connections": { "food->eat": { "weight": 1.04, "nudge": -0.007, "push": 0.02 } },
    "learning": { "chance": 0.004, "nudgeDue": 0.1, "trying": [{ "seed": 12345, "size": 0.02, "age": 2.4, "left": 0.6, "kept": 0.3 }] }
  },
  "history": { "startingEnergy": 12.6, "eaten": 55.1, "spent": { "upkeep": 9.2 }, "mothered": 1, "fathered": 2, "eatenAsMeat": 3.2 },
  "livingDue": 0.012,
  "drift": [0.4, -0.2],
  "health": 0.83,
  "isAsleep": false,
  "density": 1.1
}
```

- Place and motion can be changed when importing into a different world.
- `outputs` is what every receptor and effector last output.
- `organs` has whatever changes about each organ during life, by organ and then by name: every property marked `[State]`. That includes how long it is until it can mate again, and what it's noticed or felt lately. **Renaming one of those properties changes the format.**
  Anything missing stays as it was at birth.
- `exertion` is what aging goes by: how much energy it's spent, as a multiple of how much it could hold at the time.
- `livingDue` is how long it's been since it last paid for being alive, grew and ate. Without it, that's 0.
- `drift` is how fast the water's carrying it, as of then. Without it, that's worked out afresh.
- `health` is how healthy it would be if it hadn't aged since it was last hurt or healed: 1 if it's never been hurt. Without it, that's 1. It's really never healthier than its age allows.
- `isAsleep` is whether it's asleep. Without it, it isn't.
- `density` is how heavy it was for its size the last time it lived, which goes by how full its stomach was. Without it, that's worked out afresh.
- A stomach's `richness` is how rich what's in it is on average. Without it, that's 1, which is what its `contents` were measured as before there was one.
- Every gene has to be in the range it has now. So worlds with stomachs smaller than 0.4, from when they could be, can't be loaded, apart from their settings.
- `grown` is how much of its growing a child has done, from 0 to 1.
- `nudge` is what's being tried out on top of `weight`.
- `push` for each connection is how far learning would have moved it since birth if plasticity never held it back, and `chance` is how far luck alone would have, squared. Between them they decide what's passed on.
- `trying` is each lot of nudges it's trying out, all picked from `seed`: how long for, how much of them hasn't been judged yet, and how much learning's kept. Without `learning`, it starts again from nothing.
- `history` is only for watching. Fin phase and mating signs are only for drawing, so they aren't
  saved.

## World

```json
{
  "format": 18,
  "seed": 1234,
  "random": { "algorithm": "dotnet-seeded", "state": ["..."] },
  "ticks": 90000,
  "millis": 359996,
  "size": [900, 600],
  "rules": { "waterDrag": 1, "agingExertion": 0.89 },
  "born": 214,
  "founding": { "isFounding": false, "sinceBatch": 8, "untilDrop": 3.1 },
  "due": { "plantStep": 0.04, "seedlings": 0.7 },
  "balancing": { "growth": 0.0011, "plenty": 0.8, "standing": 0.9, "hasBoomed": true, "uncounted": 1 },
  "currents": {
    "second": 359,
    "steadyCover": [0, 0.12, "..."],
    "varyingCover": [0, 0.31, "..."],
    "eddies": [
      { "centre": [210.4, 87.1], "radius": 14.2, "isClockwise": true, "start": 1.2, "sweep": 2.6, "isWhole": false, "vigour": 1.1, "began": 352000, "life": 11.8 }
    ]
  },
  "nourishment": [0, 0.3, "..."],
  "plants": [
    { "position": [101.5, 88.2], "radius": 0.9, "freshness": 1, "isGrowing": true, "areaAfterGrowing": 2.54 },
    { "position": [104.2, 91.7], "radius": 0, "freshness": 0, "isGrowing": false, "areaAfterGrowing": 0, "trunkRadius": 0.9, "bareFor": 3.2 }
  ],
  "corpses": [{ "position": [88.1, 90.4], "radius": 0.7, "startingRadius": 1.02, "richness": 0.9 }],
  "sabpoles": ["mwpxjdlu", "qhvtkzra"],
  "touching": [["mwpxjdlu", "qhvtkzra"]]
}
```

- Everything but `format` can be left out, which gives a new, empty world. That's all a genesis is: see
  `Docs/how-it-works.md`. Without `random`, the random numbers start from the seed, and without `seed`,
  from one picked at random.
- `rules` holds every rule in `Settings.All`. Any left out has its
  default. If one becomes a gene later, an older save's sabpoles can get their value for it from here.
- `thinkingCost`, from before a brain cost by how much there is of it, is read as `neuronCost` and `connectionCost`: a sixteenth and a fifty-third of it, as in `lively`.
  `learningCost` and `infertilityPerAverageDifference` are ignored.
- `complexityPerPart`, from before size and complexity stopped compounding, is read as `pregnancySecondsPerPart` and `birthCostPerPart`:
  what each came to for one of the world's own founders as it's born.
- `pregnancyPatience`, from when that was in seconds, is ignored, and so is `pregnancySecondsPerArea` along with it, since they only made sense together.
- Settings and `rootRadius` from when trunks were called roots are read as what they're called now.
- `nudgeMemory` and `learningNoiseSize`, from when nudges were judged as soon as they were tried out, are ignored.
- `digestionPerArea`, `corpseSustenance`, `corpseEnergySustenance`, `stomachCapacityPerArea` and `halfMeatScent`, from when corpses and stomachs were measured in energy, are ignored. So is `stomachStorageShare`, from when stomachs left less room for energy.
- `agingEnergy`, from when aging went by how much was spent for each unit of body area, is read as `agingExertion`, divided by `energyPerArea`.
- `corpseHalvingStomach`, `stomachSizeDistance` and `mostDistantStomach`, from when how big a stomach was counted for more, are ignored.
- `vividCorpseRichness`, from when a corpse's colour was as strong as could be at that richness, is ignored.
- `clawMovingCostPerArea`, from when moving a claw cost the same however fast it went, is ignored.
- `dropHalvingPlantCover`, from before corpses counted towards it, is read as `dropHalvingCover`.
- `regrowthReserve`, from when growing back from trunks used nourishment up, is added to `regrowthNourishment`.
- `maxTurnSpeed` and `turnResponseTime` are from when a sabpole's turn output was how fast it wanted to turn. The first is read as `noticeableTurnSpeed`, and the other is ignored.
- `untilDrop` is how long it would be until nourishment next drops if there weren't any plants. `isDropping`, from when it could stop, is ignored.
- `born` is how many sabpoles have ever come into the world, which the next one's ID comes from.
- `balancing` is how fast the population has been growing, as a fraction a second, how many times as plentiful as usual balancing is making energy,
  how much of that has built up, and whether it's had its first boom. Without that, it counts as having had it.
  `uncounted` is how many more have been born than died since it was last worked out.
- `currents` is only what depends on where plants were: when the currents were last worked out, in whole seconds, how much of the ground upstream of each grid square was thicket then, for the steady and varying parts, and the
  eddies there are. Angles are in radians, `began` is in milliseconds and `life` in seconds. Without it, they're worked out afresh.
- `plantBlocking`, from when plants blocked all currents alike and only where they grew, is ignored.
- `nourishment` has a number for each grid square, row by row.
- `trunkRadius` is only there for plants with trunks, and `bareFor`, how long there's been nothing else left, in seconds, only for bare ones. So is `starvation`, how far they've got towards dying. Without it, that's 0.
- `latelyFromLiving` and `latelyFromDying` have one for each square too: how much of what it's had from sabpoles still counts towards the most it can have. Without them, that's none.
- `sabpoles` is only the order the engine keeps them in, which a repeatable run depends on. Any with
  files but not listed go at the end, in order of ID, and any listed without files are ignored.
- `touching` is the pairs of sabpoles in contact, so that they don't count as newly met.
- `corpses` have what they were to begin with as well as what they are, since how fast they decay goes by that, and their `richness`.

## History

Shortened, and really all on one line:

```json
{
  "format": 18,
  "interval": 2000, "nextSample": 2402000, "nextStock": 2401000,
  "mostSabpoles": 173,
  "peaks": { "generation": 14, "neurons": 4 },
  "ages": [0, 12, 40, "..."],
  "totals": { "born": 410, "died": 380 },
  "spentByDead": { "upkeep": 812.5 },
  "samples": [
    {
      "seconds": 0,
      "spreads": { "generation": [0, 66, 25, 6, 2], "eyes": [] },
      "totals": { "born": 0, "died": 0 },
      "spent": { "upkeep": 0 },
      "levels": { "plants": 0, "nourishment": 0 }
    }
  ]
}
```

- `spreads` are how many sabpoles had each amount of something: the lowest amount, then how many had that, and each after it. What
  the amounts are is in `Spread`.
- `totals` and `spent` are added up from the start of the history, so what happened between two samples is the difference.
- Anything that's missing counts as nothing, so more can be added without old files needing to change.

## Resuming exactly

- A loaded world carries on just as the saved one would have, on the same .NET runtime and the same
  version of the code. That's all that's promised, to help with debugging: loading a world saved by an
  older version and letting it evolve on by the new rules is fine.
- The order of organs, plants and sabpoles matters, since it decides which random
  number each gets. Plants and sabpoles are kept in the order they're in in the files. Organs come out in the same order whenever a body is made from the same mutations.
- The one thing that starts again is the comparison of how genetically different sabpoles are, which is only for the dashboard.
