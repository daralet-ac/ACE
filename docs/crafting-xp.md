# Crafting XP

Every craft's XP follows what it costs in time and pyreals. The formula in `Player.TryAwardCraftingXp` is unchanged; the balance is all in its `bonusMod`, which `apps/server/Entity/CraftingXp.cs` works out. `crafting-xp-recipes.csv` lists every Daralet recipe with its cost, old mod and new mod.

## The rule

A craft that uses up one crafting material has a mod of 1.0, the rate every craft had before.

`mod = 0.15 + 0.85 x (materials used + bought reagents, in materials)`

- 0.15 is the click: about 3 seconds, against about 20 seconds of hunting for one material.
- Bought reagents are turned into materials at the grade's material price (25p at grade 1, doubling to 1,600p at grade 7), up to 2 materials a craft. The cap stops pyreals from buying a skill.
- Hides, leather, fur, steaks, distillates and dye plants are worked in two steps, so each step counts half a material.
- Items made in an earlier step, and tools that are kept, count nothing: they were paid for already.
- A failure gives half XP in every trade skill, and counts only what the failure used up.

## Before and after

Hours to take a skill from 0 to 150 on one craft, always at the best grade, with no failures. Pyreals follow the materials.

| Craft | Before | After | Crafts before | Crafts after |
| --- | --- | --- | --- | --- |
| One-material treatments (stones, oils, Tempering Compound) | 4.9 | 4.9 | 763 | 763 |
| Two-material found treatments | 9.1 | 4.9 | 763 | 412 |
| Permanent mods (1 to 49 materials) | 85.9 | 5.0 | 763 | 132 |
| Hide to leather, then a leather craft | 2.8 | 4.8 | 763 | 1,327 |
| Campfire or alchemy table, then sauce or oil | 2.8 | 4.8 | 763 | 1,327 |
| Reshaping arrowheads, putting them on shafts | 0.6 | 4.2 | 763 | 5,087 |
| Sawing and whittling shafts | no XP past 50 | 9.2 | - | 11,090 |

The campfire and alchemy table gave more than shown before: their difficulty is always 25 above the skill they need.

## Crafts with a set mod

These use salvage, trophies or gems. Their mods come from drop rates, so they are estimates.

| Craft | Old mod | New mod | Why |
| --- | --- | --- | --- |
| Tinker, metal | 1 | 2 | Salvage units equal to workmanship, per armor slot |
| Tinker, hide | 1 | 2.5 | Drops less than metal |
| Tinker, wood | 1 | 3 | Drops less than hide |
| Tinker, cloth | 1 | 4 | Drops about a third as often as metal |
| Tinker or imbue, gem | 1 | 8 | Drops about a tenth as often as metal |
| Gem carving | 3 | 3 | Unchanged |
| Scroll | 1 | the spell level | Takes about that many scrolls' worth of Spell Dust |
| Alkahest Salt on a trophy | 1 | 3 | One trophy drops about every five kills |
| Trophy essence on food or potions | 1 | 3 | The same |
| Campfire, alchemy table | 1 | 0.58 | First half of a two-step craft |

## Crafts that gave no XP

- Sharpening ammo (Woodworking) now pays 0.5 and needs a full stack (1,000). Ammo that is still sharp pays nothing. Splitting and merging stacks now shares out the sharpened shots, where it used to wipe them, so the same ammo pays again only after it has been fired.
- Sawing and whittling shafts stopped at skill 51. They now pay at any skill, at 0.05.
- Failed recipes in the eight trade skills besides Alchemy and Cooking gave nothing.

Applying a finished treatment or patch, socketing, scouring, refining salvage and quest combines have no skill check, so they still give none.

## Retail recipes

About 400 retail Alchemy and Cooking recipes can be made from vendor goods for 5 to 60 pyreals. They gave full XP and now give 0.15. A retail recipe with a rare ingredient also gets 0.15, because only Daralet's materials and reagents are counted.

Retail recipes on skills that aren't trade skills are unchanged.

## Assumptions

Kill times come from `TierPower`, about 20 seconds a material. Three seconds a craft allows for the 1-second clap and the clicks. Neither was timed in play. `debug_crafting_system` prints every award to the server console.
