# Trophy gear

Status: 2026-12-23. Every item below is built, and tested on a local server but not with a game client. Balance comes later.

Crafters trade one trophy for an item whose strength follows the trophy's quality. The Mattekar Hide Shirts (2037010-2037019) already work this way: one item per quality, a special property that grows with quality, random stats on pickup, and no upgrades.

## Rules

- **One trophy gives one item**, at the trophy's tier.
- **The creature sets the tier.** Tier sets the wield requirement and the range the main stats roll in. The trophy's quality sets the luck.
- **Stats roll like quest gear**, the first time a player gets the item. That uses the existing quest item code.
- **No upgrades.** The items leave out the flag that Upgrade Kits look for. A better one takes a better trophy.
- **One special property per item**, always the same one, with a rating equal to the quality for each armor slot covered. Two properties are left to quest gear. They're the same properties jewels give. A property tied to a damage type only goes on a weapon that deals it: Skull-cracker needs a bludgeoning weapon.
- **No cantrips.** Most quest gear has them, and it can be upgraded, so it stays the better long-term item.
- **Bound like quest gear.** The trophies can still be traded.

## Tier and luck

The creature sets the tier. A trophy remembers the tier of whatever dropped it, and the gear made from it needs that tier's requirement to wield. The trophy's quality, compared with the usual drop at that tier, sets the prefix and how lucky the gear's rolls are.

| Creature level | Tier | Requirement | Flawed | No prefix | Superior | Exquisite | Peerless |
|---|---|---|---|---|---|---|---|
| 1-9 | 1 | 125 | | 1 (100%) | | | |
| 10-19 | 1 | 125 | | 1 (90%) | 2 (10%) | | |
| 20-29 | 2 | 175 | 1 (40%) | 2 (50%) | 3 (10%) | | |
| 30-39 | 3 | 200 | 2 (40%) | 3 (50%) | 4 (10%) | | |
| 40-49 | 4 | 215 | 3 (40%) | 4 (50%) | 5 (10%) | | |
| 50-74 | 5 | 230 | 4 (40%) | 5 (59%) | 6 (0.9%) | 7 (0.1%) | |
| 75-99 | 6 | 250 | 5 (40%) | 6 (59%) | 7 (0.9%) | 8 (0.1%) | |
| 100 (the cap) | 7 | 270 | 6 (40%) | 7 (50%) | 8 (9%) | 9 (0.9%) | 10 (0.1%) |

- **Luck** is the item's LootQualityMod: 0, 0.25, 0.6, 1.0 and 1.5. Flawed gets the odds of ordinary quest gear. In a test, the average roll was about a third of the way up the range for Flawed, 40% for no prefix, 56% for Superior and 68% for Exquisite.
- **The trophy's value, essence and property ratings** still follow its quality.
- **No gear needs 50 any more.** The Damaged items below are only used for their value and ratings.
- **Trophies without a tier**, such as ones players already have, count as the usual drop for their quality. Qualities 8-10 count as tier 7.
- **The item IDs didn't change.** Each family's items sit in ten IDs, one per old quality. The server picks the one with the right requirement. A family with nothing that high gives its best one.
- **Shirts** have no requirement, so only their rating and prefix change.
- **Names:** a trophy is named after the creature that dropped it: Lich Skull, Sandy Armoredillo Spine, Obsidian Golem Heart. The prefix goes in front, as in "Superior Lich Skull". The kind of creature is only written once. The description gives the trophy's type ("Trophy Type: Skull"), which crafters and essences go by.
- **Stacks:** only trophies from the same creature, tier and quality stack together.
- **Older trophies** have no creature, so they keep the plain name ("Skull").
- **Icons:** most creatures' trophies have their own look, from a retail icon or a recolour of the trophy's own. Ranks and ages of one creature share a look. The previews are [sheet 1](trophy-icons-1.png), [sheet 2](trophy-icons-2.png), [sheet 3](trophy-icons-3.png) and the [golem hearts](golem-heart-icons.png). The new icons are in portal dat iteration **30130**, which players need before or with the server. A new or renamed creature gets the usual icon until it's added to `TrophyCreatureIcons`.
- **Code:** `TrophyGrades`, `TrophyCreatureNames` and `TrophyCreatureIcons`.

The tables below were measured before this change, by item ID. Read each row by its requirement, not its quality.

## Example: Golem Jo and Golem Mace

Retail gave these for a Wood Heart and an Iron Heart. The current versions are fixed at 10 and 18 damage, with no wield requirement and no special properties. The new versions are separate items. The Black Hill Trophy Smith (24216) still gives the old ones for retail hearts, which no longer drop from golems that spawn.

Damage below comes from 4,000 rolls per quality through the server's own quest item code, with the built-in tinks included.

| Quality | Golem Jo | Golem Mace | Property rating |
|---|---|---|---|
| 1 | 8-10 | 8-10 | 1 |
| 2 | 15-19 | 15-19 | 2 |
| 3 | 28-38 | 28-39 | 3 |
| 4 | 55-73 | 56-77 | 4 |
| 5 | 116-154 | | 5 |

- **Golem Jo:** lightning damage and Astyrrian Rage (lightning).
- **Golem Mace:** lightning damage and Bravado (attack skill).
- Attack and defense bonuses also roll, up to 10% above the item's base.
- For comparison, a Good (6) Jo would roll 238-319, and a Peerless one 1,263-1,435.

## Example: Leather Crafter armor

All are light armor with a Coordination requirement. Each piece covers a different slot, so the whole set can be worn with the Mattekar Hide Shirt.

| Piece | IDs | Special property | Skill bonuses |
|---|---|---|---|
| Armoredillo Hide Breastplate | 1058040-1058049 | Swordsman's Bane | Physical defense, stamina regeneration |
| Reedshark Hide Leggings (2 slots) | 1058050-1058059 | Inferno's Bane | Run, attack |
| Snake Skin Boots | 1058060-1058069 | Olthoi's Bane | Run, deception |
| Shreth Hide Gauntlets | 1058070-1058079 | Astyrrian's Bane | Dual wield, attack |
| Ursuin Hide Girth | 1058080-1058089 | Gelidite's Bane | Health regeneration, stamina |

Armor and ward below come from 1,500 rolls of each item through the server's own code, tinks included. The leggings have the same armor and about twice the ward.

| Quality | Requirement | Armor | Ward per slot | Skill bonus per slot |
|---|---|---|---|---|
| 1 | 50 | 43-86 | 4-6 | 0.5-1.5% |
| 2 | 125 | 138-184 | 10-12 | 1-2% |
| 3 | 175 | 294-392 | 18-23 | 1.5-2.5% |
| 4 | 200 | 624-832 | 34-48 | 2-3% |
| 5 | 215 | 1,320-1,760 | 75-100 | 2.5-3.5% |
| 6 | 230 | 2,784-3,712 | 156-208 | 3-4% |
| 7 | 250 | 5,856-7,808 | 324-432 | 3.5-4.5% |
| 8 | 270 | 12,288-16,384 | 672-896 | 4-5% |
| 9 | 270 | 12,900-16,384 | 705-896 | 4.2-5% |
| 10 | 270 | 14,300-16,384 | 785-896 | 4.5-5% |

## Example: Ivory Crafter weapons

| Weapon | IDs | Trophy | Damage type | Requirement | Special property |
|---|---|---|---|---|---|
| Auroch Horn Spear | 1058090-1058099 | Auroch Horn | Lightning | Strength, Martial Weapons | Familiar Foe (defense skill) |
| Ash Tooth Dagger | 1058100-1058109 | Gromnie Tooth | Lightning | Coordination, Dagger | Sanguine Thirst (health on hit) |
| Ursuin Fang Mace | 1058110-1058119 | Ursuin Fang | Bludgeoning | Strength, Martial Weapons | Skull-cracker (bludgeoning) |
| Armoredillo Spine Axe | 1058120-1058129 | Armoredillo Spine | Cold | Strength, Martial Weapons | Hardened Fortification (physical damage taken) |

Looks and damage types come from the retail weapons. Retail had a lightning Spine Axe and a cold Fine Spine Axe; this one follows the cold one.

Damage below comes from 3,000 rolls of each item through the server's own code, tinks included. The number is the top of the weapon's damage range, which the client shows.

| Quality | Requirement | Spear | Dagger | Mace | Axe |
|---|---|---|---|---|---|
| 1 | 50 | 7-9 | 8-10 | 11-14 | 9-11 |
| 2 | 125 | 13-17 | 14-18 | 19-25 | 16-21 |
| 3 | 175 | 25-34 | 27-37 | 39-53 | 33-42 |
| 4 | 200 | 50-66 | 54-72 | 78-102 | 64-84 |
| 5 | 215 | 102-136 | 115-152 | 159-214 | 131-173 |
| 6 | 230 | 212-283 | 234-315 | 332-441 | 269-358 |
| 7 | 250 | 440-587 | 485-648 | 684-910 | 557-742 |
| 8 | 270 | 957-1,271 | 1,060-1,411 | 1,491-1,985 | 1,211-1,617 |
| 9 | 270 | 1,003-1,271 | 1,110-1,411 | 1,569-1,985 | 1,273-1,617 |
| 10 | 270 | 1,119-1,271 | 1,241-1,411 | 1,741-1,985 | 1,416-1,617 |

The mace's top damage is higher because it swings slower and its hits vary the most. The spear's varies the least.

### Bow, sword, staff and wand

| Weapon | IDs | Trophy | Damage type | Requirement | Special property |
|---|---|---|---|---|---|
| Mattekar Horn Bow | 1058130-1058139 | Mattekar Horn | From the arrow | Coordination, Bow | Vigor Siphon (stamina on hit) |
| Tusker Tusk Sword | 1058140-1058149 | Tusker Tusk | Slashing | Strength, Martial Weapons | Falcon's Gyre (slashing) |
| Grievver Tibia Staff | 1058150-1058159 | Grievver Tibia | Acid | Coordination, Staff | Devouring Mist (acid) |
| Old Bone Wand | 1058160-1058169 | Old Bone | Nether | Self, Life Magic | Ruthless Discernment (ward penetration) |

Retail had no crafted weapons for the horn, tusk and tibia, and only a dirk for a skeleton bone. The looks are borrowed: a Composite Bow, the burun Bone Sword, the Mite Queen's Staff and the Skull Wand. The bow's property doesn't depend on a damage type, because the arrow decides it.

From 2,500 rolls of each item, tinks included. The bow and wand numbers are multipliers.

| Quality | Requirement | Bow damage | Sword damage | Staff damage | Wand damage | Wand healing |
|---|---|---|---|---|---|---|
| 1 | 50 | 1.04-1.18 | 9-11 | 10-13 | 0.88-1.00 | 1.08-1.08 |
| 2 | 125 | 1.94-2.58 | 16-21 | 19-24 | 1.80-2.40 | 1.18-1.29 |
| 3 | 175 | 2.93-3.91 | 33-42 | 37-50 | 2.55-3.40 | 1.52-1.66 |
| 4 | 200 | 4.14-5.52 | 64-84 | 72-97 | 3.60-4.80 | 1.82-1.99 |
| 5 | 215 | 6.25-8.33 | 132-174 | 151-201 | 5.10-6.80 | 2.33-2.54 |
| 6 | 230 | 9.36-12.48 | 271-365 | 314-418 | 7.20-9.60 | 2.96-3.24 |
| 7 | 250 | 13.82-18.42 | 561-752 | 646-863 | 10.05-13.40 | 3.77-4.11 |
| 8 | 270 | 21.96-29.27 | 1,225-1,633 | 1,407-1,876 | 14.40-19.19 | 5.01-5.46 |
| 9 | 270 | 23.09-29.28 | 1,287-1,633 | 1,476-1,876 | 15.14-19.20 | 5.08-5.46 |
| 10 | 270 | 25.69-29.28 | 1,431-1,633 | 1,648-1,876 | 16.85-19.20 | 5.24-5.46 |

### Shield and helm

| Piece | IDs | Trophy | Requirement | Special property | Skill bonuses |
|---|---|---|---|---|---|
| Niffis Shell Shield | 1058170-1058179 | Niffis Shell | Strength | Swift Retribution (deflect blocked damage) | Shield, physical defense |
| Skeletal Helm | 1058180-1058189 | Skull | Coordination | Nullification (magic damage taken) | Magic defense, perception |

The shield is a small shield with the usual 10% resource penalty. The helm is light armor, so it completes the Leather Crafter's set. Both use the retail looks.

From 2,500 rolls of each item, tinks included. Shield armor rises by the same amount each tier instead of doubling, as it does on loot shields.

| Quality | Requirement | Shield armor | Shield skill bonuses | Helm armor | Helm skill bonuses | Ward, both |
|---|---|---|---|---|---|---|
| 1 | 50 | 43-86 | 0.5-1.5% | 43-86 | 1-3% | 4-6 |
| 2 | 125 | 138-184 | 1-2% | 138-184 | 2-4% | 10-12 |
| 3 | 175 | 245-294 | 1.5-2.5% | 294-392 | 3-5% | 18-23 |
| 4 | 200 | 364-416 | 2-3% | 624-832 | 4-6% | 34-48 |
| 5 | 215 | 495-550 | 2.5-3.5% | 1,320-1,760 | 5-7% | 75-100 |
| 6 | 230 | 638-696 | 3-4% | 2,784-3,704 | 6-8% | 156-208 |
| 7 | 250 | 793-854 | 3.5-4.5% | 5,856-7,800 | 7-9% | 324-432 |
| 8 | 270 | 960-1,024 | 4-5% | 12,288-16,374 | 8-10% | 672-896 |
| 9 | 270 | 966-1,024 | 4.2-5% | 12,917-16,373 | 8.3-10% | 705-896 |
| 10 | 270 | 988-1,024 | 4.5-5% | 14,369-16,384 | 9-10% | 785-896 |

## Example: Obsidian Scepter

Obsidian Heart, qualities 1-7 (1058190-1058196), from the Stone Collector. It is a war magic caster that deals fire damage and needs Self and War Magic. Its special property is Blazing Brand (fire damage). The look is the retail Fire Sceptre.

It isn't an Obsidian Axe because that already exists: 11982 is upgradeable quest gear made from a Basalt Blade.

From 2,500 rolls of each item, tinks included. Damage and healing are multipliers.

| Quality | Requirement | Damage | Healing | War Magic bonus |
|---|---|---|---|---|
| 1 | 50 | 0.95-1.07 | 1.00-1.00 | 8-18% |
| 2 | 125 | 1.94-2.58 | 1.06-1.12 | 10-20% |
| 3 | 175 | 2.93-3.91 | 1.19-1.25 | 11-21% |
| 4 | 200 | 4.14-5.52 | 1.33-1.40 | 12-22% |
| 5 | 215 | 6.25-8.33 | 1.49-1.57 | 14-24% |
| 6 | 230 | 9.36-12.48 | 1.67-1.76 | 15-25% |
| 7 | 250 | 13.82-18.40 | 1.87-1.97 | 17.5-27.5% |

## Pauldrons, bracers and robe

All three are at the Leather Crafter.

| Piece | IDs | Trophy | Requirement | Special property | Skill bonuses |
|---|---|---|---|---|---|
| Tusker Pelt Pauldrons | 1058200-1058209 | Tusker Pelt | Coordination | Toughness | Physical defense, attack |
| Mite Fur Bracers | 1058210-1058219 | Mite Fur | Coordination | Resistance (magic defense) | Magic defense, dual wield |
| Gossamer Robe (8 slots) | 1058220-1058229 | Zefir Gossamer | Self | Nullification (magic damage taken) | War magic, life magic, mana conversion |

The pauldrons and bracers are light armor and roll the same armor and ward as the other light pieces above. The robe is cloth and covers everything but the head and hands, so its rating is eight times the quality.

| Requirement | Robe armor | Robe ward |
|---|---|---|
| 125 | 129-172 | 78-104 |
| 175 | 273-366 | 165-219 |
| 200 | 582-775 | 344-460 |
| 215 | 1,236-1,643 | 716-957 |
| 230 | 2,610-3,480 | 1,494-1,990 |
| 250 | 5,491-7,311 | 3,109-4,138 |
| 270 | 11,520-15,348 | 6,448-8,587 |

## More weapons and a tank's shield

| Item | IDs | Trophy | Crafter | Requirement | Special property |
|---|---|---|---|---|---|
| Reedshark Fang Katar, piercing | 1058240-1058249 | Reedshark Fang | Ivory | Coordination, Unarmed Combat | Precision Strikes (piercing) |
| Shreth Tooth Atlatl | 1058250-1058259 | Shreth Tooth | Ivory | Coordination, Thrown Weapon | Blood Frenzy (more damage, at a cost in health) |
| Lugian Sinew Crossbow | 1058270-1058279 | Lugian Sinew | Ivory | Coordination, Bow | Vicious Reprisal (evade critical hits) |
| Glacial Greataxe, two-handed, cold | 1058300-1058307 | Glacial Heart | Stone | Strength, Martial Weapons | Bone-chiller (cold) |
| Tidal Orb | 1058310-1058315 | Water Heart | Stone | Self, Life Magic | Selfless Spirit (healing others) |
| Granite Shield, large | 1058290-1058295 | Granite Heart | Stone | Strength | Provocation (more threat) |

From 150 rolls of each item. The atlatl and crossbow numbers are multipliers. The orb rolls the same as the Old Bone Wand. The shield has the 15% resource penalty of a large shield.

| Requirement | Katar | Greataxe | Atlatl and crossbow | Granite Shield armor |
|---|---|---|---|---|
| 125 | 12-15 | 23-31 | 1.94-2.57 | 155-206 |
| 175 | 22-28 | 48-63 | 2.93-3.91 | 273-329 |
| 200 | 42-57 | 92-120 | 4.14-5.51 | 407-468 |
| 215 | 89-119 | 188-252 | 6.25-8.33 | 555-615 |
| 230 | 183-247 | 390-522 | 9.36-12.48 | 717-780 |
| 250 | 379-507 | 809-1,074 | 13.82-18.42 | |
| 270 | 835-1,108 | 1,756-2,344 | 21.96-29.26 | |

## Jewelry

Jewelry needs a character level instead of an attribute. Level 10 stands in for 125.

| Item | IDs | Trophy | Crafter | Special property |
|---|---|---|---|---|
| Wasp Wing Bracelet | 1058260-1058269 | Wasp Wing | Ivory | Clouded Vision (less threat) |
| Drudge Charm Necklace | 1058280-1058289 | Drudge Charm | Ivory | Prosperity (more pyreals) |
| Copper Bracelet | 1058320-1058324 | Copper Heart | Stone | Meticulous Magus (items use less mana) |
| Glass Ring | 1058330-1058334 | Sand Heart | Stone | Focused Mind (Focus) |
| Insignia Ring | 1058340-1058349 | Tumerok Insignia | Stone | Mighty Thews (Strength) |

| Tier | Level | Ring and bracelet ward | Necklace ward |
|---|---|---|---|
| 1 | 10 | 8-10 | 14-18 |
| 2 | 20 | 15-19 | 27-35 |
| 3 | 30 | 28-36 | 52-68 |
| 4 | 40 | 53-69 | 106-143 |
| 5 | 50 | 108-146 | 222-298 |
| 6 | 75 | 227-305 | 463-617 |
| 7 | 100 | 472-632 | 952-1,264 |

## Banderling Backpack

IDs 1058230-1058239, from a Banderling Scalp at the Leather Crafter. It holds 24 items plus 2 per quality, so 26 to 44, and has no requirement or special property. An ordinary pack holds 24. The crafter checks for a free pack slot. Its slots follow the trophy's quality, while its prefix follows the rank, as with shirts.

## Consumables

These use existing items and always give the same thing for a quality.

| Quality | Rat Tail (Leather) | Swamp Stone (Stone) | Mud Heart (Stone) |
|---|---|---|---|
| 1 | 1 Stamina Draught | 1 Health Draught | Crude Healing Kit |
| 2 | 4 Stamina Draughts | 4 Health Draughts | Plain Healing Kit |
| 3 | 5 Stamina Potions | 5 Health Potions | Good Healing Kit |
| 4 | 3 Stamina Tinctures | 3 Health Tinctures | Excellent Healing Kit |
| 5 | 5 Stamina Tinctures | 5 Health Tinctures | Peerless Healing Kit |
| 6 | 3 Stamina Elixirs | 3 Health Elixirs | |
| 7 | 5 Stamina Elixirs | 5 Health Elixirs | |
| 8 | 3 Stamina Tonics | 3 Health Tonics | |
| 9 | 4 Stamina Tonics | 4 Health Tonics | |
| 10 | 2 Stamina Philtres | 2 Health Philtres | |

## Item types

| Type | What quality changes | New items | Server work |
|---|---|---|---|
| Weapons and casters | Requirement, damage, property ratings | One per quality | None |
| Armor | Requirement, armor and ward, property ratings | One per quality | None |
| Clothing | Property ratings. Ward too, if it has a level requirement | One per quality | None |
| Jewelry | Level, ward, property ratings | One per quality | Done: tiers go by required level |
| Backpacks | Slots | One per quality | None |
| Consumables | A better grade, a bigger stack, or both | Usually none | None |
| Gadgets | Which of the seven grades, such as Horn of Leadership I-VII | Maybe none | Needs a look: do they fit with Gearcrafting, and can they be upgraded? |

## Keeping it un-upgradeable

A quest item stops being marked as unrolled once it rolls. The Destabilizer then only recognised it by its upgrade flag or a quest name, and trophy gear has neither. The `TrophyGear` property (bool 195) closes that gap. **Every trophy item needs it**, along with `MutableQuestItem`, and must leave out `UpgradeableQuestItem`. Shirts players already own are covered too.

## Trades

The crafter asks to confirm, checks for a free pack slot, checks the trophy is still there, then swaps the two. Without the pack check, a full pack cost the player the trophy. The shirt trades have the check too.

## Built

1. Golem Jo, qualities 1-5 (1058020-1058024), and Golem Mace, qualities 1-4 (1058030-1058033), from the Stone Collector (3921).
2. The five armor pieces above, and the Mattekar Hide Shirts (2037010-2037019), from the Leather Crafters (4213 and 4215).
3. The eight Ivory Crafter weapons above (1058090-1058169), from the Ivory Crafters (3925 and 3926).
4. The Niffis Shell Shield and Skeletal Helm above (1058170-1058189), from the same Ivory Crafters.
5. The Obsidian Scepter, qualities 1-7 (1058190-1058196), from the Stone Collector (3921).
6. The pauldrons, bracers, robe, weapons, shield, jewelry, backpack and consumables above (1058200-1058349).
7. Every item's vendor value equals its trophy's value.

What has been tested is in [trophy-test-plan.md](trophy-test-plan.md). The Gromnie Wing still has no item: the cloak is on hold.
