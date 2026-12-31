# Carnivores, health and cooperation

Read `sabpoles.md` and `Docs/how-it-works.md` first, if you haven't already.

**Being built, in three stages:** health and aging, then corpses and stomachs, then claws. As each is built, how it works goes in `Docs/how-it-works.md`, and what's here is
only what's left or still open.

This all comes before going deep into how brains evolve (see "Learning and inheritance" in `brains.md`), since it has far fewer variables and shakes up what's worth evolving.

## The design

All of this is Stuart's, except where it says otherwise.

### Health and aging

- **Sabpoles have health as well as energy**, and die if either runs out.
- **Aging is a cap on health.** Everything aging used to do is done by low health instead. With the cap at one over what aging used to multiply costs by, which is Claude's, one that's never hurt ages just as
  before.
- **Health comes back over time, at the cost of energy**, but only with enough energy. That cost isn't made dearer by poor health, or the badly hurt could never heal,
  and it doesn't age them.
- **How well they learn goes by age alone**, not by being hurt.
- **A receptor for health**, to go with the one for energy.
- **How it feels:** losing health feels bad, much more than gaining it feels good. Being at less than full health feels bad all the time. The cap coming down doesn't count as losing any.
- **It shows:** they fade to black the worse they're hurt, apart from fading to grey as they run out of energy.
- **Pain isn't something they get used to.** Being hurt past a certain point counts as things getting worse for as long as it lasts, rather than only being compared with usual.

### Corpses

- **A dead sabpole becomes a corpse** instead of nourishment: a reddish-brown circle as big as it was.
- **Corpses decay**, shrinking and leaving nourishment as they do. How fast is a setting.
- **They hardly drift**, as if they were very heavy, and sabpoles overlap them rather than bumping into them.
- **A corpse has a richness:** how much it fills a stomach for each bit eaten. It goes by how much energy the sabpole had, so one killed while well fed is worth more than one that starved or died of old age.
- **What one that died with no energy is worth goes by how much it could hold.** So carnivores, which hold less, are worth less too, and a species can't live on its own dead children: corpses that would keep it going as
  herbivores aren't enough as carnivores. For the same reason, **what's in a dead carnivore's stomach adds nothing**.
- **That's a setting, and fairly low**, but enough for eating meat to be worth evolving from the corpses of those that nothing killed.
- **Eaten meat leaves some nourishment** where it's eaten. How much is a setting, half by default.

### Eating meat

- **It takes a stomach**, an organ that has to evolve, with genes for its size, how efficiently it eats meat, and how fast it digests. How full it is changes during life.
- **Eating efficiency becomes plant-eating efficiency.**
- **Meat fills the stomach rather than giving energy.** Digesting it does that, over time.
- **A stomach leaves less room for energy**, in proportion to its size. The extra that a pregnant mother can hold isn't reduced.
- **Being good at eating plants makes digestion less efficient.**
- **A full stomach is heavier.**
- **It shows** as an ellipse, forward and to one side, as big as the stomach, with a line across it for how full it is. The womb's smaller and further back on the other side, so they don't cover each other.
- **It should give a species much more energy overall than plants do**, only not straight away.
- **Touching food** is one receptor, going by how good a sabpole is at eating each of the plants and meat it's touching. What feels good about getting to food goes by that too.
- **A sense of smell for meat** can evolve, like the others.

### Claws

- **They grow at an angle, like eyes**, most likely 45 degrees either side of straight ahead, but it could be any.
- **Each has a reach, a strength and an effector** for how far it's extended, up to its reach. It reaches a circle round where it is on the skin.
- **They show**, as far out as they're extended.
- **They hurt any sabpole in reach**, by how much of it that is compared with how big it is.
- **How much they hurt goes up faster than evenly with how far they're extended.** So half extended, where they are by default, weak claws only scratch, but fully extended ones do real harm even held still.
- **Extending them does more harm, and withdrawing them less.**
- **They're rarer than eyes and cost much more**, even half extended. That goes up faster than evenly with strength, and extending or withdrawing them costs too. So herbivores can evolve them, but it's not likely to pay.
- **Newborns can't be hurt by claws for their first second.** Keeping claws in while mating is left to evolution.

## Open

**Claude's, to get something working:**

- every number;
- being hurt going by the cap rather than by perfect health, so that being old isn't painful in itself;
- having one mouth: it eats meat first, and plants with whatever time that leaves, or only plants if its stomach is full;
- digesting only as much as there's room for the energy from, so none is wasted;
- nourishment from corpses, eaten or not, counting towards the most a square can have from deaths;
- `EnergyMultiplier`, and so balancing, applying to meat when it's digested;
- claws' reach going by how big the sabpole is;
- a newborn's own claws not hurting anybody in its first second either, or it could claw its mother.

## Later

- **Armour as genes**, which could evolve separately for different parts of the body.
- **Helping each other**, speculatively: interactions other than mating that do another sabpole good, such as spending some of its own energy to give another a little healing or energy. There's no mechanic for it yet.
