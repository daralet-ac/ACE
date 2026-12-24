# Gearcrafting and tinker rework: test plan

What this covers: the Gearcrafting skill (skill 42) and Sigil Trinket gem tinkers and imbues, the 2026-12-19 tinker rework (every weapon, launcher, caster and armor salvage), the Mana Conversion Bonus buff, Gold and Silver drops, and the new Mattekar Hide with Reedshark's Run. Branch feature/gearcrafting in daralet-ACE and world-db. Design: gearcrafting.md, salvage-audit.md. Effects: `TinkerEffects`.

Each check has an ID, the steps, and what should happen. Record Pass, Fail (with what happened) or Blocked in the results table at the end.

## Setup

1. Client and server dat **iteration 30122**: `C:\ACE2\Dats\New\client_portal_30122.dat` over `C:\ACE2\Dats\client_portal.dat` and `C:\Turbine\Daralet (local)\client_portal.dat` (back up 30119 first), and `ITERATION_PORTAL` 30122 in `Config.js`.
2. Server built from feature/gearcrafting.
3. World db: import every world-db .sql changed on the branch (`git diff --name-only main -- '*.sql'` in world-db), including spell 6950, the Gearcrafting weenies (1069000, 1053999) and trainer Shirushi Ren 1010213 and the salvage stacks (all regenerated, plus Mattekar 1059720-1059729). Then `/clearcache`.
4. A developer character with free main-pack space.

**Item IDs.** Salvage stacks are `1059000 + material × 10 + (workmanship − 1)`; use Wk10 (the last digit 9) with `/ci <wcid> 100` so the units cover any item.

| Salvage | Wk10 stack | Salvage | Wk10 stack |
|---|---|---|---|
| Iron | 1059619 | Leather | 1059529 |
| Copper | 1059599 | Armoredillo Hide | 1059539 |
| Pyreal | 1059629 | Gromnie Hide | 1059549 |
| Brass | 1059579 | Reedshark Hide | 1059559 |
| Silver | 1059639 | Mattekar Hide | 1059729 |
| Steel | 1059649 | Linen | 1059049 |
| Bronze | 1059589 | Satin | 1059059 |
| Gold | 1059609 | Silk | 1059069 |
| Mahogany | 1059749 | Velvet | 1059079 |
| Pine | 1059769 | Wool | 1059089 |
| Oak | 1059759 | Green Garnet | 1059239 |
| Teak | 1059779 | Lavender Jade | 1059299 |
| Ebony | 1059739 | Malachite | 1059309 |
| Hematite | 1059259 | Amethyst | 1059129 |
| Tiger Eye | 1059429 | Opal | 1059339 |
| Bloodstone | 1059179 | Rose Quartz | 1059379 |
| Sapphire | 1059399 | Ruby | 1059389 |
| Amber | 1059119 | Diamond | 1059209 |

Loot to tinker, made with `/lootgen <wcid> 5` (tier 5, so it has workmanship and mods): Long Sword 351, Longbow 306, a war wand 31823, Chainmail Hauberk 71 (Heavy), Kite Shield 91 (Heavy shield), Studded Leather Breastplate 42 (Light), Buckler 44 (Light shield), Leather Cap 45 (Light), Gloves 121 and Cap 118 (Cloth), Sigil Trinkets 1050250 (Scarab) and 1050255 (Compass). Read stats with `/propertydump` on the item, before and after each tinker.

Tinker with `/usewith <salvage> on <item>` and answer the chance prompt. Each check uses a fresh item unless it says otherwise.

## A. Build and data (no client)

| ID | Check | Expected |
|---|---|---|
| A1 | `dotnet test apps/server-tests` | Everything passes except the five environment tests (DatabaseManager, WorldManager, CommandManager initialize; Sphere_CollideWithPoint; Sphere_SlideSphere). |
| A2 | Dat 30122 read back (skilldump `verify`, `matname`) | Iteration 30122; skill 42 Gearcrafting with icon 0x060D70CE; spells 6950 (category 880) and 6894 present; material 0x48 (the generic Wood slot) renamed "Mattekar_Hide" with icon 0x1A64; still 78 materials. |
| A3 | ace_world after import | Spell 6950, weenies 1069000, 1053999 and 1059720-1059729 exist; stack 1059553's Use text describes Run; 1010213 has the Gearcrafting trainer emotes and 1010086 is gone. |

## B. Skill and trainer

| ID | Steps | Expected |
|---|---|---|
| B1 | Open the skill panel | Gearcrafting listed as untrained, with the cog icon; trained cost 1000 / 1000 credits. |
| B2 | `/telepoi Hebian-to`, find Shirushi Ren, Sigil Tinkerer | The Sigil Dust trader; she now also teaches Gearcrafting. |
| B3 | `/use Shirushi Ren`, answer yes | Gearcrafting trained; gives the Gearcrafter's Recipe Book and the Gearcrafter's Toolkit. |
| B4 | With two trade skills already trained, `/use Shirushi Ren` | Refused: Gearcrafting counts toward the trade-skill limit. |
| B5 | Read the Recipe Book's tinkering page | Lists the seven gems with what each does. |
| B6 | Buy a Gearcrafting Gem of Forgetfulness from the Prismatic Golem and use it | Gearcrafting goes back to untrained. Retrain it for C. |

## C. Sigil Trinket tinkering (Gearcrafting)

| ID | Steps | Expected |
|---|---|---|
| C1 | `/lootgen 1050250 5`, propertydump | Has a workmanship and a gem material: Hematite, Tiger Eye or Bloodstone. |
| C2 | Salvage the trinket (Ust) | Gives salvage of its gem. |
| C3 | Hematite on a trinket | Chance prompt names Gearcrafting; on success the cooldown is 4% shorter (never under half the best roll of its pace). |
| C4 | Tiger Eye on a trinket | Trigger chance +5% (capped at 100%). |
| C5 | Bloodstone on a trinket that reserves a vital | Reserved vital 10% lower. |
| C6 | Bloodstone on a trinket that reserves nothing | Refused with a message; nothing used up. |
| C7 | Sapphire on a trinket not fully tinkered | Refused: "must be fully tinkered". |
| C8 | Tinker a trinket to its workmanship, then Sapphire | Imbued (Echo). A second imbue gem is refused: "already been imbued". |
| C9 | Trigger an Echo trinket many times | Some triggers say it "echoes, and is ready again!" and start no cooldown. |
| C10 | Ruby (Siphon), Amber (Lingering), Diamond (Desperation) on fully tinkered trinkets | Siphon refills the reserved vital on a trigger (half the share on a Fast trinket, double on a Long one); Lingering's buffs last 50% longer; Desperation doubles the trigger chance under 50% health. |
| C11 | Iron on a trinket; Hematite on a sword | Both refused with the "can only…" messages. |
| C12 | Count tinkers and units | At most workmanship tinkers; each uses the item's workmanship in units. |
| C13 | Scouring Stone on a tinkered, imbued trinket | Every gem tinker and the imbue are undone. |

## D. Weapons (Weaponsmithing), on Long Sword 351

Damage percentages are of the untinkered damage; Weapon Time steps are 2.5% of the base time (at least 1).

| ID | Salvage | Expected |
|---|---|---|
| D1 | Iron | Damage +7.5%, Weapon Time +2.5% (slower). |
| D2 | Copper | Damage +5%, Attack (WeaponOffense) +2.5%. |
| D3 | Pyreal | Damage +5%, Weapon Time −2.5%. |
| D4 | Brass | Damage +5%, Physical Defense +2.5%; skill used is Weaponsmithing. |
| D5 | Silver | Damage +5%, Magic Defense +2.5%. |
| D6 | Iron, Copper or Pyreal on Chainmail 71 | Refused. |

## E. Launchers (Woodworking), on Longbow 306

| ID | Salvage | Expected |
|---|---|---|
| E1 | Mahogany | Damage modifier +7.5% of the untinkered one, Weapon Time +2.5%. |
| E2 | Pine | Damage modifier +5%, Attack +2.5%. |
| E3 | Oak | Damage modifier +5%, Weapon Time −2.5%. |
| E4 | Teak | Damage modifier +5%, Physical Defense +2.5%. |
| E5 | Ebony | Damage modifier +5%, Magic Defense +2.5%. |

## F. Casters (Spellcrafting), on war wand 31823

| ID | Salvage | Expected |
|---|---|---|
| F1 | Green Garnet | Elemental Damage bonus +5%, War Magic mod +2.5%. |
| F2 | Lavender Jade | +5%, Life Magic mod +2.5%. |
| F3 | Malachite | +5%, Physical Defense +2.5%. |
| F4 | Amethyst | +5%, Magic Defense +2.5%. |
| F5 | Opal | +5%, Mana Conversion mod +2.5%. |
| F6 | Rose Quartz | Refused: no longer a tinker. |

## G. Heavy armor (Armorsmithing), on Chainmail Hauberk 71

Armor and Ward bonuses are of the untinkered values; the per-slot mods are 0.125% × the item's armor slots (read the slots from the result text).

| ID | Salvage | Expected |
|---|---|---|
| G1 | Steel | Armor and Ward +7.5%; ArmorResourcePenalty up 0.5% per slot. |
| G2 | Bronze | Armor and Ward +5%; Attack and Two-Handed per slot. |
| G3 | Bronze on Kite Shield 91 | Attack and Shield instead of Two-Handed. |
| G4 | Gold | Armor and Ward +5%; Perception and Health Regeneration per slot. |
| G5 | Brass | Armor and Ward +5%; Physical and Magic Defense per slot; skill used is Armorsmithing. |
| G6 | Silver | Armor and Ward +5%; Deception and Health Regeneration per slot. |
| G7 | Brass or Silver on Light armor 42 or Cloth 121 | Refused. |
| G8 | Steel, Bronze or Gold on Long Sword 351 | Refused. |

## H. Light armor (Leatherworking), on Studded Leather Breastplate 42

| ID | Salvage | Expected |
|---|---|---|
| H1 | Leather | Armor and Ward +7.5%; resource penalty +0.5% per slot. |
| H2 | Armoredillo Hide | Armor and Ward +5%; Attack and Dual Wield per slot. |
| H3 | Armoredillo Hide on Buckler 44 | Attack and Shield instead of Dual Wield. |
| H4 | Reedshark Hide | Armor and Ward +5%; **Run** 0.25% per slot, and no Perception or Stamina Regeneration. |
| H5 | Mattekar Hide | Armor and Ward +5%; Perception and Stamina Regeneration 0.125% per slot each. |
| H6 | Gromnie Hide | Armor and Ward +5%; Deception and Stamina Regeneration per slot. |
| H7 | A hide on Chainmail 71 or Gloves 121 | Refused. |

## I. Cloth armor (Weaving) and the Mana Conversion buff, on Gloves 121 and Cap 118

| ID | Steps | Expected |
|---|---|---|
| I1 | Linen | Armor and Ward +7.5%; resource penalty +0.5% per slot; works on an item with no penalty before. |
| I2 | Velvet | Armor and Ward +5%; War Magic and Mana Conversion per slot. |
| I3 | Silk | Armor and Ward +5%; Life Magic and Mana Conversion per slot. |
| I4 | Wool | Perception and Mana Regeneration per slot. |
| I5 | Satin | Deception and Mana Regeneration per slot. |
| I6 | Wear the Velvet gloves | The Mana Conversion Bonus enchantment appears (icon, name) and the Mana Conversion skill in the character panel rises by the mod. |
| I7 | Also wear the Silk cap | The buff grows to the sum of both items. |
| I8 | Take both off | The enchantment goes; the skill returns to its old value. |
| I9 | Wield a wand with a Mana Conversion mod | The wand's mod still applies when casting and isn't counted in the buff (armor, clothing and jewelry only). |

## J. Loot and salvage

| ID | Steps | Expected |
|---|---|---|
| J1 | `/lootgen 71 5` ×20 and melee weapons, jewelry | Some come out Gold or Silver. |
| J2 | `/lootgen 42 5` ×30 | Some come out Mattekar Hide; appraisal shows the material name "Mattekar Hide". |
| J3 | Salvage a Mattekar Hide item | Gives a Mattekar Hide salvage stack (1059720-1059729 by workmanship), with the Small Mattekar Hide overlay (0x06001A64) on the hide bag icon. |
| J4 | `/ci 1059723 10` twice | The stacks merge. |
| J5 | Put Mattekar salvage in the bank | Sorted with the other hides under Leatherworking. |
| J6 | Appraise each salvage stack used above | Its Use text matches what it does (Reedshark says Run, Mattekar Perception and Stamina Regeneration). |

## K. Regression

| ID | Steps | Expected |
|---|---|---|
| K1 | Scouring Stone on an item tinkered before the rework | Reverts to the untinkered stats. |
| K2 | Stabilization Device on a tinkered item | Keeps the tinkered gains. |
| K3 | Weaponsmithing and Armorsmithing Recipe Books | Each lists its five metals; Brass and Silver in both. Leatherworking's lists Mattekar Hide and Reedshark's Run. |
| K4 | Market site item search for Mattekar salvage | Listed as Armor salvage named MattekarHide. |
| L1 | Pass (Jeweler, Blacksmith); Armorer, Weaponsmith code only | Holtburg, 2026-12-20, dat 30123: Monyra the Jeweler (Miscellaneous) sells Sheet Metal Form, Medal Mold, Handle Mold, Mask Mold (2,000p each) and Lense Frame (25p), beside the Bezel Fragment and Intricate Carving Tool; no Smelting Pot. Sedor Wystan the Blacksmith sells the Smelting Pot (25p). Armorer and Weaponsmith lists are covered by GadgetsTests, not visited. |
| L2 | Pass | "You smelt the Lead Scarab in the Smelting Pot." ×5 → Smelting Pot of Lead stack of 5; "You smelt the Platinum Scarab in the Smelting Pot." → Smelting Pot of Platinum. Each craft used one pot and one scarab. |
| L3 | Pass | Pot of Lead on the Sheet Metal Form: "You successfully pour the molten scarab into the form and create sheet metal of lead." Toolkit on Lead Sheet Metal: "You successfully craft the sheet metal into a Lead Horn." Rough Leather on the Horn: "You successfully attach the leather strap to the lead horn, creating a Lead Horn of Leadership." Form and Toolkit kept. |
| L4 | Pass | Medal Mold ×2 → 2 Lead Medals (stacked); Sinew → Lead Medal of Vigor ("…with a stamina infused substance"), Torn Wing → Lead Medal of Intellect ("…mana infused substance"); Lense Frame on Cloudy Crystal Splinter → Framed Cloudy Lense, on the Lead Handle → Lead Lens; Faint Spirit Residue on the Lead Mask → Lead Mask of Guile. All molds kept; every gadget has Structure 10. |
| L5 | Pass | Stiff Leather on the Lead Horn: "The Stiff Leather cannot be used on the Lead Horn." |
| L6 | Pass | Solo: "You cast Horn of Leadership I on yourself"; max Health 99,999 → 100,003. Registry: spell 6895, category 609, 1800 s, +4. Horn Structure 10 → 9. |
| L7 | Pass | Right after the Horn, the Medal of Vigor: "You have used this item too recently". The Lens: "You cast Lens Sight I on yourself". The Mask of Guile right after the Lens: "used too recently" (the self group shares 10079). Cooldown registry entry 42846 = 32768 + 10078. |
| L8 | Not run | Needs two characters in a fellowship; the client forms fellowships only through its UI. GetTargets is not covered in game. |
| L9 | Pass | Medal of Intellect set to Structure 1 (`/setproperty`), cooldown cleared with `/dispel`: "You cast Medal of Intellect I on yourself" then "Your Lead Medal of Intellect is used up."; the item is gone from the shard. |
| L10 | Pass (by another route) | +Trader is level 999, so the Platinum Horn's UseRequiresLevel (100) was raised to 1000 on that copy: "You are not high enough level to use that!", and no charge was spent. Set back to 100. |
| L11 | Pass | `/castspell 6514` (Food - Max Health VII, category 810, +40) then the Platinum Horn (Horn of Leadership VII, 609, +28): max Health 99,999 → 100,039 → 100,067; both in the registry. |
| L6 (mana) | Pass | 2026-12-21 rebuild: fresh Platinum Horn and Platinum Medal of Vigor each spent 650 mana per use (10,000 → 9,350, GadgetManaCost 650). The first L6 run (10 charges) is above. |
| L9 (mana) | Pass | Lead Mask of Guile set to 50 mana (one use): it cast Mask of Guile I and said "Your Lead Mask of Guile is out of mana. Use a Mana Charge on it to refill it." After `/dispel`, the next use was refused with that line, nothing cast, and no cooldown entry (42846/42847) was saved. The gadget stayed. |
| L12 | Pass | Mana Charge (100) on the empty Mask: "The Mana Stone gives 100 points of mana to the Lead Mask of Guile. The Mana Stone is destroyed." It cast again: mana 100 → 50. No Leadership/Loyalty line for the Mask. |
| L13 | Pass (at the cap) | +Trader's Leadership is over 5,000 (god), so the 200 cap applies: "Your Leadership adds 14 to Horn of Leadership VII.", max Health 99,999 → 100,041 (28 + 14). Lower skill values are covered by GadgetsTests (SkillBonus). |
| L14 | Pass (at the cap) | Loyalty over 5,000 too: "Your Loyalty adds 14 to Medal of Vigor VII."; registry spell 6908 stat value 56 (42 + 14; since 2026-12-22 it's 42 + 21). Loyalty 150 wasn't set up. Another fellow's Loyalty (each target's own) needs a fellowship, as L8. |
| Scour coverage | Fixed | Asked for after C13: can every loot item be scoured? 164 WCIDs that the loot tables roll and that exist in ace_world had no recipe 10002 row: 120 melee weapons (the elemental and two-handed tables, plus Hatchet and other Legacy entries), 7 bows and 8 crossbows (the T5+ elemental and compound ones), the Javelin, 27 Olthoi armor pieces, the Olthoi shield and the Empyrean Over-robe. All added, so recipe 10002 now has 738 rows. No rollable gear WCID in ace_world is left out. Checked in game: an Oak Electric Compound Crossbow (31808) now gets the scour confirmation (declined, so it stays as rolled). |

## L. Gadgets

Needs dat 30123 on the client and the server, and the world-db gadget content. Character with Gearcrafting at 150+ (`/god` or trained and raised), level 100.

| # | Step | Expect |
|---|---|---|
| L1 | A Jeweler's shop, then a Blacksmith's, Armorer's and Weaponsmith's | Jeweler: Sheet Metal Form, Medal Mold, Handle Mold, Mask Mold and Lense Frame (no Smelting Pot). Each smith: Smelting Pot |
| L2 | Smelting Pot on a Lead Scarab, then on a Platinum Scarab | "You smelt the Lead Scarab in the Smelting Pot." → Smelting Pot of Lead (overlay 1); Platinum gives overlay 7 |
| L3 | Horn chain at grade 1: Pot of Lead on the Sheet Metal Form; Toolkit on the Lead Sheet Metal; Rough Leather on the Lead Horn | The form and the Toolkit stay; the last step makes a Lead Horn of Leadership |
| L4 | Medal, Lens and Mask chains at grade 1 (Frayed Beast Sinew, Torn Wing, Cloudy Crystal Splinter in a Lense Frame, Faint Spirit Residue) | Lead Medal of Vigor, Lead Medal of Intellect, Lead Lens, Lead Mask of Guile; the molds stay |
| L5 | A grade 2 material on a grade 1 intermediate (Stiff Leather on a Lead Horn) | No recipe: nothing happens |
| L6 | Use the Lead Horn solo (Leadership under 100) | Horn of Leadership I (+4 max Health) on you for 30 min; mana 500 → 450 |
| L7 | Use a Medal of Vigor right after | "You have used this item too recently" (shared cooldown 10078); a Lens still works (10079) |
| L8 | In a fellowship: one fellow next to you, one in another town; use a Horn, then the far fellow leaves the fellowship | Everyone gets it, wherever they are; chat says it reached 2 fellows. The one who leaves loses the buff, and gets it back with the time left on rejoining; the Horn's user keeps it on leaving |
| L9 | Use a gadget with exactly one use of mana left, then try again after the cooldown | The use works and says "Your … is out of mana. Use a Mana Charge on it to refill it."; the next try is refused with that line and no cooldown starts; the gadget stays |
| L10 | A level 20 character uses a Platinum gadget | Refused: level 100 required |
| L11 | Horn of Leadership VII with Food - Max Health VII | Both buffs stand (separate categories) |
| L12 | A Mana Charge on an empty gadget | The charge pours in (up to max mana); the gadget works again |
| L13 | Platinum Horn with Leadership 200 | +42 max Health (28 + 14); "Your Leadership adds 14 to Horn of Leadership VII." |
| L14 | Platinum Medal of Vigor with Loyalty 150 | +57 max Stamina (42 + 15); "Your Loyalty adds 15 to Medal of Vigor VII." |

## Results

| ID | Result | Notes |
|---|---|---|
| A1 | Pass | 1048 passed; only the five environment tests fail. Rerun after the Mattekar move to 0x48: same result. |
| A2 | Pass | Dat 30122 reads back as planned. With material 0x4E the client crashed entering the world ("OUT OF MEMORY"); after Mattekar moved to the unused Wood slot 0x48 (78 materials), +Trader logged in on 30122 with no crash (2026-12-20). |
| A3 | Pass | All 357 changed world-db .sql files imported with no failures. After the move, 1059780-1059789 were deleted and 1059720-1059729 imported (MaterialType 72). |
| B1, B5 | Partly run | B5: the book opens and page 1 reads "No Gearcrafting recipes are known yet…"; the tinkering page wasn't read (page buttons hidden behind another window). B1 (skill panel, cog icon) not checked. |
| B2-B4 | Pass | Trainer is now Shirushi Ren, Sigil Tinkerer (1010213), at `/teleloc E74E011E 77.6 60.5 32.01`; trains Gearcrafting, gives the book and toolkit, and refuses a third trade skill. Ai Ling (1010086) was removed. |
| B6 | Pass | Gem 1053561 untrains Gearcrafting (made with `/ci`, not bought). |
| B7 | Pass | Shirushi Ren keeps the trinket role: on Use, "I will take your unwanted sigil trinkets…" in both states, then the Gearcrafting line (trained) or the training pitch and Yes/No prompt (untrained); giving a Scarab asks "Trade in … for 50 Sigil Dust?" and pays 50 Sigil Dust. |
| C1 | Pass | All trinket types roll workmanship 5-7 and a gem material. Before the fix only Scarabs did: `/lootgen` only listed the three Scarab WCIDs as trinkets (SigilTrinketWcids, SigilTrinket.IsSigilTrinket), so a Compass, Puzzle Box or Top came out blank. Fixed 2026-12-20; real drops were never affected (CreateSigilTrinket mutates every type). |
| C3-C5, C7, C8, C12 | Pass | Prompt names Gearcrafting and asks for workmanship units (5 on a Wk5 Scarab). Hematite −0.5 s cooldown, Tiger Eye +0.05 trigger chance, Bloodstone ×0.9 on both reserved vitals. Sapphire refused until fully tinkered, then Echo; a second imbue gem says "already been imbued". |
| C11 | Pass | Both refused, but by the client-check layer ("Cannot use the Salvage Wk10 with the …" on screen) before the "can only…" chat message is reached. |
| C2, C6, C9, C10 | Not run | C6 needs a trinket that reserves no vital; none of the eight generated (Scarabs, Compass, Puzzle Box, Top) do. |
| C13 | Pass (after fix) | First run failed: "The Scouring Stone cannot be used on the Bloodstone Sigil Scarab of Artifice." Recipe 10002 had no cook_book rows for sigil trinkets. Added rows for all 18 (1050250-1050267) in world-db `10002 Scouring Stone (Untinkering).sql`. Rerun on Scarab 0x80000FBC (6 tinks, Echo imbue): "You have successfully reverted all of the tinkering"; cooldown 15.19 → 16.69, trigger chance −0.05, reservations ÷0.9, tinker count and imbue removed. |
| D1-D6 | Pass | Long Sword Wk6: Damage 300 → 382 (Iron +22, the others +15), Attack and Physical/Magic Defense mods +2.5%, Weapon Time +1 (Iron) and −1 (Pyreal); Brass prompt names Weaponsmithing. Iron on Chainmail refused. |
| E1-E5 | Pass | Longbow damage modifier 5.644 → 7.197: Mahogany +7.5% and each other wood +5% of the untinkered value; Attack, Physical and Magic Defense +2.5%; Weapon Time net 0. |
| F1-F6 | Pass | Wand: Elemental Damage and Restoration +5% each per gem; War, Life, Physical/Magic Defense and Mana Conversion mods +2.5%. Rose Quartz refused. |
| G1-G8 | Pass | Chainmail (4 slots) Armor 2538 → 3232, Ward 457 → 579, penalty +2%, per-slot mods +0.5%, 28 units a tinker (Wk7 × 4 slots). Kite Shield Bronze gives Attack and Shield. Brass on Light armor and Steel on the sword refused. |
| H1-H7 | Pass | Breastplate Armor 1557 → 1981; Run +0.25% from Reedshark only; Perception +0.125% from Mattekar only; Stamina Regeneration from Mattekar and Gromnie; Buckler gets Shield, not Dual Wield. Hides on Chainmail and cloth Gloves refused. |
| I1-I5 | Pass | Linen adds a 0.5% penalty to Gloves that had none; Velvet, Silk, Wool and Satin add their two mods at 0.125% per slot. An 11th tinker on the Wk10 Gloves is refused. |
| I6-I8 | Pass (after fix) | First run failed: wearing the gear made no Mana Conversion Bonus and wrecked the War Magic Bonus, because spell 6950 in dat 30121/30122 kept MetaSpellId 6854 (it was copied from War Magic Bonus), and the server takes Spell.Id from MetaSpellId. Fixed by patching that one field in `Dat Builder\Portal\30122\0E00000E.bin` and rebuilding 30122 (the old file is `client_portal_30122_badmeta.dat`); the bad registry row was deleted. Now: Gloves + Cap give Mana Conversion Bonus 6950 at +1.25% with War Magic Bonus 6854 separate; with both off (unequipped in the database, then relog) the bonuses are gone. Taking them off in the client UI was not checked. |
| J1 | Pass | 11 Chainmail, 6 Long Swords and 4 rings at tier 5 (rolls made while the pack was full never arrived) (/lootgen): Gold (60) on a Chainmail and a ring, Silver (63) on a Chainmail and a Long Sword. Every metal roll was a weapon or armor metal (57-64). |
| J2 | Pass | 10 Studded Leather Breastplates: 3 Mattekar Hide (72), the rest Leather, Armoredillo or Gromnie. The salvage message names it "Mattekar Hide Studded Leather Breastplate". |
| J3 | Pass | `/salvage` on two Wk6 Mattekar breastplates: "(W6 : 4 units)", the second "combined with Mattekar Hide Salvage". Stack 1059725 Wk6, MaterialType 72, overlay 0x06001A64, icon 0x06009255. The client didn't crash. |
| J4 | Pass | Two `/ci 1059723 10` stacks: "Combining this salvage will produce 20 units of workmanship 4" → one stack of 20. |
| J5 | Pass (code only) | BankCategory.SalvageKindOf: MattekarHide → Salvage.TinkeringTarget Leatherworking → BankCategory.Tailoring, the same as Leather, Armoredillo, Gromnie and Reedshark. Bank sort order uses GetSalvageBagSortKey, which puts Mattekar in the Hide group. Not done in a bank in game. |
| J6 | Pass (data only) | Use text (string 14): Reedshark 1059559 "…its Run modifier by 0.25% for each slot"; Mattekar 1059729 "…its Perception and Stamina Regeneration modifiers by 0.125% for each slot"; Leather, Armoredillo, Gromnie, Brass and Silver match their H and G results. Not appraised in the client. |
| K1 | Pass | Scouring Stone (1054003) on Platemail Hauberk 0x8000132E (5 tinks from before the rework): "You have successfully reverted all of the tinkering done to Pyreal Platemail Hauberk". |
| K2 | Pass (by another route), plan wording wrong | The Stabilizer can't meet a tinkered item: an unstable item refuses tinkers ("That item must be stable before it can be altered."), and a stable one is refused by the device ("no unstable resonance"). The keep-the-gains code (ClampSigilStatsToGenerationBounds) also runs after a Destabilizer roll, so that was tested instead: Destabilizing Device 2023186 on Scarab 0x80000FBF (3 tinks, cooldown part 1.5) re-rolled four stats and kept the tinker count and the 1.5 cooldown part. Side note (from before this branch, commit 93f0bc2cf): the chat lines are built before the clamp, so they can differ from what is stored (Mana Reservation "11.05%" said, 10.00% stored; Health "3.93%" said, 5.00% stored). |
| K3 | Pass (code only) | TinkeringGuide: Weaponsmithing lists Iron, Copper, Brass, Silver and Pyreal; Armorsmithing lists Steel, Bronze, Brass, Silver and Gold, with the Heavy armor text for Brass and Silver; Leatherworking lists Reedshark (Run) and Mattekar Hide (Perception and Stamina Regeneration). RecipeBookTests covers the Mattekar line. The books weren't read in the client. |
| K4 | Fail → fixed, not run live | MarketRepository.Items.cs still had the old ID: 72 was in the Woodworking weapon set (so Mattekar would list as Weapon salvage) and the armor set had 78 instead of 72. Fixed: weapon woods are 73-77 and the hides set has 72. The name map already said `[72] = "MattekarHide"`. The market site wasn't running, so there was no live search. |
