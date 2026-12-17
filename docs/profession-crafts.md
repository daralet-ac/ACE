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
- One per armor slot, as before. The quality sets the highest wield requirement the craft fits, from `PropertyInt.CraftMaxWieldReq` (541, was `ArmorPatchMaxWieldReq`): Poor 125, normal 200, Quality 230, Exquisite 270. The armor's requirement is its attribute requirement, or its tier's requirement if it has none.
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

## World-db content (feature/profession-crafts in world-db)

Every craft comes in four qualities. The quality sets the wield cap and the recipe's difficulty and cost:

| Quality | Wield cap | Salvage workmanship | Units | Difficulty |
|---|---|---|---|---|
| (plain) | 125 | 1-3 | 5 | 1 |
| Superior | 200 | 4-5 | 10 | 50 |
| Exquisite | 230 | 6-7 | 15 | 100 |
| Masterwork | 270 | 8-10 | 20 | 150 |

The qualities were Poor, plain, Quality and Exquisite until 2026-12-17. They were renamed to match the found recipe bands; items made before the rename take the new name when they load (`CraftGrades`).

Salvage stacks have one WCID per material and workmanship (`SalvageStacks`), so a recipe's cook_book lists every material and workmanship it takes. The server allows one recipe per (tool, item) pair, so each tool splits its materials between its crafts.

| Craft | WCIDs | Recipes | Skill | Tool (used on the salvage) | Salvage |
|---|---|---|---|---|---|
| Armor Padding | 1052540-43 | 10016-19 | Leatherworking | Tanning Kit 1052552 (leather on the kit) | Rough/Cured/Supple/Fine Leather |
| Armor Reinforcement | 1052568-71 | 10406-09 | Blacksmithing | Smithing Hammer 1052566 | brass, bronze, copper, gold, iron, pyreal, silver, steel |
| Sharpening Stone | 1052572-75 | 10410-13 | Blacksmithing | Smithing Hammer | granite, sandstone, obsidian |
| Weight Stone | 1052576-79 | 10414-17 | Blacksmithing | Smithing Hammer | alabaster, marble, serpentine |
| Arcane Weave | 1052580-83 | 10418-21 | Weaving | Furrier's Kit 1052565 | linen, satin, silk, velvet, wool |
| Arcane Oil | 1052584-87 | 10422-25 | Spellcrafting | Spellcrafter's Mortar 1052567 | every gem |
| Balanced Grip | 1052588-91 | 10426-29 | Woodworking | Intricate Carving Tool 9295 | oak, pine, teak |
| Weighted Grip | 1052592-95 | 10430-33 | Woodworking | Intricate Carving Tool | ebony, mahogany |
| Lacquer | 1052596-99 | 10434-37 | Woodworking | Intricate Carving Tool | amber, jet |

Chen (Master Blacksmith) gives the Smithing Hammer and Landrew (Master Spellcrafter) the Mortar, both when they train you and again if you lose it. The Carving Tool is sold by jewelers. Arcane Weave uses cloth rather than fur, because fur on the Furrier's Kit already makes bandages.

The Tanning Kit and Furrier's Kit were WeenieType 78 (RetainingChisel) instead of 44 (CraftTool), so using them ran the retaining code instead of their recipes. World-db now makes them CraftTools, and `RetainingChisel` falls back to the recipe system when the tool has a recipe for the target, for kits players already hold.

Recipe Books list the new recipes by skill with no changes.
