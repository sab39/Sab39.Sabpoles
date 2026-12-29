# Save format

Read `sabpoles.md` and `Docs/how-it-works.md` first, if you haven't already.

**Worlds can't be saved or loaded for now**, only settings, since evolution now works by mutations with identities (`mutations.md`) and there's no format for those yet. The
"Genome" section is what it was before that. The rest still goes, except that neurons and connections in "State" would be by organ ID.

The format is a proposal sketched by Claude for Stuart. The zip of JSON files, with a genome and a
state file for each sabpole, is Stuart's design (`running-worlds.md`), as are the neuron names,
`fix`, plasticity (`brains.md`), each sabpole's place being in its state file, and random IDs. The
rest is open to change.

It's meant to hold everything the engine has now while leaving room for what's planned. Mutations with identity (`mutations.md`) might mean
sabpoles' files no longer being self-contained, which is still to be decided.

A saved world will list the types it knows about, such as its types of mutation, by each one's `Identifier`. That's its class name without
its namespace or any suffix for its family, unless a custom type says otherwise. Then it's at least hypothetically possible to replay a seed with
a different set of types compiled into the code, which going by the order of their names wouldn't allow once new ones are added.

## Files

A saved world is a zip with the extension `.sabpoles`. Loading takes `.zip` too.

```
world.json
founder.genome.json
history.json
sabpoles/qhvtkzra.genome.json
sabpoles/qhvtkzra.state.json
```

- A sabpole's file name is its ID: 8 random lowercase letters, so that one dropped into another world
  is very unlikely to clash with any already there. Importing a copy of one that's still in the world
  does clash, so the copy needs a new ID.
- IDs are scrambled from the world's seed and how many sabpoles came into it before, so that
  repeating a run gives the same ones. They don't use up any of the world's random numbers.
- Dropping a pair of files in adds a sabpole, with nothing else to edit.
- Each file has its own `format` version, since a sabpole's files can be moved between worlds. Only the
  current one, 9, can be read. Stuart isn't worried about old saves, so changes needn't keep old files
  loading until he says otherwise.
- `history.json` is only for the dashboard. Without it, the history starts from when the world is loaded.
- `founder.genome.json` is what a founder is. It's an ordinary genome, except that any number in it can
  be a range to pick from, such as `"value": [3.5, 4.5]`. Without one, founders are the classic ones. It
  could also fill in any gene that a sabpole from an older save lacks, which isn't built.

## Genome

Shortened: the real thing has every gene, eye and connection.

```json
{
  "format": 9,
  "generation": 0,
  "genes": {
    "hue":         { "value": 270, "dimorphism": 0.5 },
    "adultRadius": { "value": 4.1, "dimorphism": 0.5 },
    "birthSize":   { "value": 0.58, "dimorphism": 0.5 },
    "satisfactionAbsoluteness": { "value": 0, "dimorphism": 0.5 },
    "mutability":  { "value": 1, "dimorphism": 0.5 }
  },
  "eyes": {
    "1E": {
      "direction":   { "value": -30, "dimorphism": 0.5 },
      "fieldOfView": { "value": 90,  "dimorphism": 0.5 },
      "range":       { "value": 40,  "dimorphism": 0.5 },
      "rods": { "strength": { "value": 0, "dimorphism": 0.5 } },
      "cones": {
        "1C": {
          "strength": { "value": 1,   "dimorphism": 0.5 },
          "hue":      { "value": 101, "dimorphism": 0.5 },
          "hueWidth": { "value": 40,  "dimorphism": 0.5 },
          "hueRelativity": { "value": 0, "dimorphism": 0.5 }
        }
      }
    }
  },
  "neurons": { "nrgsat1N": {}, "fixmov1N": {}, "fixtrn1N": {} },
  "connections": {
    "nrg-nrgsat1N":  { "weight": 1,      "plasticity": 0.3 },
    "fix-fixmov1N":  { "weight": 0.7355, "plasticity": 0.23 },
    "fixmov1N-mov":  { "weight": 1,      "plasticity": 0.3 },
    "1E1C-fixtrn1N": { "weight": -1,     "plasticity": 0.3 }
  }
}
```

- A genome from before there was one of these genes counts as having `satisfactionAbsoluteness` at 0, `mutability` and `energyStorage` at 1 and `fertileDistance` at 0.77.
- `neurons` lists only the ones that aren't built in. A neuron's kind comes from its name.
- A connection that's listed exists, whatever its weight, and one that isn't doesn't.
- Every value is an object, even with only one thing in it, so that more can be added beside it.
- Rods with a strength of 0 aren't there, and nothing can be connected from them.
- To add a connection by hand, add it here. It doesn't need anything in the state file: anything
  missing there starts as it would at birth.

## State

```json
{
  "format": 9,
  "position": [100, 90],
  "rotation": 0.1,
  "velocity": [4.8, 0.3],
  "angularVelocity": 0,
  "age": 31.2,
  "spentPerArea": 0.41,
  "radius": 3.6,
  "energy": 28.4,
  "foodOverlap": 0.2,
  "cooldowns": { "fathering": 0, "mothering": 0.4 },
  "matingFeeling": -0.3,
  "senses": { "bump": 0.2, "advance": 0, "eating": 0.9, "reachingFood": 0.1, "birth": 0 },
  "pregnancy": { "elapsed": 4.2, "distance": 0.06, "child": { "...": "a whole genome" }, "grown": 0.7 },
  "brain": {
    "thinkingDue": 0.012,
    "satisfactionAverage": 0.41,
    "neurons":     { "nrg": { "output": 0.3 }, "fixmov1N": { "output": 0.63 } },
    "connections": { "nrg-nrgsat1N": { "weight": 1.04, "nudge": -0.007, "learned": 0.02 } }
  },
  "history": { "startingEnergy": 12.6, "eaten": 55.1, "spent": { "upkeep": 9.2 }, "mothered": 1, "fathered": 2 }
}
```

- Place and motion can be changed when importing into a different world.
- `neurons` includes the built-in ones here, since they all have a last output. One that goes by change has its
  `average` too.
- `spentPerArea` is what aging goes by.
- `grown` is how much of its growing a child has done, from 0 to 1. Without it, as in saves from before pregnancies waited for
  food, it's grown for as long as it's been.
- `senses` is what it's noticed or felt lately, each from 0 to 1. Anything missing from it is 0.
- `nudge` is what's being tried out on top of `weight`.
- `history` and `learned`, which is how far learning has moved a weight since birth, are only for watching. Fin phase and mating signs are only for drawing, so they aren't
  saved.

## World

```json
{
  "format": 9,
  "seed": 1234,
  "random": { "algorithm": "dotnet-seeded", "state": ["..."] },
  "ticks": 90000,
  "millis": 359996,
  "size": [900, 600],
  "rules": { "waterDrag": 1, "agingEnergy": 2.4 },
  "born": 214,
  "founding": { "isDropping": false, "isFounding": false, "sinceBatch": 8, "untilDrop": 3.1 },
  "due": { "plantStep": 0.04, "seedlings": 0.7 },
  "balancing": { "growth": 0.0011, "plenty": 0.8, "standing": 0.9, "hasBoomed": true },
  "nourishment": [0, 0.3, "..."],
  "plants": [
    { "position": [101.5, 88.2], "radius": 0.9, "freshness": 1, "isGrowing": true, "areaAfterGrowing": 2.54 }
  ],
  "sabpoles": ["mwpxjdlu", "qhvtkzra"],
  "touching": [["mwpxjdlu", "qhvtkzra"]]
}
```

- Everything but `format` can be left out, which gives a new, empty world. That's all a genesis is: see
  `Docs/how-it-works.md`. Without `random`, the random numbers start from the seed, and without `seed`,
  from one picked at random.
- `rules` holds every settable rule in `WorldRules` and `FixedForNow` together. Any left out has its
  default. If one becomes a gene later, an older save's sabpoles can get their value for it from here.
- `thinkingCost`, from before a brain cost by how much there is of it, is read as `neuronCost` and `connectionCost`: a sixteenth and a fifty-third of it, as in `lively`.
  `learningCost` and `infertilityPerAverageDifference` are ignored.
- `complexityPerPart`, from before size and complexity stopped compounding, is read as `pregnancySecondsPerPart` and `birthCostPerPart`:
  what each came to for one of the world's own founders as it's born.
- `born` is how many sabpoles have ever come into the world, which the next one's ID comes from.
- `balancing` is how fast the population has been growing, as a fraction a second, how many times as plentiful as usual balancing is making energy,
  how much of that has built up, and whether it's had its first boom. Without the last, it counts as having had it.
- `nourishment` has a number for each grid square, row by row.
- `sabpoles` is only the order the engine keeps them in, which a repeatable run depends on. Any with
  files but not listed go at the end, in order of ID, and any listed without files are ignored.
- `touching` is the pairs of sabpoles in contact, so that they don't count as newly met.
- Carcasses and currents would be new sections here.

## History

Shortened, and really all on one line:

```json
{
  "format": 9,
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
- The order of neurons, connections, eyes, plants and sabpoles matters, since it decides which random
  number each gets, so it's kept from the order they're in in the files.
