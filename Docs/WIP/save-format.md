# Save format

Read `sabpoles.md` and `Docs/how-it-works.md` first, if you haven't already.

Saving a world is built, and so is loading one back exactly as it was, by the code in
`Sab39.Sabpoles.Engine/Saving`. Not built: `founder.genome.json`, since founders are still made in
code, and loading brains with any structure but today's, which are refused with a message.

The format is a proposal sketched by Claude for Stuart. The zip of JSON files, with a genome and a
state file for each sabpole, is Stuart's design (`running-worlds.md`), as are the neuron names,
`fix`, plasticity (`brains.md`), each sabpole's place being in its state file, and random IDs. The
rest is open to change.

It's meant to hold everything the engine has now while leaving room for what's planned. The brain is
in the planned structure, so today's needs converting (below).

## Files

A saved world is a zip with the extension `.sabpoles`. Loading takes `.zip` too.

```
world.json
founder.genome.json
sabpoles/qhvtkzra.genome.json
sabpoles/qhvtkzra.state.json
```

- A sabpole's file name is its ID: 8 random lowercase letters, so that one dropped into another world
  is very unlikely to clash with any already there. Importing a copy of one that's still in the world
  does clash, so the copy needs a new ID.
- IDs are scrambled from the world's seed and how many sabpoles came into it before, so that
  repeating a run gives the same ones. They don't use up any of the world's random numbers.
- Dropping a pair of files in adds a sabpole, with nothing else to edit.
- Each file has its own `format` version, since a sabpole's files can be moved between worlds.
- `founder.genome.json` is what a founder is. It's an ordinary genome, except that a value can be a
  range to pick from, such as `"value": [3.5, 4.5]`. It can also fill in any gene that a sabpole from
  an older save lacks.

## Genome

Shortened: the real thing has every gene, eye and connection.

```json
{
  "format": 1,
  "generation": 0,
  "genes": {
    "hue":         { "value": 270, "dimorphism": 0.5 },
    "adultRadius": { "value": 4.1, "dimorphism": 0.5 }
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
          "hueWidth": { "value": 40,  "dimorphism": 0.5 }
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

- `neurons` lists only the ones that aren't built in. A neuron's kind comes from its name.
- A connection that's listed exists, whatever its weight, and one that isn't doesn't.
- Every value is an object, even with only one thing in it, so that more can be added beside it.

## State

```json
{
  "format": 1,
  "position": [100, 90],
  "rotation": 0.1,
  "velocity": [4.8, 0.3],
  "angularVelocity": 0,
  "age": 31.2,
  "radius": 3.6,
  "energy": 28.4,
  "foodOverlap": 0.2,
  "cooldowns": { "fathering": 0, "mothering": 0.4 },
  "pregnancy": { "fetusRadius": 1.1, "cost": 0.8, "child": { "...": "a whole genome" } },
  "brain": {
    "thinkingDue": 0.012,
    "satisfactionAverage": 0.41,
    "neurons":     { "nrg": { "output": 0.3 }, "fixmov1N": { "output": 0.63 } },
    "connections": { "nrg-nrgsat1N": { "weight": 1.04, "lastNoise": -0.007 } }
  },
  "history": { "startingEnergy": 12.6, "eaten": 55.1, "spent": { "upkeep": 9.2 } }
}
```

- Place and motion can be changed when importing into a different world.
- `neurons` includes the built-in ones here, since they all have a last output.
- `history` is only for watching. Fin phase and mating signs are only for drawing, so they aren't
  saved.

## World

```json
{
  "format": 1,
  "seed": 1234,
  "random": { "algorithm": "dotnet-seeded", "state": ["..."] },
  "ticks": 90000,
  "millis": 359996,
  "size": [900, 600],
  "rules": { "waterDrag": 1, "agingTimescale": 125 },
  "born": 214,
  "founding": { "isDropping": false, "isFounding": false, "sinceDrop": 3.1, "sinceBatch": 8 },
  "due": { "plantStep": 0.04, "seedlings": 0.7 },
  "nourishment": [0, 0.3, "..."],
  "plants": [
    { "position": [101.5, 88.2], "radius": 0.9, "freshness": 1, "isGrowing": true, "areaAfterGrowing": 2.54 }
  ],
  "sabpoles": ["mwpxjdlu", "qhvtkzra"],
  "touching": [["mwpxjdlu", "qhvtkzra"]]
}
```

- `rules` holds every settable rule in `WorldRules` and `FixedForNow` together. If one becomes a gene
  later, an older save's sabpoles can get their value for it from here.
- `born` is how many sabpoles have ever come into the world, which the next one's ID comes from.
- `nourishment` has a number for each grid square, row by row.
- `sabpoles` is only the order the engine keeps them in, which a repeatable run depends on. Any with
  files but not listed go at the end, in order of ID, and any listed without files are ignored.
- `touching` is the pairs of sabpoles in contact, so that they don't count as newly met.
- Carcasses and currents would be new sections here.

## Converting today's brains

- `hidden1` to `hidden3` become `nrgsat1N`, `fixmov1N` and `fixtrn1N`. `hidden4` does nothing in the
  founders, so its name is arbitrary: `plteat1N`, say. Halves keep their `a`s and `b`s, as `A`s and
  `B`s.
- `eye1` to `eye3` become `1E` to `3E`. An eye's connections become the same connections from its cone
  (`1E1C`), and from its rods (`1ER`) at the same weight if they aren't zero, as they can be in
  founders' descendants. That behaves the same at birth, but the two then learn separately.
- A node's bias becomes a connection from `fix`, with a plasticity of 0 to match biases not learning
  now. That includes inputs' biases: they do nothing in the brain, but count towards genetic
  distance, so dropping them would change who's fertile with whom.
- Every other connection's plasticity is the distance at which drift damping starts now: a quarter of
  its birth weight's size, plus 0.05.
- An eye's last output is saved as its cone's, rods and all, since today it has only the one. It's
  only for drawing: every eye looks again before the brain next steps.

## Resuming exactly

- A loaded world carries on just as the saved one would have, on the same .NET runtime and the same
  version of the code.
- The order of neurons, connections, eyes, plants and sabpoles matters, since it decides which random
  number each gets, so it's kept from the order they're in in the files.
- Rules belong to the whole process, as the random numbers do, so in server mode loading a world
  changes them for other tabs too.
