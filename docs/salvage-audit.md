# Salvage material audit (2026-12-19)

Which salvage materials loot actually generates today, and which have no source. Made for Gearcrafting (which salvage should tinker Sigil Trinkets), but it covers every tinkering material.

## Method

A throwaway MSTest harness against the local world database and the 30119 dats rolled loot from every creature's death treasure profile: 192 profiles, 5 corpses for each creature weenie that uses the profile, 13,755 corpses in all. It counted each generated item by kind and by `MaterialType`.

Limits:
- Profiles are weighted by how many creature weenies use them, not by how often those creatures spawn or are killed.
- Only tiers 1-6 came up. No creature in the local database uses a tier 7 or 8 profile.
- It counts items, not salvage. How much salvage an item gives depends on its workmanship and value.
- Vendors, quest rewards and recipes aren't included; those are covered under "Other sources" below.

## Results (items per 1,000 corpses)

| Group | Materials | Each | Comes from |
|---|---|---|---|
| Metals | Bronze, Pyreal, Iron, Steel, Copper, Brass | 134-139 (≈103 each once Gold and Silver drop) | heavy armor (≈46), melee weapons (≈59), jewelry (≈22), shields (≈6), casters (≈3.5) |
| Hides | Reedshark, Armoredillo, Leather, Gromnie, Mattekar | 81-85 | light armor only; Mattekar is Daralet's, added 2026-12-20, in the unused generic Wood slot (MaterialType 0x48) because acclient stops at Teak (0x4D); name in dat iteration 30122 |
| Woods | Mahogany, Oak, Pine, Teak, Ebony | 65-75 | missile launchers (≈28), wood melee weapons (≈35), casters (≈4) |
| Cloth | Satin, Wool, Velvet, Linen, Silk | 43-48 | clothing (≈37), cloth armor (≈8) |
| Imbue gems | Sunstone, White Sapphire, Black Garnet, Red Garnet, Fire Opal, Black Opal, Jet, Tourmaline, Emerald, Imperial Topaz, Aquamarine | 7-11 | jewelry (25%), casters, gems |
| Spellcrafting gems | Amethyst, Green Garnet, Rose Quartz, Lavender Jade, Malachite, Opal | 6-8.5 | casters, gems |
| Other gems | 22 more, Moonstone and White Jade among them | 3-5 | gem items only |
| No material | dinnerware and art objects (`Unknown`) | 134 | — |
| **None at all** | Granite, Marble, Alabaster, Obsidian, Sandstone, Ivory, Ceramic, Porcelain | 0 | — |

Sigil Trinkets drop 13.2 per 1,000 corpses and have no material, so they give no salvage.

### Notes

- **Gold and Silver had tinkers and no supply.** No loot rolled either metal when this audit ran. They were never in the six-metal list, so this was not a deliberate removal. Both are now in `LootTables.DefaultMaterial[1]`, which spreads the same metal supply over eight metals (≈103 each).
- **No loot rolls a stone.** `LootTables.DefaultMaterial[3]` lists the stones, but `GetDefaultMaterialType` never reads it. That also leaves the Blacksmithing Sharpening Stone and Weight Stone recipes (10410-10417) with no salvage to use.
- **Ivory has no live source.** The Ivory Trader's Boxed Ivory Salvage (1052548-51) and the Bags of Ivory Salvage (1053006-10) exist, but nothing in world-db or the server creates or sells them.

## Other sources

- No vendor sells a salvage stack. The only salvage items on shop lists are the retail Salvage Crates and the book "On the Abilities of Salvaged Ivory".
- Recipes consume salvage; none were found that produce it.

## Tinker rework (2026-12-19)

After this audit the tinkers were reworked (`TinkerEffects`) so each skill has a set of single-purpose materials: every material gives its item kind's main bonus and one secondary, or a larger main bonus alone (the "pure" one). Each smithing skill has five metals: Brass and Silver are shared, Weaponsmithing on weapons and Armorsmithing on Heavy armor. Armor secondaries use only mods that armor kind's loot rolls.

| Skill | Main bonus | Materials and secondary |
|---|---|---|
| Weaponsmithing (melee, thrown) | +5% Damage | Iron +7.5% and 2.5% slower Weapon Time, Copper +2.5% Attack, Brass +2.5% Physical Defense, Silver +2.5% Magic Defense, Pyreal −2.5% Weapon Time |
| Woodworking (launchers) | +5% Damage modifier | Pine Attack, Oak Weapon Time, Teak Physical Defense, Ebony Magic Defense (2.5% each); Mahogany +7.5% and 2.5% slower Weapon Time |
| Spellcrafting (casters) | +5% Elemental Damage and Restoration | Green Garnet War Magic, Lavender Jade Life Magic, Malachite Physical Defense, Amethyst Magic Defense, Opal Mana Conversion (2.5% each). Rose Quartz has no tinker for now |
| Armorsmithing (Heavy) | +5% Armor and Ward | Steel +7.5% and no secondary, Bronze Attack and Two-Handed (or Shield), Brass Physical and Magic Defense, Silver Deception and Health Regeneration, Gold Perception and Health Regeneration |
| Leatherworking (Light) | +5% Armor and Ward | Leather +7.5% and no secondary, Armoredillo Attack and Dual Wield (or Shield), Reedshark Run (0.25% per slot, one mod so twice the pair rate), Mattekar Perception and Stamina Regeneration, Gromnie Deception and Stamina Regeneration |
| Weaving (Cloth) | +5% Armor and Ward | Linen +7.5% and no secondary, Velvet War Magic and Mana Conversion, Silk Life Magic and Mana Conversion, Wool Perception and Mana Regeneration, Satin Deception and Mana Regeneration |

Armor secondaries are per slot of coverage: 0.125% for each mod of a pair. Bronze and Armoredillo raise Shield instead of Two-Handed or Dual Wield on a shield or on an item that already has a Shield modifier. The pure tinkers cost something: Steel, Leather and Linen add 0.5% stamina/mana cost penalty per slot, Iron and Mahogany 2.5% Weapon Time (at least 1). Cloth Mana Conversion (loot or Velvet and Silk) counts from every equipped armor, clothing and jewelry piece through the Mana Conversion Bonus enchantment (spell 6950), not from the robe alone as before. Gearcrafting uses seven gems that had no tinker use (see gearcrafting.md). Items tinkered before the rework keep their stats; the Scouring Stone reverts them from their untinkered snapshot, as before.

Before the rework, all eight metals tinkered both weapons and heavy armor:

| Metal | Weapon | Armor |
|---|---|---|
| Iron | +7.5% Damage, +5% Weapon Time | +7.5% Armor, +0.25% Resource Penalty per slot |
| Steel | +0.5% Attack and Physical Defense | +5% Armor, +0.25% Health Regeneration per slot |
| Copper | +1% Attack | +0.25% Attack and Two-Handed Combat per slot |
| Bronze | +5% Damage, +0.5% Physical Defense | +5% Armor, +0.125% Physical Defense and Shield per slot |
| Brass | +1% Physical Defense | +0.25% Physical Defense and Shield per slot |
| Pyreal | +5% Damage, +0.5% Magic Defense | +3% Armor, +3% Ward |
| Gold | +5% Damage, +0.5% Attack | +5% Armor, +0.125% Attack and Two-Handed Combat per slot |
| Silver | +1% Magic Defense | +5% Ward, +0.25% Health Regeneration per slot |

Metals also feed Blacksmithing (Armor Reinforcement, 10406-10409).
