# Ammo crafting

Woodworkers make all the parts of arrows, quarrels and atlatl darts. No vendor sells shafts or arrowheads (`VendorBaseItems.IsCraftedOnly`), retail or Daralet. Bowyers still sell finished ammo at its value. Crafting costs no pyreals beyond the tools and the elemental oils: a bundle of heads is one rubble from a creature of that tier, and the shafts come from free stick spawns.

## Shafts

Bundle of Long Sticks (15297) is the only stick spawn. It spawns in forest spawn tables at 2.5% and on plains at 0.5%, about 1,100 at a time across the world.

| Use | On | Makes |
|---|---|---|
| Woodworker's Saw (1052678) | Bundle of Long Sticks | Bundle of Arrow Sticks (6117) |
| Woodworker's Saw | Bundle of Arrow Sticks | Bundle of Quarrel Sticks (6118) |
| Whittling Knife (5778) | Bundle of Long Sticks | Wrapped Bundle of Atlatl Dartshafts (15298) |
| Whittling Knife | Bundle of Arrow Sticks | Wrapped Bundle of Arrowshafts (9377) |
| Whittling Knife | Bundle of Quarrel Sticks | Wrapped Bundle of Quarrelshafts (9378) |

Each cut keeps the amount: one bundle in, one bundle out. The saw is bonded; William Fletcher gives one to each Woodworking apprentice, and another if it is lost. The stick items are retail weenies (the old Piles of Longer, Long and Short Sticks), renamed; the whittling recipes are retail 2585, 399 and 398, changed to make the wrapped bundles.

## Arrowheads

Golem Rubble is a crafting material in seven tiers (see docs/profession-crafts.md), shared with Weaponsmithing's Weight Stones. The Intricate Carving Tool carves one rubble into a bundle of Blunt Arrowheads of the rubble's own tier, so basic ammo takes no longer to farm as you level, and each tier costs a kill of that tier:

| Rubble | Tier | Blunt Arrowheads |
|---|---|---|
| Crumbling | 1 | plain |
| Loose | 2 | Quality |
| Rough | 3 | Greater |
| Compact | 4 | Deadly |
| Dense | 5 | Greater Deadly |
| Weighty | 6 | Lethal |
| Heavy | 7 | tier 7 (Crushing) |

- The carving tool reshapes a bundle of any tier: Blunt into Frog Crotch, and Frog Crotch into Armor Piercing.
- Acid, Fire, Frost and Lightning Oil turn any of the three shapes into the elemental bundle of the same tier. A tier takes its tier squared in oil, in one stack: 1 for plain, 4 for Quality, up to 36 for Lethal and 49 for tier 7, so the elemental cost scales with the tier.
- No oil raises a tier any more: the tier comes from the rubble.

A failed rubble carve ruins the rubble, and a failed elemental step loses all its oil. A failed reshape costs nothing.

## Difficulty

All recipes use Woodworking (37). A step's difficulty is that of its tier: 1 for tier 1, then 25 per tier (Quality 25, Greater 50, Deadly 75, Greater Deadly 100, Lethal 125, tier 7 150). These match the recipes that put the heads on shafts. Sawing and whittling are difficulty 1.

## Recipe IDs

| IDs | Recipes |
|---|---|
| 10450-10451 | Saw cuts |
| 2585, 399, 398 | Whittling (retail, changed) |
| 10452-10458 | Rubble carves, tiers 1-7 |
| 10459-10472 | Reshaping |
| 10473-10556 | Element oils |

## Open

- The saw borrows the Hatchet's icon and model until it has its own.
- The spawn rates are first guesses, to tune after play.
- Tier-7 heads can be crafted although no content needs them yet.
- Whether 49 oils for a tier-7 elemental, lost on a failure, is too steep.
