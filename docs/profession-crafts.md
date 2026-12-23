# Profession crafts

Each trade skill makes a tradeable item that anyone can use: no skill is needed to apply them, so a crafter can sell to everyone.

| Profession | Craft | Effect | Goes on |
|---|---|---|---|
| Leatherworking | Armor Padding | +5% of base armor level, −1% resource cost penalty per armor slot | armor with an armor level |
| Blacksmithing | Armor Reinforcement | +15% of base armor level, +1% resource cost penalty per armor slot | armor with an armor level |
| Weaving | Arcane Weave | +10% of base ward level | armor with ward |
| Weaving | Woven Bandage | unchanged (see [leatherworking-weaving.md](leatherworking-weaving.md)) | healing kits |
| Blacksmithing | Sharpening Stone / Weight Stone | +5% damage for 1 hour | slashing or piercing / bludgeoning melee weapons |
| Spellcrafting | Arcane Oil | +5% spell damage for 1 hour | casters, and melee or missile weapons with a proc spell |
| Woodworking | Ammo Sharpening | unchanged (+10% damage, 1000 arrows / 500 bolts and darts) | ammunition |
| Woodworking | Balanced Grip | +5% attack speed, permanent | melee, thrown and missile weapons |
| Woodworking | Weighted Grip | −10% attack speed, +17% damage, permanent | melee, thrown and missile weapons |
| Woodworking | Lacquer | −5% mana cost of spells cast with it, permanent | casters |

The resource cost penalty is `PropertyFloat.ArmorResourcePenalty`. It raises both stamina and mana costs, and Padding can take it below zero, which makes the armor lower both costs.

## Armor crafts (`ArmorPatch.cs`, WeenieType ArmorPatch 74)

`PropertyInt.ArmorCraftKind` (542) picks the craft: 1 Padding, 2 Reinforcement, 3 Weave. A patch without it is Padding, so the old Armor Reinforcements (1052540-43) became Armor Padding without a data change. Patches already applied to armor are left as they are.

- Armor takes only one of the three: `PropertyBool.ArmorCraftApplied` (138, was `ArmorPatchApplied`). The armor also records the kind in `ArmorCraftKind`.
- One per armor slot, as before. The quality sets the highest wield requirement the craft fits, from `PropertyInt.CraftMaxWieldReq` (541, was `ArmorPatchMaxWieldReq`): one cap per grade, 125 to 270 (see the grade table below). The armor's requirement is its attribute requirement, or its tier's requirement if it has none.
- Percentages are of the untinkered value (`BaseArmor`, `BaseWard`), rounded, and never less than 1. The resource penalty change is 1% × armor slots.
- The armor has to be unequipped, since the equipped-item cache holds its resource penalty.
- What the craft added is kept apart, so reverting tinkers keeps it: `ArmorPatchAmount` (Int 400) for armor level, `WardPatchAmount` (Int 543) for ward, and `ArmorResourcePenaltyPatch` (Float 209) for the penalty.
- Appraisal shows a negative penalty as "Reduction to Stamina/Mana usage".

## Weapon treatments (`WeaponTreatment.cs`, WeenieType WeaponTreatment 97)

`PropertyInt.WeaponTreatmentKind` (544) on the craft item picks it: 1 Sharpening Stone, 2 Weight Stone, 3 Arcane Oil, 4 Balanced Grip, 5 Weighted Grip, 6 Lacquer. `CraftMaxWieldReq` caps the weapon's wield requirement, using the same rule as armor. One is used per weapon.

A weapon has two slots, and each holds one craft at a time (see [blacksmithing-split.md](blacksmithing-split.md)):

- **Treatment (1 hour): a stone or Arcane Oil.** Stones set `PropertyFloat.WeaponStoneExpiration` (210) and Arcane Oil sets `ArcaneOilExpiration` (211), to now + 1 hour (unix time, real time). Applying one clears the other. Using the same kind again asks, then starts the hour over; using the other kind asks, then replaces it.
- **Modification (permanent): a Grip or Lacquer.** It's stored as `PropertyInt.WeaponModificationKind` (545). Fitting a different one asks, then replaces it (the old one is lost); fitting the same one is refused.
- Stones fit melee and thrown weapons (`WeenieType.Missile`), matched to the damage type, and multiply physical damage by 1.05 (`DamageModifiers.WeaponTreatment`). Arcane Oil fits casters and any melee, thrown or missile weapon with a proc spell, and multiplies spell projectile damage by 1.05 when the spell came from that caster or that weapon's proc (`SpellDamageModifiers.ArcaneOil`, read from `hit.Weapon`).
- Grips fit melee, thrown and missile weapons. The speed multiplier goes on the swing animation in `Player_Melee` and on the launch and reload animations in `Player_Missile`. The Weighted Grip's ×1.17 damage goes on `DamageModifiers.WeaponTreatment` with the stone, where `DamageEvent.Weapon` is the melee weapon, the launcher, or the wielded thrown stack. At ×0.90 speed that is about the same damage over time as a Balanced Grip (×1.053 vs ×1.05), in fewer, bigger hits.
- Lacquer multiplies the base mana cost of non-portal spells cast while that caster is wielded by 0.95 (`Creature.GetBaseManaCost`), after the armor penalty and the caster's own built-in spell cost.
- On a thrown weapon the craft sits on the wielded stack, so it covers every item in that stack.
- Appraisal shows each one with the time left.

## Jewelry imbues (`JewelryImbues.cs`)

The four gems that imbue both weapons and armor have effects of their own on rings, bracelets and necklaces, since combat reads weapon and armor imbues only from weapons and armor. One per piece, on a fully tinkered piece, with Jewelcrafting. Stored in `PropertyInt.JewelryImbue` (557), and taken off by a Scouring Stone. A piece that needs mana and has none does nothing.

| Gem | Imbue | Effect |
| --- | --- | --- |
| Black Opal | Resonance | The jewels socketed in this piece are 25% stronger. Every resonant piece counts. |
| Fire Opal | Afterglow | 1-hour food and potion buffs last 25% longer, if worn when they're used. |
| Sunstone | Second Wind | Dropping below 25% stamina restores 25% of the maximum, once every 5 minutes. |
| Tourmaline | Deep Well | The same for mana. |

- Afterglow, Second Wind and Deep Well count once, however many pieces have them.
- A jewel effect is a base amount, counted once, plus a bonus per quality. Resonance raises the base (once) and its own jewels' quality (`Creature.GetJewelEffectRating`).
- The two cooldowns are PropertyFloat 20060 and 20061 on the player, saved so logging out doesn't reset them.
- `Salvage.SetEphemeralValues` adds Jewelry to the gems' target types, so stacks from before this work too.

Jewelry tinks (`TinkerEffects.TinkerJewelry`): Carnelian (Attack), Lapis Lazuli (War and Life Magic), Onyx (Physical and Magic Defense), Citrine (Health, Stamina and Mana Regeneration) and Moonstone (Mana Conversion) each give +2% of the untinkered Ward and +0.125% to their modifiers, as an armor tink does per slot, a piece counting as one slot. White Jade gives +3% Ward alone.

## World-db content (feature/profession-crafts in world-db)

Every craft comes in seven grades, one per crafting material tier (2026-12-17; four until then). The grade sets the wield cap, the recipe's difficulty and the material it is made from. The four older WCIDs of each craft are grades 1, 3, 5 and 7, so items players hold keep their cap and name; grades 2, 4 and 6 are 1052716-1052754 (three per craft, in `CraftGrades` order). Every grade shows retail's Tier 1-7 icon overlay.

| Grade | plain | Refined | Superior | Superb | Exquisite | Grand | Masterwork |
|---|---|---|---|---|---|---|---|
| Material tier | 1 | 2 | 3 | 4 | 5 | 6 | 7 |
| Wield cap | 125 | 175 | 200 | 215 | 230 | 250 | 270 |
| Difficulty | 1 | 25 | 50 | 75 | 100 | 125 | 150 |
| Permanent mods use | 1 | 4 | 9 | 16 | 25 | 36 | 49 |
| Treatments and consumables use | 1 | 1 | 1 | 1 | 1 | 1 | 1 |

The caps follow the weapon wield requirement of the loot tier that drops each material tier. Permanent modifications take the tier squared from one stack; treatments and consumables take one. Each recipe makes one item. A failed recipe ruins the materials (and Tanner's Oil or Linen Thread).

No craft uses salvage any more (2026-12-17): salvage is for tinkering. The salvage recipes' IDs were reused for the material recipes. The Boxed Leather Salvage items (1052544-47) are left in place, unused, so any in inventories still load.

| Craft | Kind | Made from | Tool | Recipes (grades 1,3,5,7 / 2,4,6) |
|---|---|---|---|---|
| Armor Padding | permanent | Leather | Tanning Kit 1052552 | 10016-19 / 10624-26 |
| Woven Bandage | consumable | Fur | Linen Thread 1052677 (used up) | 10020-23 / 10627-29 |
| Armor Reinforcement | permanent | Chitin | Smithing Hammer 1052566 | 10406-09 / 10630-32 |
| Arcane Weave | permanent | Spirit Residue | Furrier's Kit 1052565 | 10418-21 / 10633-35 |
| Balanced Grip | permanent | Beast Sinew | Intricate Carving Tool 9295 | 10426-29 / 10636-38 |
| Weighted Grip | permanent | Animal Bone | Intricate Carving Tool | 10430-33 / 10639-41 |
| Lacquer | permanent | Crystal Splinter | Intricate Carving Tool | 10434-37 / 10642-44 |
| Hide Dubbin | treatment | Leather | Tanner's Oil 1052676 (used up) | 10438-41 / 10645-47 |
| Fur Lining | treatment | Fur | Furrier's Kit | 10446-49 / 10648-50 |
| Tempering Compound | treatment | Chitin | Spellcrafter's Mortar 1052567 | 10442-45 / 10608-10 |
| Sharpening Stone | treatment | Crystal Splinter | Smithing Hammer | 10410-13 / 10612-14 |
| Weight Stone | treatment | Golem Rubble | Smithing Hammer | 10414-17 / 10616-18 |
| Arcane Oil | treatment | Spirit Residue | Spellcrafter's Mortar | 10422-25 / 10620-22 |

The server allows one recipe per (tool, item) pair, so Tempering Compound moved from the Smithing Hammer to the Mortar when Armor Reinforcement took the hammer on chitin.

**Leather and fur** also have seven tiers: one Beast Hide makes one leather (Tanning Kit) or fur (Furrier's Kit) of the hide's tier. Leather: Rough, Stiff, Cured, Oiled, Supple, Burnished, Fine. Fur: Coarse, Shaggy, Fur, Dense, Thick, Plush, Lustrous. The new ones are 1052755-57 and 1052758-60; recipes 10012-15/10600-02 and 10028-31/10604-06.

**Healing kits** take the bandage of their own tier: Crude, Plain, Good, Excellent, Peerless, Treated and Plentiful kits take grades 1 to 7 (recipes 10024-27, 10032-34).

Chen (Master Blacksmith) gives the Smithing Hammer and Landrew (Master Spellcrafter) the Mortar, both when they train you and again if you lose it. The Carving Tool is sold by jewelers.

The Tanning Kit and Furrier's Kit were WeenieType 78 (RetainingChisel) instead of 44 (CraftTool), so using them ran the retaining code instead of their recipes. World-db now makes them CraftTools, and `RetainingChisel` falls back to the recipe system when the tool has a recipe for the target, for kits players already hold.

Recipe Books list the new recipes by skill with no changes.


## Food and potions: seven grades

The four older grades (1053936-1053971) are grades 1, 3, 5 and 7. Grades 2, 4 and 6 are new items 1064000-1064023, in the same order as the old ones: a bundle followed by its three consumables.

| Grade | Meat bundle | Distillate bundle | Potion | Food spells | Drink spells | Difficulty (Cooking / Alchemy) |
|---|---|---|---|---|---|---|
| 1 | Gristly | Weak | Draught | I | I | 1 / 1 |
| 2 | Stringy | Cloudy | Brew | II | II | 25 / 25 |
| 3 | (plain) | (plain) | Potion | III | III | 50 / 50 |
| 4 | Lean | Filtered | Philter | IV | IV | 75 / 75 |
| 5 | Tender | Clarified | Tonic | V | V | 100 / 100 |
| 6 | Marbled | Purified | Elixir | VI | VI | 125 / 125 |
| 7 | Choice | Pristine | Tincture | VII | VII | 150 / 150 |

- **Spells.** The grade spells are now numbered I-VII, like ordinary buffs, instead of the old cantrip-style words. The old ids 6511-6522 and 6673-6684 are grades 1, 3, 5 and 7; grades 2, 4 and 6 are 6870-6887. Food adds 10-40 maximum health or 15-60 maximum stamina or mana; drinks add 5%-20% regeneration. The spells live in the world-db spell table and in the portal dat (iteration 30118).
- **Recipes.** Hot Sauce (5795) or Brine (4755) on a meat bundle makes ten Pepper or Brined steaks; Health Oil (5333) or Stamina Oil (5335) on a distillate makes ten Health or Stamina potions. The recipe id is the output's WCID.
- **Trophy essences.** Essence variants of the new grades are 1064100-1065089 (food), 1065100-1066809 (potions) and 1066900-1067169 (Sudden food), laid out like the older blocks. `TrophyEssence` maps grades 2, 4 and 6 to base rows 12-20. The quality an essence needs from its target is: Q1 any grade, Q2 grade 2+, Q3-4 grade 3+, Q5 grade 4+, Q6 grade 5+, Q7 grade 6+, Q8-10 grade 7.
- **Vendors.** Grocers sell all three steaks and Healers all three potions; grade N is stocked from shop tier N - 1.

## Crafting materials: seven tiers (feature/ammo-crafting)

The creature parts are called crafting materials in game: their descriptions say so, and the bank lists them as "materials" (`/bank deposit materials`; "animal" still works). They stay apart from trophies. Trophies are species drops with a rolled 1-10 quality that feed Cooking and Alchemy essences; materials are generic drops whose tier is the creature's loot tier, and they feed the professions.

Each of the 9 families has seven items. Loot tiers 1 and 2 both drop tier 1; above that, loot tier N drops tier N - 1 (`AnimalPartsWcids.GetMaterialTier`). The four older items are tiers 1, 3, 5 and 7, so stacks players already hold keep making what they made; tiers 2, 4 and 6 are new (WCIDs 1052679-1052713, every fourth one skipped: those were tier-8 items, removed and freed in the sheet).

| Family | 1 | 2 | 3 | 4 | 5 | 6 | 7 |
|---|---|---|---|---|---|---|---|
| Loot tier (creature level) | 1-2 (1-19) | 3 (20-29) | 4 (30-39) | 5 (40-49) | 6 (50-74) | 7 (75-99) | 8 (100+) |
| Beast Hide | Tattered | Worn | Whole | Thick | Sturdy | Tough | Rugged |
| Animal Bone | Cracked | Chipped | Clean | Sound | Solid | Hefty | Pristine |
| Meat | Gristly | Stringy | Fresh | Lean | Tender | Marbled | Choice |
| Chitin | Brittle | Thin | Firm | Ridged | Hardened | Armored | Flawless |
| Crystal Splinter | Cloudy | Hazy | Pale | Bright | Clear | Gleaming | Flawless |
| Golem Rubble | Crumbling | Loose | Rough | Compact | Dense | Weighty | Heavy |
| Spirit Residue | Faint | Wispy | Dim | Lingering | Potent | Vivid | Pure |
| Beast Sinew | Frayed | Slack | Wiry | Taut | Tough | Corded | Supple |
| Wing Membrane | Torn | Creased | Veined | Translucent | Shimmering | Iridescent | Gossamer |

Values double each tier, 25 up to 1,600; the Trophy Collector buys them at value. It is the only buyer: the Aluvian Ivory Collector and Leather Crafter that paid pyreals for them are gone.**Craft values.** A made item is valued at the materials it took (vendors still won't buy them; the value shows on appraisal and in market listings). Permanent mods (Armor Padding, Armor Reinforcement, Arcane Weave, Balanced and Weighted Grips, Lacquer) are tier² × the tier's value, so 25 at grade 1 and 78,400 at grade 7. Treatments (Sharpening and Weight Stones, Arcane Oil, Tempering Compound, Fur Lining) are one material's value. Woven Bandages and Hide Dubbin add 10 for the Linen Thread or Tanner's Oil. Leather and fur carry the value of the hide they came from (25 up to 1,600). Like the materials, they are bonded (kept on death) but not attuned, so players can trade them and list them on the market; vendors don't buy them.

Each material shows its tier on its icon: IconOverlay (DataId 50) is retail's Tier 1-7 overlay, 0x06006C34-0x06006C3A (a white number with a coloured corner stripe, made for the Tier 1-7 loot crates). They are already in every client's portal.dat, so no dat change is needed. A family's tiers otherwise share one icon.

**Crafts.** Each material tier makes the craft grade of the same number (see "World-db content" above for the craft table). The materials' Use text lists every craft they make. Cooking and Alchemy also have seven grades: one part makes one bundle of its grade at the Campfire (1053935) or Alchemy Table (1053955). Their skill gate is the difficulty row, and they award 25 skill XP per tier.

Masterwork comes only from tier 7, which only loot-tier-8 creatures (level 100 and up) drop.

Golem Rubble also carves into arrowheads, one rubble per bundle, at the rubble's own tier (docs/ammo-crafting.md). Wings (dropped by Zefirs and Phyntos Wasps) were Feathers until 2026-12-20: same items and recipes, renamed. On 2026-12-23 they became Wing Membranes, to tell them apart from the wasp wing trophies. Birds get a Feather family with the expansion.

The Leatherworker's and Weaver's Recipe Books list 10600-10602 and 10604-10606 through their include lists; the other new recipes are listed by skill.

**Reagent Pack (1052715).** A named pack like the Salvage Crate and Trophy Pack: /sort, /bank deposit and /bank sort fill it first. It takes the crafting materials, the alchemy minerals, bases, infusions and oils, the dye plants, leather and fur, Tanner's Oil and Linen Thread, and the fletching parts (`CraftingReagents.IsReagent`); spell components and finished food and potions stay out. 60 slots, half burden, grows in the bank like a Trophy Pack. Provisioners and Shopkeepers sell it for 2,500. It reuses the Trophy Pack model and icon, green.
