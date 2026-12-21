# Blacksmithing split and armor treatments (design)

Status: Phase 1 built and tested in game. Phase 2 (the skill split) is merged in daralet-ACE, world-db and the dat-editor (portal iteration 30116: the skill table with the retail Weapon Tinkering and Armor Tinkering icons, and the Armorsmithing and Weaving contracts; Mei, the Armorsmith 1010085, Armorsmith's Recipe Book 1053998, Armorsmithing Gem of Forgetfulness 1053560) and tested in game; crafting-test-plan.md lists the few checks left. It builds on [profession-crafts.md](profession-crafts.md), which is not released yet, so its crafts can still change without a migration.

## Goal

Every trade skill owns one kind of gear, and every craft asks the player to choose something.

| | Light | Cloth | Heavy |
|---|---|---|---|
| **Armor** | Leatherworking | Weaving | **Armorsmithing** (new) |

| | Melee and thrown | Missile launchers | Casters |
|---|---|---|---|
| **Weapons** | **Weaponsmithing** (was Blacksmithing) | Woodworking | Spellcrafting |

Jewelcrafting keeps jewelry. Cooking and Alchemy keep consumables.

## The skill split

**Weaponsmithing** keeps skill ID 28. That was retail Weapon Tinkering, so the Weapon Tinkering augmentation, cantrips and current Blacksmiths' XP stay with it.
- It tinkers melee weapons and thrown weapons (`WeenieType.Missile`). Thrown weapons stay here because they use melee-style damage and Strength.
- It makes Sharpening Stones and Weight Stones.

**Armorsmithing** gets a new skill ID.
- It tinkers heavy armor (`ArmorWeightClass` 4) and does the heavy-armor imbues.
- It makes Armor Reinforcement and Tempering Compound (below).

Setup follows the Tailoring split ([leatherworking-weaving.md](leatherworking-weaving.md)):
- **Skill ID: 17** (retail Spellcraft, never implemented and referenced nowhere in the server). Retail's Arms and Armor Repair was 26, which Weaving already has. 25 (Awareness) was rejected: `SkillTable.AddRetiredSkills` injects a stub for it at load, so a real dat entry would collide. It needs a portal.dat SkillTable entry with costs 1000/1000, trainer-only like every trade skill.
- **Trainers (Hebian-to):** Chen, the Tinker (1010008) already stands in the Weaponsmith building and becomes the Master Weaponsmith. The new Mei, the Armorsmith (1010085) stands beside Rayyib al-Afij the Armorer and is the Master Armorsmith. Each points players to the other. Both give the Smithing Hammer on training, and give another to a trained player who has lost it.
- **Migration:** a character with Blacksmithing Trained or Specialized gets Armorsmithing at the same class and XP on first login, tracked by a new `PropertyBool`. Their `TradeSkill` count goes up by one (capped at 2), and they keep all their trade skills as a grandfathered case.
- **Augmentation:** the Weapon Tinkering augmentation specializes both skills, the same way the Armor Tinkering augmentation covers Leatherworking and Weaving.
- **Everything else that names Blacksmithing:**
  - code: `TinkeringSkills`, `IsTradeSkill`, `AugSpecSkills`, the can't-raise message in `Player_Skills`, `Salvage.CheckTinkerType`, imbue skill routing, `BankCategory`;
  - content: Recipe Books, a Gem of Forgetfulness for the new skill;
  - website: planner, tinkering calculator, skill guide.
- **Shared tool:** both skills use the Smithing Hammer. Recipes pick the skill, and the server allows one recipe per (tool, salvage) pair, so the metals are split between Armorsmithing's two crafts and the stones go to Weaponsmithing:
  - Armor Reinforcement: all 8 metals (Tempering Compound is made from Chitin instead, see below)
  - Sharpening Stone: granite, sandstone, obsidian. Weight Stone: alabaster, marble, serpentine.

## Two slots per item: one permanent modification and one timed treatment

Each piece of gear has two craft slots:

1. **Modification: permanent, one per item.** This is the item's build choice. Applying a different one asks first, then replaces it. The old one is lost.
2. **Treatment: lasts 1 hour, one per item.** This is the situational choice. Applying a different one asks first, then replaces it. Applying the same one refreshes the hour.

This is what limits stacking. An item can never carry two modifications or two treatments, so every item involves two decisions:
- A melee weapon picks a speed or damage style and a damage type.
- A proc weapon picks physical damage (stone) or spell damage (oil).
- Armor picks armor, ward or resource cost, and which damage types to cover this hour.

Modifications create demand whenever players upgrade gear. Treatments create demand every hour.

### Weapons

| Gear | Modification (permanent, choose one) | Treatment (1 hour, choose one) |
|---|---|---|
| Melee | Balanced Grip or Weighted Grip (Woodworking) | Sharpening or Weight Stone (Weaponsmithing) |
| Melee with a proc spell | Balanced or Weighted Grip | a stone **or** Arcane Oil (Spellcrafting) |
| Thrown | Balanced or Weighted Grip | Sharpening Stone (Weaponsmithing) |
| Missile launcher | Balanced or Weighted Grip | Arcane Oil if it has a proc; the arrows themselves take Ammo Sharpening |
| Caster | Lacquer (Woodworking) | Arcane Oil (Spellcrafting) |

Changes from the profession-crafts branch:
- **The Hafts become Balanced Grip and Weighted Grip, and fit melee, thrown and missile launchers.** "Haft" only describes melee weapons; every weapon has a grip. On missile weapons and thrown weapons the speed multiplier goes on the attack animation and the damage on missile damage, the same way as in `Player_Melee`.
- **The Grips and Lacquer become permanent.** A Grip changes how the weapon is built, so it makes more sense as a lasting change than as something that wears off.
  - The two Grips already share a slot. Now that slot is permanent.
  - Today Weighted gives less DPS than Balanced: 1.15 ÷ 1.111 ≈ ×1.035 against ×1.05. To make them an even trade, raise Weighted to about +17% damage at −10% speed, which is about ×1.05 DPS. Then Balanced means more, smaller hits and Weighted means fewer, bigger hits.
- **Stones and oil share one treatment slot.** Today a weapon can carry a stone and an oil at the same time.
- Ammo Sharpening is unchanged. It's applied to ammunition, not to the launcher.

### Armor

| Gear | Modification (permanent, choose one per piece) | Treatment (1 hour, choose one per piece) |
|---|---|---|
| Any armor | Armor Padding (Leatherworking), Armor Reinforcement (Armorsmithing) or Arcane Weave (Weaving): what exists today | Tempering Compound, Hide Dubbin or Fur Lining (below) |

The modifications are what exists today: one per item, `ArmorCraftApplied`.

## Armor treatments

| Skill | Treatment | 1 hour | Made from | WCIDs |
|---|---|---|---|---|
| Armorsmithing | Tempering Compound | +X% armor vs Slashing, Piercing, Bludgeoning | the Smithing Hammer used on Chitin (Brittle/plain/Hardened/Flawless), recipes 10442-10445 | 1052624-27 |
| Leatherworking | Hide Dubbin | +X% armor vs Acid, Cold | Tanner's Oil (1052676, sold by Tailors) used on leather (Rough/Cured/Supple/Fine), recipes 10438-10441; was leather on the Tanning Kit until 2026-12-17 | 1052628-31 |
| Weaving | Fur Lining | +X% armor vs Fire, Lightning | the Furrier's Kit used on fur (Coarse/plain/Thick/Lustrous), recipes 10446-10449 | 1052632-35 |

Built in Phase 3b. Armor Padding (10016-10019) moved to the Tanning Kit used on leather salvage, so leather on the kit makes Hide Dubbin. Fur on the Furrier's Kit still makes Woven Bandages.

("Insulated Armor Lining" is taken: recipe 10011, a Frigid Shard that adds Frigid Resistance. Hence Fur Lining.)

- Any treatment fits any armor, whatever its weight class. A heavy-armor wearer buying Hide Dubbin is the cross-trade we want.
- **Strength:** X starts at 10% of the armor's base protection level for each type: `ArmorModVsSlash` and so on, before tinkers and banes. Armorsmithing covers three physical types, which come up most, to balance its having only one other craft.
- **Quality:** the same four tiers as the other crafts (wield cap 125/200/230/270, workmanship 1-3/4-5/6-7/8-10, 5/10/15/20 units, difficulty 1/50/100/150).
- **Worn gear:** treatments go on worn armor. This works because protection is read from the armor on every hit (`Monster_Melee` reads `ArmorModVsSlash` from the item), so nothing is cached the way resource penalty is. It's stored as an expiring property, like the weapon treatments: one kind and one expiration time per item.
- **Using it on yourself:** applies the treatment to every worn armor piece that has an armor level and doesn't already carry a different treatment. It asks first, listing how many pieces it will cover and how many items it will use. It uses one item per piece, so treating a full suit costs the same as treating each piece by hand.
- **Appraisal** lists the treatment under Additional Properties, like an imbue, and its Property Description gives the damage types, bonus and time left. Changing a worn item's properties needs an object update to the client, or the client falls out of sync: the same lesson as the cooldown desync.
- **Stacking with Alchemy:** Alchemy's trophy protection potions raise the player's own resistance. Treatments raise the armor's protection against a damage type. Retail let protections and banes stack, so these stack too. Each slot is still one choice.

Weapon treatments (stones, oil) should also be usable on a wielded weapon, for the same reason.

## Material plan: creature parts for hourly crafts, salvage for permanent ones

> **Superseded 2026-12-17:** every craft is now made from crafting materials, and salvage is left to tinkering. Permanent modifications take the material tier squared, treatments and consumables one each, in seven grades. See docs/profession-crafts.md, "World-db content". The plan below is kept for history.

Hourly treatments and consumables are made from creature parts. Permanent modifications are made from salvage. Crafts that get bought every hour need a large supply that tinkering doesn't also want. Salvage is scarcer and tinkering competes for it, which is fine for something bought once per item.

| Profession | Creature part | Makes (hourly or consumable) | Salvage makes (permanent) |
|---|---|---|---|
| Cooking | Meat (exists) | Food | none |
| Alchemy | Bones (exists) | Potions | none |
| Leatherworking | Hides → leather (exists) | Hide Dubbin | Armor Padding, from leather salvage instead of tanned hides |
| Weaving | Hides → fur (exists) | Woven Bandages, Fur Lining | Arcane Weave |
| Armorsmithing | Chitin (olthoi, armoredillos, reedsharks, niffis) | Tempering Compound | Armor Reinforcement (all 8 metals again) |
| Weaponsmithing | Crystal Splinters (crystals, statues, idols) and Golem Rubble (golems, rockslides, Gear Knights, Enchanted Arms) | Sharpening Stones from Crystal Splinters, Weight Stones from Golem Rubble (no longer made from stone salvage) | none: Woodworking's Grips cover weapons |
| Spellcrafting | Spirit Residue (ghosts, wisps, elementals) | Arcane Oil (no longer made from gem salvage) | none |
| Woodworking | Beast Sinew (beasts) and Wings (zefirs, phyntos wasps) | none yet: they drop and sell; later Barbed Arrowheads and Flight Feathers (found recipes). Ammo Sharpening needs no material | Balanced or Weighted Grip, Lacquer |
| Jewelcrafting | none needed: gems already drop from salvaging and loot | none | Jewels |

This replaces the metal split above: the metals all go back to Reinforcement, and Tempering is made from Chitin.

- The new parts are generic drops by creature type, like Beast Hide: one line of items per profession, with wide drop pools. They were 4 qualities and are now 7 tiers (docs/profession-crafts.md, "Crafting materials"). They are not species trophies. Trophies like Lugian Sinew, Ectoplasm and Niffis Pearl already feed Cooking and Alchemy's trophy essences, and the professions shouldn't compete for the same drops.
### Which creatures drop which part (approved)

Today `CreateAnimalParts` ignores the creature: any death that rolls Animal Parts gets a random hide, meat or bone of its tier. Phase 3 works the new families into that same AnimalParts code rather than adding separate drop tables. `LootGenerationContext` gets the dying creature's `CreatureType`, a map from `CreatureType` to families replaces the fixed hide/meat/bone table in `AnimalPartsWcids`, and the roll picks one of the creature's families. Whether a creature drops parts at all, and how often, still comes from its death treasure profile, as now. Quality still comes from the tier, as now (Tattered/plain/Sturdy/Rugged and so on).

| Family | Profession | Creature types |
|---|---|---|
| Meat | Cooking | Tusker, Auroch, Cow, Mattekar, Ursuin, Rabbit (all kinds), Rat, Monouga, Shreth, Gromnie, Armoredillo, Reedshark, Shallows Shark, Burun, Chicken, Penguin, Niffis, Mukkir |
| Bones | Alchemy | Undead, Skeleton, plus every Meat creature |
| Beast Hide (→ leather or fur) | Leatherworking, Weaving | Tusker, Auroch, Cow, Mattekar, Ursuin, Rabbit, Rat, Monouga, Shreth, Gromnie, Burun, Mukkir, Margul |
| Chitin | Armorsmithing | Olthoi (all three types), Armoredillo, Reedshark, Shallows Shark, Niffis, Grievver, Chittick, Phyntos Wasp, Mite, Sclavus, Slithis, Remoran, Thrungus |
| Crystal Splinter | Weaponsmithing | Crystal, Statue, Idol |
| Golem Rubble | Weaponsmithing | Golem, Rockslide, Gear Knight, Enchanted Arms |
| Spirit Residue | Spellcrafting | Ghost, Apparition, Energy, Wisp, every Elemental (Fire, Frost, Lightning, Acid, plain) |
| Beast Sinew | Woodworking | Tusker, Auroch, Mattekar, Shreth, Monouga, Ursuin, Burun |
| Wings (Feathers until 2026-12-20; birds get a Feather family with the expansion) | Woodworking | Zefir, Phyntos Wasp |

- **No generated loot for the Crystal Splinter, Golem Rubble and Spirit Residue creatures.** Golems, crystals, statues and the other constructs, and ghosts, wisps and elementals, lose their generated loot; the server swaps their death treasure for the parts-only profile at death (treasure 10037: 1-3 parts of the creature's tier), so no weenies change. Golems keep their hearts and pyreal motes. Undead, Virindi and Shadows keep their generated loot and drop no Spirit Residue. (The names Ectoplasm and Lugian Sinew belong to existing trophies, hence Spirit Residue and Beast Sinew.)
- Humanoids (Drudge, Banderling, Mosswart, Lugian, Tumerok, Human and the like) drop no animal parts. They drop found recipes instead ([found-recipes.md](found-recipes.md)).
- A creature in several rows rolls among its families equally. For example, a Tusker rolls meat, bones, hide or Beast Sinew.
- Creature types not listed keep today's random hide, meat or bone until they're placed.
- **A bonus part for placed creatures that keep their loot.** Olthoi, mites, wasps, penguins, tuskers with normal loot and the like also roll one part of their tier on death, at the chance in the server property `creature_part_bonus_chance` (default 0.5). Creatures already on a parts-only treasure don't get it.

The new part items, four qualities each (low, normal, high, top), are 1052600-1052623:

| WCIDs | Items |
|---|---|
| 1052600-1052603 | Brittle Chitin, Chitin, Hardened Chitin, Flawless Chitin |
| 1052604-1052607 | Cloudy Crystal Splinter, Crystal Splinter, Clear Crystal Splinter, Flawless Crystal Splinter |
| 1052608-1052611 | Crumbling Golem Rubble, Golem Rubble, Dense Golem Rubble, Heavy Golem Rubble |
| 1052612-1052615 | Faint Spirit Residue, Spirit Residue, Potent Spirit Residue, Pure Spirit Residue |
| 1052616-1052619 | Frayed Beast Sinew, Beast Sinew, Tough Beast Sinew, Supple Beast Sinew |
| 1052620-1052623 | Torn Wing, Veined Wing, Shimmering Wing, Gossamer Wing (first Ragged Feather, Feather, Sleek Feather, Immaculate Feather) |

- **Selling parts:** every creature part is ItemType Useless, like trophies, and sells to the Trophy Collector (3920) at its value: 25 pyreals at tier 1, doubling each tier to 1,600 at tier 7. Parts have no TrophyQuality, so the bank still files them as animal parts and trophy packs and essences ignore them. The Leather Trader, Ivory Trader and Butcher (1010070-1010081, currency shops that traded parts for Boxed Trade Notes) are removed: 77 placements and 9 generator rows. The Tanning Kit, Furrier's Kit, Smithing Hammer and Spellcrafter's Mortar target Misc and Useless items (TargetType 1152). The Aluvian Ivory Collector (3925) and Leather Crafter (4213), which also bought parts for pyreals, are removed too (2026-12-17); their Gharundim and Sho counterparts (3926, 4214, 4215) stay for the retail trophy turn-ins. The Trophy Collector stands only in the three capitals, by design.

## Phases

Each phase is tested in-game before the next. The test plan is [crafting-test-plan.md](crafting-test-plan.md).

1. **Two slots for weapons** (on feature/profession-crafts, which hasn't shipped). The Hafts become permanent Balanced and Weighted Grips that fit melee, thrown and missile weapons. Lacquer becomes permanent. Stones and Arcane Oil share the 1-hour treatment slot.
2. **The Blacksmithing split.** Skill 17 Armorsmithing, Weaponsmithing on 28, migration, Hebian-to trainers, and the portal.dat SkillTable.
3. **Creature parts and armor treatments**, in two parts, each tested and merged on its own:
   - **3a, creature parts:** the new part families, drops by creature type, the loot changes, the single Animal Parts vendor, and moving recipes onto the new materials (Sharpening Stones from Crystal Splinters, Weight Stones from Golem Rubble, Arcane Oil from Spirit Residue; Reinforcement already took all 8 metals, since the metal split was never built). Beast Sinew and Feathers only drop and sell for now; their recipes come with the found-recipe arrow crafts (Barbed Arrowheads, Flight Feathers).
   - **3b, armor treatments:** Tempering Compound (from Chitin), Hide Dubbin and Fur Lining. Their strength starts at 10% of base protection and is a server property, so it can be tuned without a rebuild.
4. **The found-recipe system,** with the retail food and alchemy bundles ([found-recipes.md](found-recipes.md)).
5. **Unique crafts,** built in batches; see "Phase 5 build plan" in [found-recipes.md](found-recipes.md).

## Open questions

1. **The +X% value** of armor treatments: 10% is a guess and needs a combat check against `docs/combat-balance-model.py`.
