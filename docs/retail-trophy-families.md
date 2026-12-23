# Restoring retail trophies, with quality (plan)

Status: 2026-12-23. The server code is built, but not tested in-game. The items and drops are not.

## Goal

Give our converted creatures back the retail trophies they lost, now with quality levels. This covers only creatures on the archetype system. Each was matched to its retail trophy by its WCID or by name.

## The rule

- **Has its own use, or is iconic** (wasp wings, rat tails, golem hearts, the Gold Tumerok Insignia): it becomes its own quality family with new WCIDs. It has the same value and makes the same essence as the matching generic trophy. Iconic ones with no retail use get a new one, below.
- **Same name as a generic trophy:** the generic trophy takes over the retail use.
- **Generic trophies are the fallback** for every creature with no retail match.

Every trophy is worth the same at a given quality: 100, 400, 900, 1,600, 2,500, 3,600, 4,900, 6,400, 8,100, 10,000. Pyreals and XP alone don't count as a use.

## Which qualities get made

| Monster level | 1-9 | 10-19 | 20-29 | 30-39 | 40-49 | 50-74 |
|---|---|---|---|---|---|---|
| Qualities rolled | 1 | 1-2 | 1-3 | 2-4 | 3-5 | 4-7 |

- **Reserve ten WCIDs per family, but create only the reachable ones.** A missing quality can be added later without renumbering.
- **The server must round to a quality that exists.** Monsters on high snow get a bonus that can push quality above the range, and the drop would otherwise be lost. Families from those monsters may deserve a few extra top qualities; check when building.

## 1. Own quality family (64 trophies, 197 new items)

- **Swap:** creatures that drop the matching generic trophy today. The retail trophy takes its place at the same rate and quality, so income doesn't change.
- **Add:** creatures that don't drop the matching generic trophy today. These need new drops.

| Retail trophy | WCID | Replaces, and essence from | Its own use | Swap | Add | Levels | Qualities |
|---|---|---|---|---|---|---|---|
| Small Armoredillo Hide | 4232 | Armoredillo Hide | Armoredillo Hide Bracers | 2 | 1 | 5-9 | 1 |
| Large Armoredillo Hide | 4234 | Armoredillo Hide | Armoredillo Hide Coat | 5 | 2 | 7-49 | 1-5 |
| Sturdy Armoredillo Hide | 8471 | Armoredillo Hide | Fine Armoredillo Hide Shirt | 1 | 0 | 34 | 2-4 |
| Grey Spine | 3689 | Armoredillo Spine | Spine Axe, Silifi of Crimson Stars | 0 | 2 | 7 | 1 |
| Shore Armoredillo Spine | 3691 | Armoredillo Spine | Spine Axe, Silifi of Crimson Stars | 2 | 0 | 7-19 | 1-2 |
| Sandy Armoredillo Spine | 3690 | Armoredillo Spine | Spine Axe, Silifi of Crimson Stars | 1 | 0 | 13 | 1-2 |
| Bronze Armoredillo Spine | 3688 | Armoredillo Spine | Spine Axe, Silifi of Crimson Stars | 1 | 0 | 15 | 1-2 |
| Island Armoredillo Spine | 8424 | Armoredillo Spine | Fine Spine Axe, Silifi of Crimson Stars | 1 | 0 | 34 | 2-4 |
| Hoary Armoredillo Spine | 22950 | Armoredillo Spine | Silifi of Crimson Stars, Health Potions | 1 | 0 | 49 | 3-5 |
| Fire Auroch Horn | 7039 | Auroch Horn | Health Elixir | 4 | 0 | 10-37 | 1-4 |
| Ravener Guts | 7040 | Drudge Guts | Braided and twisted guts, sausage | 1 | 4 | 31-50 | 2-7 |
| Azure Gromnie Tooth | 28205 | Gromnie Tooth | Azure Tooth Atlatl Darts, tooth brush set | 2 | 2 | 9-17 | 1-2 |
| Jade Gromnie Tooth | 3676 | Gromnie Tooth | Jade Tooth Quarrels, tooth brush set | 4 | 2 | 10-15 | 1-2 |
| Rust Gromnie Tooth | 28209 | Gromnie Tooth | Ruddy Tooth Spiketails, tooth brush set | 1 | 0 | 11 | 1-2 |
| Swamp Gromnie Tooth | 3677 | Gromnie Tooth | Swamp Tooth Arrows, tooth brush set | 1 | 0 | 16 | 1-2 |
| Ivory Gromnie Tooth | 3675 | Gromnie Tooth | Ivory Tooth Darts, tooth brush set | 2 | 0 | 17 | 1-2 |
| Ash Gromnie Tooth | 3674 | Gromnie Tooth | Ash Tooth Dagger, tooth brush set | 2 | 0 | 25 | 1-3 |
| Ebon Gromnie Tooth | 28208 | Gromnie Tooth | Ebon Tooth Katar, tooth brush set | 1 | 0 | 35 | 2-4 |
| Sable Gromnie Tooth | 28210 | Gromnie Tooth | Sable Tooth Dirk, tooth brush set | 1 | 0 | 44 | 3-5 |
| Thin Gromnie Hide | 4235 | Gromnie Wing | Gromnie Hide Gauntlets | 2 | 2 | 9-17 | 1-2 |
| Durable Gromnie Hide | 28202 | Gromnie Wing | Gromnie Hide Leggings | 4 | 2 | 10-15 | 1-2 |
| Ruddy Gromnie Hide | 28203 | Gromnie Wing | Gromnie Hide Boots | 1 | 0 | 11 | 1-2 |
| Thick Gromnie Hide | 4237 | Gromnie Wing | Gromnie Hide Coat, Gromnie Hide Shirt | 2 | 0 | 16-44 | 1-5 |
| Ivory Gromnie Hide | 4236 | Gromnie Wing | Gromnie Hide Helmet | 1 | 1 | 17 | 1-2 |
| Hardy Gromnie Hide | 28201 | Gromnie Wing | Gromnie Hide Amuli Leggings | 1 | 0 | 35 | 2-4 |
| Sturdy Gromnie Hide | 28204 | Gromnie Wing | Gromnie Hide Amuli Coat | 1 | 0 | 44 | 3-5 |
| Small Lugian Sinew | 7042 | Lugian Sinew | Cured Lugian Sinew | 8 | 4 | 8-45 | 1-5 |
| Large Lugian Sinew | 7043 | Lugian Sinew | Cured Large Lugian Sinew | 16 | 6 | 27-50 | 1-7 |
| Small Mattekar Hide | 4240 | Mattekar Hide | Mattekar Hide Sleeves | 2 | 2 | 8-14 | 1-2 |
| Dire Mattekar Paw | 9412 | Mattekar Hide | Mattekar Arm Guard | 3 | 0 | 40 | 3-5 |
| Dread Mattekar Paw | 9413 | Mattekar Hide | Mattekar Claw | 1 | 0 | 40 | 3-5 |
| Hoary Mattekar Hide | 5892 | Mattekar Hide | Hoary Mattekar Robe | 1 | 0 | 50 | 4-7 |
| Great Mattekar Horn | 7044 | Mattekar Horn | Health Elixir | 2 | 0 | 18 | 1-2 |
| Tiny Mnemosyne | 9314 | Mnemosyne | Bloodletter Arrowhead, Gem of Cleansing, healing kits | 1 | 19 | 5-36 | 1-4 |
| Small Mnemosyne | 9312 | Mnemosyne | Fleshripper Arrowhead, Gem of Purity, healing kits | 3 | 10 | 20-35 | 1-4 |
| Large Mnemosyne | 9310 | Mnemosyne | Soulrender Arrowhead, Gem of Stillness, healing kit | 4 | 8 | 29-50 | 1-7 |
| Small Niffis Shell | 10704 | Niffis Shell | Niffis Shell | 1 | 1 | 8-18 | 1-2 |
| Nefane Shell | 25903 | Niffis Shell | Nefane Shield | 1 | 1 | 20-38 | 1-4 |
| Russet Rat Tail | 4134 | Rat Tail | sausage | 1 | 0 | 3 | 1 |
| White Rat Tail | 3685 | Rat Tail | sausage | 0 | 2 | 3 | 1 |
| Grey Rat Tail | 3683 | Rat Tail | sausage | 1 | 0 | 5 | 1 |
| Red Rat Tail | 3684 | Rat Tail | Stamina Draughts, sausage | 0 | 1 | 6 | 1 |
| Brown Rat Tail | 3682 | Rat Tail | sausage | 0 | 3 | 7-20 | 1-3 |
| Black Rat Tail | 3681 | Rat Tail | Stamina Draught, sausage | 5 | 0 | 12-23 | 1-3 |
| Small Reedshark Hide | 4238 | Reedshark Hide | Reedshark Hide Greaves | 1 | 1 | 4 | 1 |
| Small Sclavus Hide | 9260 | Sclavus Hide | Snake Skin Boots | 3 | 2 | 20-21 | 1-3 |
| Small Shreth Hide | 8658 | Shreth Hide | Shreth Hide Gauntlets | 3 | 0 | 14 | 1-2 |
| Large Shreth Hide | 8657 | Shreth Hide | Shreth Hide Pants | 3 | 0 | 18-23 | 1-3 |
| Skeleton's Skull | 3687 | Skull | The Silifi of the Crimson Stars, Health Potions | 11 | 13 | 10-48 | 1-5 |
| Gold Tumerok Insignia | 3695 | Tumerok Insignia | New: Gold Scarabs | 2 | 1 | 33-38 | 2-4 |
| Undead Femur bone | 19477 | Undead Leg | Pipe part (carving) | 2 | 3 | 14-31 | 1-4 |
| Undead Thighbone | 7041 | Undead Leg | Bone Handle | 8 | 8 | 14-42 | 1-5 |
| Dark Revenant Thighbone | 7045 | Undead Leg | Bone Handle | 2 | 0 | 50 | 4-7 |
| Small Ursuin Hide | 8674 | Ursuin Hide | Ursuin Hide Girth | 6 | 2 | 4-28 | 1-3 |
| Large Ursuin Hide | 8664 | Ursuin Hide | Ursuin Hide Coat | 2 | 0 | 29-35 | 1-4 |
| Ursuin Scalp | 8665 | Ursuin Hide | Ursuin Hide Helmet | 1 | 0 | 49 | 3-5 |
| Red Phyntos Wasp Wing | 3703 | Wasp Wing | New: elemental arrows, wing collection | 1 | 5 | 5-23 | 1-3 |
| Green Phyntos Wasp Wing | 3701 | Wasp Wing | New: elemental arrows, wing collection | 0 | 1 | 8 | 1 |
| Blue Phyntos Wasp Wing | 3699 | Wasp Wing | New: elemental arrows, wing collection | 7 | 0 | 11-27 | 1-3 |
| Mire Phyntos Wasp Wing | 3702 | Wasp Wing | New: elemental arrows, wing collection | 1 | 0 | 21 | 1-3 |
| Gold Phyntos Wasp Wing | 3700 | Wasp Wing | New: elemental arrows, wing collection | 1 | 1 | 23 | 1-3 |
| White Phyntos Wasp Wing | 7603 | Wasp Wing | New: elemental arrows, wing collection | 1 | 0 | 45 | 3-5 |
| Sickly Wisp Heart | 8668 | Wisp Heart | Essence Flicker | 4 | 2 | 10-50 | 1-7 |
| Pulsating Wisp Heart | 8666 | Wisp Heart | Essence Flare | 6 | 3 | 19-50 | 1-7 |

Across the whole list, 133 creatures get a swap. Of the "Add" creatures, 72 drop no generic trophy at all today.

Check these:

- **Third trophies.** Some "Add" creatures already drop two other generic trophies. Most are skeletons and mu-miyahs, which dropped Mnemosynes in retail. Recommended: skip those, so a monster keeps two trophies.
- **Wasp colours.** Custom blue and red wasps, such as the Blue Phyntos Hive Guard, drop their colour's wing too. Desert, Woodland, Forest, Tiofor, Sand and Swamp wasps keep the generic Wasp Wing.
- **Gromnie Hides** replace the Gromnie Wing, because there is no generic hide.
- **Gromnus variants** (Ash, Ebon, Rust, Sable and Swamp Gromnus) are custom creatures with no retail match. They could drop the same teeth and hides as their gromnies.

## 2. Merge into the generic trophy with the same name

The creatures already drop the generic one, or can. Only the turn-in or recipe has to accept it.

| Trophy | Retail WCID | Use the generic trophy takes over | Matching creatures |
|---|---|---|---|
| Armoredillo Hide | 4233 | Armoredillo Hide Breastplate | 2 |
| Auroch Horn | 266 | Auroch Horn Spear | 7 |
| Banderling Scalp | 3693 | Dull Gem or Health Potions | 17 |
| Drudge Charm | 3669 | Healing kits | 26 |
| Grievver Tibia | 19476 | Pipe part (carving) | 2 |
| Mattekar Hide | 4241 | Mattekar Hide Coat | 2 |
| Niffis Pearl | 10705 | Writ of Refuge | 2 |
| Niffis Shell | 10703 | Niffis Shell Helm, Horn of Vigilance | 1 |
| Olthoi Claw | 3679 | Olthoi Sword | 8 |
| Olthoi Ichor | 10864 | A crafting recipe (with item 10868) | 4 |
| Reedshark Hide | 4239 | Reedshark Hide Leggings | 10 |
| Sclavus Hide | 9258 | Snake Skin Coat | 7 |
| Sclavus Tongue | 7046 | Braided and twisted tongues | 9 |
| Shreth Hide | 8656 | Shreth Hide Shoes | 2 |
| Swamp Stone | 3694 | Swamp Gem or Health Potions | 13 |
| Ursuin Fang | 9261 | Fang Mace | 1 |

## New uses for the iconic trophies

These are proposals. They use items that already exist, so none needs a new reward item.

**Wasp wings: a mixed bundle of elemental arrows, at the Ivory Crafter.** The wings become fletching. Colour doesn't pick the element, because each colour comes from wasps of a different level, so some elements would only exist at low grades. Every wing gives some Fire, Frost, Acid and Lightning arrows, and its quality sets the grade. Daralet has seven grades of each (1052001-1052049).

| Quality | Grade | Bow skill needed |
|---|---|---|
| 1 | Basic | 125 |
| 2 | Quality | 175 |
| 3 | Greater | 200 |
| 4 | Deadly | 215 |
| 5 | Greater Deadly | 230 |
| 6 | Lethal | 250 |
| 7 and up | Top grade | 270 |

**Wasp wing collection: a one-time reward for all six colours.** This gives the colours a purpose of their own. Because they follow the wasps' levels, a set takes a character from the first wasps to level 45: Red (5), Green (8), Blue (11), Mire (21), Gold (23), White (45). **Decide:** the reward. It should be something to show off, such as a title or a wing-themed cloak.

**Rat tails: stamina potions, at the Leather Crafter.** Every colour and the generic Rat Tail give a stack of Daralet's stamina potions, with stronger potions at higher quality. This extends what the Black and Red tails gave in retail. The sausage recipe keeps working.

**Gold Tumerok Insignia: Gold Scarabs, at the Stone Collector.** The insignia is melted down, with more scarabs at higher quality.

**Golem hearts** each have a suggested reward in [trophy-crafter-rewards.md](trophy-crafter-rewards.md).

Stack sizes still need setting. A stack should be worth a little more to a player who uses it than the trophy's sale price.

## Overlap with crafting materials

Crafting materials (creature parts) and trophies are separate items, so recipes and turn-ins don't conflict. Wasps can already drop both a Wing Membrane (material) and a Wasp Wing (trophy). The problem is telling them apart, and more trophies make that worse.

- **Name:** done 2026-12-23. The Wing material is now **Wing Membrane** ("Torn Wing Membrane"), with the same WCIDs, so its 36 recipes still work.
- **Icon:** five materials share an icon with a trophy. They get new ones as part of this feature, below. The trophies keep their retail look.
- **Theme:** Woodworking already turns Wing Membranes into Flight Feathers, which add missile skill to a stack of ammunition. Wasp Wing trophies giving finished arrows doesn't conflict, since Flight Feathers can go on those arrows.

### New material icons

Staged 2026-12-23: the icons are dat iteration 30129, not built yet, and the 35 items point at them.

![Current and proposed icons](crafting-material-icons.png)

| Material | Clashes with | New icon | Number |
|---|---|---|---|
| Beast Hide | Sturdy Gromnie Hide | Rolled hide tied with cord | 0x060D70F5 |
| Animal Bone | Undead Thighbone | Pile of three bones | 0x060D70F6 |
| Beast Sinew | Large Lugian Sinew | Tied bundle of fibres | 0x060D70F7 |
| Spirit Residue | Generic Wisp Essence | Green ghostly wisps | 0x060D70F8 |
| Wing Membrane | White Phyntos Wasp Wing, generic Zefir Wing | Four veined wings | 0x060D70F9 |

- All five are original drawings, so they match no other item.
- **Release order:** players need dat 30129 before, or together with, the world-db change. Without it these items have no icon to show.
- All seven tiers of a material share one icon, with the tier number on top as now. That is 35 items.
- The other four materials (Meat, Chitin, Golem Rubble, Crystal Splinter) share no icon with a trophy and stay as they are.

## 3. No generic trophy to copy

| Retail trophy | From | Use today |
|---|---|---|
| Worker, Soldier and Eviscerator Pincer | Olthoi | Behdo Yii: jewelry, a token and a trade note |
| Olthoi Head, Eviscerator Head | Olthoi | Olthoi Hunter: Olthoi Helm |
| Olthoi Femur | Olthoi Soldier | Pincer Danta takes it |
| Vial of Organic Acid | Grievvers | Recipes, and Lilly of Glenden Wood for a trade note |
| Black Stone, Black Rock | Obsidian, Basalt and Magma Golems | Stone Collector: Obsidian Jewel, Obsidian Sphere |
| Basalt Blade | Basalt Golem | Collectors: Obsidian Axe |
| Banderling Head, Drudge Head | Banderlings, drudges | Masks, but no mask maker is placed in the world |

Recommended: bring these back as single items without quality, apart from the two heads for masks, which do nothing until a mask maker is placed.

## Not included

- Golem hearts have [their own plan](golem-heart-trophies.md) and follow the same rule.
- Retail trophies whose monster hasn't been converted, such as the Banderling Predator Scalp, Brass Gromnie Tooth and Plate Armoredillo Hide. Add them when the monster is.
- **Lich Skull (later).** It can become its own family (qualities 2-4) once it has an interesting reward, after the other trophies have theirs. Until then its one dropper, the Tortured Soul (level 30), drops the generic Skull. It drops the Lich Skull every time today, so check that rate when building.

## What it takes

**World-db** (most of the work)

1. Generate the 197 items from the retail ones.
2. Swap the generic drops for the retail trophy, quality for quality.
3. Add drops to the "Add" creatures you want included.
4. Give the crafters a row for each family. One row on the family's lowest quality covers every quality. Without one, the crafter answers with its row for the retail item.

**Server** (built)

`RetailTrophyFamilies` lists each family's WCIDs, qualities and generic trophy. To add a quality later, widen the range there and add the item.

- Drops round to the nearest quality that exists.
- Essences, sorting and the market treat each family as a trophy.
- Recipes accept any quality in place of the retail item. This includes the 16 same-name generics.
- NPCs answer a family with their retail rows if they have none for the new item. Generics don't do this, because the Olthoi Hunter still pays a 5,000 trade note for Olthoi Ichor. Give a same-name generic its own NPC row where you want one.

**Before the items ship, replace the pyreal rewards that would open up:** Wa Shi (5122) for rat tails, and the banner collectors (11809-11811) for the Gold Tumerok Insignia. The Black Hill Trophy Smith (24216) pays for hearts.

**Icons:** build and release dat 30129 with the world-db change. The rest is done.

**WCIDs:** 1070000-1070639, ten per family in the order of list 1. The block is unused in world-db and has no tab in the ID Tracking sheet yet. Record it when the items are made.

**Copies players already hold** keep working at the crafters, but won't sell to the Trophy Collector.

Suggested order: golem hearts first, since they prove the same server code, then list 1.
