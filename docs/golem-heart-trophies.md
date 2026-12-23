# Golem heart trophies (pilot plan)

Status: 2026-12-23. The server code, the 46 hearts and their drops are built (see [Build steps](#build-steps)), but not tested in-game. Items marked **Decide** need an answer first; each has a recommendation.

## Goal

Bring back retail's species trophies with Daralet's quality system: a Water Golem drops a Water Golem Heart, with a quality level, stackable, and sellable to the Trophy Collector. Old quests and recipes accept every quality. All hearts make the same essence.

Golem hearts go first because golems have no generic trophy today, so nothing has to be migrated. If the pilot works, hides, wings and teeth reuse the same code.

## The hearts

Only creatures on the archetype system count, so 9 of the 16 retail hearts come back, in 46 items. Each heart gets ten reserved WCIDs (**1055750-1055839**), but only the qualities its golems can roll are created, as in [retail-trophy-families.md](retail-trophy-families.md#which-qualities-get-made). The range sits directly after the 65 generic trophies (1055100-1055749), so the existing stride-10 arithmetic in `TrophyWcids` still works. It is unused in world-db. The ID Tracking tab for 1055000-1055999 stops at 1055089 and doesn't list the generic trophies either, so record both when this is built.

| Quality 1 WCID | Heart | Retail WCID | Retail use | Golem levels | Qualities |
|---|---|---|---|---|---|
| 1055750 | Copper Heart | 3670 | Trophy Smith, carving, crate | 25-31 | 1-4 |
| 1055760 | Granite Heart | 3671 | Trophy Smith, carving, crate | 12-42 | 1-5 |
| 1055770 | Iron Heart | 3672 | Trophy Smith, carving, crate, Bandit Blade Hilt | 25-37 | 1-4 |
| 1055780 | Wood Heart | 3673 | Trophy Smith, carving, Tackle Master (Fishing Pole) | 14-47 | 1-5 |
| 1055790 | Obsidian Heart | 9324 | Trophy Smith, carving, crate | 26-51 | 1-7 |
| 1055800 | Mud Golem Heart | 11351 | Collectors and crafters, Trophy Smith | 14-48 | 1-5 |
| 1055810 | Sand Golem Heart | 11352 | Collectors and crafters | 10-39 | 1-4 |
| 1055820 | Water Golem Heart | 11354 | Collectors and crafters, Trophy Smith | 9-46 | 1-5 |
| 1055830 | Glacial Golem Heart | 23201 | Trophy Smith, carving | 28-51 | 1-7 |

Diamond, Coral, Elaniwood, Vapor, Platinum, Pyreal and Gold hearts only drop from golems that haven't been converted, so they wait until those are.

- "Trophy Smith" here is the Black Hill Trophy Smith (24216), not Daralet's (3932).
- "Carving" is the Intricate Carving Tool (9295), which makes keys and keyrings.
- "Crate" is the Golem Heart Crate chain (28500-28505, 28518), started by Captain K'rank.

Each item keeps its retail icon and name with the quality word in front ("Crude Water Golem Heart"). Everything else copies the generic trophies: type Useless, max stack 1000, burden 50, value 100 to 10,000. A script generates the SQL.

## Icons

Golems of different materials used to share nine heart icons. These 21 give every material its own. Titans and lords use their material's heart, and essences use their heart type's original icon.

![Golem heart icons](golem-heart-icons.png)

The icons are staged as portal dat iteration **30130**. Release that dat before or with the server, or these hearts show no icon. `TrophyCreatureIcons` maps each golem's name to its icon, so a renamed golem goes back to the plain one.

| Icon | Heart | Golems |
|---|---|---|
| 0x060D70FA | Corroded Copper | Corroded Copper Golem |
| 0x060D70FB | Verdigris Copper | Verdigris Copper Golem |
| 0x060D70FC | Conductive Copper | Conductive Copper Golem |
| 0x060D70FD | Limestone | Limestone Golem, Limestone Titan |
| 0x060D70FE | Feldspar | Feldspar Golem |
| 0x060D70FF | Dolomite | Dolomite Golem |
| 0x060D7100 | Ancient Granite | Ancient Granite Golem |
| 0x060D7101 | Rusted Iron | Rusted Iron Golem |
| 0x060D7102 | Magnetized Iron | Magnetized Iron Golem |
| 0x060D7103 | Pinewood | Pinewood Golem, Titan of the Pines |
| 0x060D7104 | Spruce | Spruce Golem, Sprucewood Titan |
| 0x060D7105 | Fir | Fir Golem, Firwood Titan |
| 0x060D7106 | Ironwood | Ironwood Golem, Ironwood Titan |
| 0x060D7107 | Magma | Unstable Magma Golem |
| 0x060D7108 | Basalt | Basalt Golem |
| 0x060D7109 | Silt | Silt Golem, Silt Lord |
| 0x060D710A | Sandstone | Sandstone Golem, Sandstone Titan |
| 0x060D710B | Dust | Dust Golem |
| 0x060D710C | Ice | Ice Golem, Ice Titan |
| 0x060D710D | Fractured Glacial | Fractured Glacial Golem |
| 0x060D710E | Frozen | Frozen Titan |

## Drops

Each golem gets one row per quality, naming the new hearts directly, like every other trophy drop. The odds come from `TrophyQualityChance`.

70 archetype golems drop a heart. Six of them already had a retail heart, which the quality hearts replace.

| Heart | Golems | Which |
|---|---|---|
| Copper | 7 | Copper, Conductive, Corroded, Verdigris, and Copper Titans |
| Granite | 12 | Granite, the Granite Golem Bruiser, Limestone, Feldspar, Dolomite, and their titans |
| Iron | 5 | Iron, Rusted, Magnetized, and the Iron Titan |
| Wood | 12 | Wood, Pinewood, Spruce, Fir, Ironwood, and their titans |
| Obsidian | 7 | Obsidian, Basalt, Magma, and the Obsidian Titan |
| Mud | 7 | Mud, Silt, the Mud Titan, and the two lords |
| Sand | 8 | Sand, Sandstone, Dust, and their titans |
| Water | 5 | Water |
| Glacial | 7 | Glacial, Fractured, Ice, and the Ice and Frozen Titans |

- Limestone, Feldspar, Dolomite, Basalt, Magma, Dust and Silt have no retail heart, so they use the closest match. Basalt dropped the Obsidian Heart in retail.
- The Stone and Overheated Titans, the Ancient Golems, and dungeon guards such as the Golem Caretaker are left out unless you want them in.
- Capstone golems, constructs and mists are left out of the pilot.

**Decided 2026-12-23: drop rates.**

| Golems | Hearts per kill |
|---|---|
| Ordinary (46) | 10% chance of one |
| Minor specials (3): Granite Golem Bruiser, Conductive Copper Golem, Basalt Golem | 25% chance of one |
| Bosses (21): every titan above, the Silt Lord, the Magnetized Iron Golem and the Lord of the Mud | Two guaranteed, each with its own quality roll |

Bosses match the other Boss Watchdog spawns, which guarantee both of their trophies.

Hearts are new income, since golems have no trophy now. Most monsters have two trophies at 10% each. Average sale value added per kill, before drop bonuses:

| Golem level | 5% | 10% | 20% (matches other monsters) |
|---|---|---|---|
| 1-9 | 5 | 10 | 20 |
| 10-19 | 7 | 13 | 26 |
| 20-29 | 17 | 33 | 66 |
| 30-39 | 39 | 77 | 154 |
| 40-49 | 71 | 141 | 282 |
| 50-74 | 108 | 215 | 430 |

The server used to lose track of where one drop set ends when odds were rounded or a bonus applied. `CreateList` now keeps the real boundaries, so the order of the sets doesn't matter. The boss drops need that fix.

## Essence

All 9 hearts make "Essence of \<Quality\> Golem Heart", with one shared icon.

**Decide: the effect.** Every current effect belongs to at least one of the 65 trophies. Two potion effects are finished in the code and data but no trophy makes them:

| Option | Effect | For | Against |
|---|---|---|---|
| **Armor Protection** (recommended) | +10 to +100 armor by quality, long duration, Alchemy | Fits golems. Spells and potion items exist | Puts a new defensive buff into play |
| Ward Protection | The ward equivalent | Also finished | Fits golems less well |
| Reuse an existing one, such as Bludgeoning Protection | Long duration, Alchemy | No balance risk | Adds nothing new |

Armor Protection has never been obtainable from a trophy, so check its top end (+100) against the combat balance pass before launch.

## Quests

NPCs keep their existing data. When a player hands over a quality heart, the server looks for a response to that heart's retail WCID. An NPC takes one from the stack, as it does now.

**Decide: rewards versus quality.** These NPCs take the item at once and pay a fixed retail reward, whatever the quality. That goes wrong in both directions:

- **Too little for good hearts.** The Black Hill Trophy Smith pays 900 pyreals for a Water Golem Heart. A Peerless one sells for 10,000.
- **Too much for bad ones.** The same NPC pays 5,000 for an Obsidian Heart. A quality 3 one sells for 900. Several turn-ins also give XP.

Decided 2026-12-23: pyreal rewards for trophies outside the Trophy Collector will be changed or removed, which settles the second problem for pyreals. [trophy-turn-ins.md](trophy-turn-ins.md) lists them all.

Still recommended for item rewards: a yes/no prompt when the heart is **Ordinary (quality 5) or better**, using the existing `Confirmation_Custom`.

**Decide: which NPCs matter.** 22 NPCs take hearts, but world-db only places nine of them, all where retail had them:

| NPC | Takes | Placed now |
|---|---|---|
| Tackle Master (23336) | Wood Heart, for a Fishing Pole | Yes, 6 places |
| Black Hill Trophy Smith (24216) | 8 of the 9 hearts (not Sand) | Yes, 1 place |
| 7 collectors and crafters (11343-11349) | Mud, Water, Sand | Yes, 1 place each |
| Stone Collector (3921) | The same 8, for pyreals or scarabs | No |
| Barnar the Tinker (7240) | Wood Heart, for a Crossbow Stock | No |
| Issk and Vincadi (24858, 24859) | Wood, Copper, Iron, Granite, Obsidian | No |

Decided 2026-12-23: the Stone Collector (3921) is the item turn-in for hearts, with one in each capital (Cragstone, Hebian-to, Zaikhal). Its retail pyreal rewards still need replacing with items. Hearts also sell at the Trophy Collector (3920). The Trophy Smith (3932) is going away.

## Recipes

If no recipe matches the quality heart, the server retries with its retail WCID. This covers all 18 heart recipes. Each uses one heart from the stack, on success or failure.

Quality doesn't change the result: a Damaged and a Peerless heart make the same keyring.

Tools must also be allowed to target type Useless:
- The Intricate Carving Tool already can.
- The four Golem Heart Crates that take these hearts (28500-28503) and the Unfinished Bandit Blade Hilt (8900) now can too.

## Hearts players already hold

Recommended: leave them alone. Retail hearts keep working in quests and recipes. They won't stack, make essences or gain a quality.

## Build steps

**Server (daralet-ACE)**, built except where noted
1. `TrophyWcids`: add the 9 base WCIDs, plus two lookups: heart to retail WCID, and heart to family.
2. Dropped: turning retail hearts in loot tables into quality hearts. World-db rows name the new hearts instead, so the server never drops an item that doesn't exist.
3. `WorldObject.HasGiveOrRefuseEmoteForItem`: try the item's own WCID, then the trophy base, then the retail WCID.
4. **Not built:** the turn-in prompt in `Player_Inventory`, which is still a decision.
5. `RecipeManager.GetRecipe`: the retail WCID fallback.
6. **Not built:** the shared heart essence in `TrophySolvent`, which waits for its effect. Until then hearts can't be made into essences.
7. Market API: add the 9 names to `TrophyTypeNames`. Check whether the website has its own copy.
8. Unit tests for the ID lookups, including that a held retail heart is not treated as a quality trophy.

**World data (daralet-world-db)**
1. Built: the 46 hearts.
2. Built: heart drops on the 70 golems.
3. Built: the crates and the hilt accept type Useless.
4. **Not built:** the Stone Collector's (3921) item rewards, which still need designing. He refuses hearts for now.
5. Done: the WCIDs are in the ID Tracking sheet.

Release the server change before or with the hearts. Without its drop fix, a bonus makes bosses drop the wrong number of hearts. On its own it changes no golem drops.

## Test list

- [ ] Golems at levels 9, 15, 25, 35 and 45 drop the right heart at the expected quality.
- [ ] Same heart and quality stacks. Different hearts, or different qualities, don't.
- [ ] The Trophy Collector buys them at value. `/sort`, the bank and a Trophy Pack treat them as trophies.
- [ ] A quality Water Golem Heart works at Ling Xiao and the Black Hill Trophy Smith, taking one from a stack.
- [ ] The prompt appears at quality 5 and up, and declining keeps the heart.
- [ ] A retail heart from before the change still works in the same quest and recipe.
- [ ] The carving tool, a crate, the hilt and the oil all accept a quality heart.
- [ ] Two different hearts of the same quality make the same essence, and it works on a potion.
- [ ] The market lists hearts under Trophy and filters by type.
