# Gearcrafting (design)

Status: design agreed 2026-12-18 (see "Decided" at the end). Built so far: the skill (step 1), trinket tinkering (step 2) and the gadgets (step 3, 2026-12-20), see "Built" at the end. Related: [profession-crafts.md](profession-crafts.md) (seven grades, crafting materials), [found-recipes.md](found-recipes.md) (found recipes and traits), [blacksmithing-split.md](blacksmithing-split.md) (how a trade skill is added).

## Idea

Gearcrafting is the 10th crafting skill. It owns two things nobody else does:

1. **Sigil Trinkets.** It tinkers them with salvage, the way the other tinkering skills tinker weapons, armor and jewelry.
2. **Gadgets.** Small devices you use from your pack, which buff your fellowship or yourself. They start from retail's Item Tinkering devices (Horns of Leadership, Lenses, Medals of Intellect and Vigor, Virindi Essences), rebalanced for Daralet.

Gadgets are tradeable, like every Daralet craft, so a Gearcrafter sells to everyone.

## The skill

| | |
|---|---|
| Name | Gearcrafting |
| Skill ID | **42**, retail's retired `Gearcraft` (`Skill.Gearcraft` in `Skill.cs`) |
| Cost | 1000 / 1000: trainer-only, like every trade skill |
| Formula | none (attr1 None, attr2 None, divisor 1), like the other Daralet trades. Retail Item Tinkering was (Focus + Coordination) / 2 |
| Bounds | 720-1500, like the tinkering skills |
| Category | Other, MinLevel Unusable (2), ChargenUse 1, LearnMod 1 |
| Description | `Lets you tinker Sigil Trinkets and build gadgets. Obtained via trainer NPC.` |

**Why 42.** It's the retail Gearcraft slot, so the name fits. It has no portal.dat SkillTable entry: the end-of-retail dat (iteration 2072) has none, and the Daralet dat (30119) has none. `SkillTable.AddRetiredSkills` doesn't inject it (it injects 25, 1, 3, 5, 9 and 11), so a new dat entry won't collide. Retail also left `PropertyInt.AugmentationSpecializeGearcraft` (293) and the `GearcraftMastery`/`GearcraftIneptitude` spell ids behind, which we can use (below).

**Icon.** Retail never shipped a Gearcraft skill icon: no portal.dat I could find (retail 2072, Timeline 30001, the Daralet dat) has an entry for skill 42. Retail Item Tinkering (0x0600209B) is already Jewelcrafting's. So we **make one**: a 20x20 R8G8B8 cog in the dark ring the four tinkering skills use (0x0600209A-D), in a new dat iteration with the next free 0x06 id. Retail's 32x32 spell icon for Item Tinkering (0x06001368) and "Gears Unwound" (0x06001387) can be the source to shrink and recolour.

**Wiring** (everything that lists the nine skills today):
- `Player_Skills`: `IsTradeSkill`, the static `PlayerSkills.Add`, the can't-raise message, `AugSpecSkills` and `IsSkillSpecializedViaAugmentation` (with `AugmentationSpecializeGearcraft`).
- `Player_Crafting.TinkeringSkills`, `Salvage.TinkeringTarget` / `CheckTinkerType`.
- `SkillAlterationDevice`, `VerifyPlayerSkillCredits`, `BankCategory` (a Gearcrafting bank category for its tool and parts), `ContractId` (a Gearcrafting contract, as Armorsmithing 376 and Weaving 377 got).
- Gem of Forgetfulness for Gearcrafting, Recipe Book (Gearcrafter's Recipe Book, `RecipeBookSkill` 42), found recipe word.
- Cantrips: the retail `GearcraftMastery` spells go to skill 42 (they're labelled "Item Tinkering" in `CasterSlotSpells`, which is Jewelcrafting's); **Open**: whether to give Gearcrafting cantrips at all now.
- The market API name table already says `[42] = "Gearcraft"`: rename to Gearcrafting.
- Website: planner, skill guide.

**Trainer:** a Master Gearcrafter in a town with a tinker theme. **Open:** where. The trainer hands out the bonded tool, as Chen hands out the Smithing Hammer.

**Tool:** the **Gearcrafter's Toolkit** (bonded, worth nothing), given on training and again if lost.

## Trinket tinkering

Gearcrafting tinkers and imbues Sigil Trinkets with **gems**: seven of the gems that had no tinker use (revised 2026-12-19; the first build used the stones). Three gems tinker, four imbue. None of them is used by a recipe; whole gems still carve into jewels, so a player picks between carving a gem and salvaging it.

### Workmanship and material

- **New trinkets:** loot generation rolls workmanship the way it does for other loot of that tier, and a material: one of the three tinker gems, at random. Salvaging a trinket gives back that gem, so trinkets feed their own tinkering.
- **Trinkets already in inventories** (and those built before the material was added) get both on first load, the workmanship rolled from the tier their level requirement says (`TrinketTinkering.MigrateGearcrafting`). Vendor and quest trinkets with no level requirement get neither and stay untinkerable.
- Workmanship sets the number of tinkers, exactly as `Salvage.UseObjectOnTarget` does for everything: at most `Workmanship` tinkers, `ItemWorkmanship` units per tinker, the same difficulty formula and failure handling.

### The stats

| Stat | Loot range | Which trinkets |
|---|---|---|
| Trigger chance | 50-75%, or 75-100% on Fast and Long | all |
| Cooldown | 5-10 s Fast, 10-20 s Standard, 20-40 s Long ([sigil-trinkets.md](sigil-trinkets.md)) | all |
| Reserved vital (health, stamina, mana) | 10-20%, halved for hybrid and for health | all |

### Tinker gems

| Gem | Effect per tinker | Fits |
|---|---|---|
| Hematite | −4% cooldown (of what it is now), floor half the best roll: 2.5, 5 or 10 s | all |
| Tiger Eye | +5% trigger chance (absolute), cap 100% | all |
| Bloodstone | reserved vitals ×0.90 (−10% of what it reserves now, each reserved vital) | trinkets that reserve a vital |

Bloodstone takes a share of the current reservation, so it never reaches zero and hybrid and health trinkets (half the reserve) aren't hit harder. Ten tinkers leave about 35% of the rolled reservation.

Intensity and reduction tinkers (Carnelian, Lapis Lazuli) were cut for now (2026-12-19); those trinkets' intensity and reduction stay as rolled.

### Imbue gems

One imbue per trinket, on a fully tinkered trinket, like weapon and armor imbues. Stored in `PropertyInt.SigilTrinketImbue` (554).

| Gem | Imbue | What it does |
|---|---|---|
| Sapphire | Echo | 25% chance that a trigger doesn't start the cooldown (Structure is still spent) |
| Ruby | Siphon | each trigger gives back the vitals the trinket reserves: the reserved share of each vital's maximum, halved on a Fast trinket and doubled on a Long one |
| Amber | Lingering | the spells the trinket casts last 50% longer (`Spell.SpellDurationMod`) |
| Diamond | Desperation | trigger chance doubled (cap 100%) while the wearer's health is under 50% |

Structure (the trinket's charges, refilled in mana fields) is unchanged.

### Rules in the code

- Tinkered amounts are stored apart from the rolled ones (one float per stat), so `RevertTinkeredStats` can undo them and `StabilizationDevice.ClampSigilStatsToGenerationBounds` clamps only the rolled part. A tinkered trinket may go past the loot range; that's the reward. The untinker also takes the imbue.
- `CheckTinkerType`: Gearcrafting tinkers `SigilTrinket` only, and trinkets take nothing but the seven gems. A gem that doesn't fit the trinket (Bloodstone on a trinket that reserves nothing, a second imbue) is refused with a message.

## Gadgets

### How they work

A gadget is a `Gem` with a new `PropertyInt GadgetKind` (555), used from the pack, the way combat-ability gems already dispatch on `CombatAbilityId`. Each has:
- **Mana** (changed 2026-12-21 from 10 charges): a gadget holds mana (`ItemCurMana`/`ItemMaxMana`) and each use spends `GadgetManaCost` (Int 556). It's made full and is never used up: when it's short a use it says "Your X is out of mana. Use a Mana Charge on it to refill it." Any charged mana stone pours into it, the way it fills any magic item. (An empty mana stone used on a gadget drains it and destroys it, as with any magic item.) Higher grades hold more and spend more:

| Grade | Max mana | Per use | Uses when full |
|---|---|---|---|
| 1 Lead | 500 | 50 | 10 |
| 2 Iron | 1,000 | 90 | 11 |
| 3 Copper | 2,000 | 160 | 12 |
| 4 Silver | 3,500 | 250 | 14 |
| 5 Gold | 5,000 | 350 | 14 |
| 6 Pyreal | 7,500 | 500 | 15 |
| 7 Platinum | 10,000 | 650 | 15 |

  At vendor prices (Greater Mana Charge 1,000 mana for 5,000p, Titan 10,000 for 25,000p) a use costs about 375p at Lead and 1,600-3,250p at Platinum.
- **Item text** (decided 2026-12-21): a device's Use text only says what it casts ("Use to cast Medal of Vigor V on your fellowship.", or "on yourself." for Masks and Lenses). Level, cooldown and stored mana have their own lines in the client; the server adds "Mana Cost: 350 per use" (`AppraiseInfo.SetGadgetManaCostUseText`; not `ItemManaCost`, because the client then claims Mana Conversion reduces it). The long description gives the effect and the Leadership or Loyalty bonus, with no grade.
- **Leadership and Loyalty** (decided 2026-12-21): the Horn adds the **user's** Leadership to its buff, the same for everyone it reaches; each Medal adds **each fellow's own** Loyalty to that fellow's buff. The bonus is up to half the base buff at 200 skill, and in proportion under that (rounded down): a Platinum Horn gives 28 + 14, a Platinum Medal 42 + 21 (the Medals' went up from 14 on 2026-12-22). It uses the current skill, so allegiance buffs to Leadership and Loyalty count. No allegiance means 0 and just the base buff. Lens and Mask have no bonus. Each target sees "Your Loyalty adds N to Medal of Vigor V." (or "<user>'s Leadership adds N …").
- **Cooldown:** two shared cooldown groups (decided 2026-12-20). The three fellowship gadgets share one and the two self gadgets share the other, so a player picks one of each: one vital for the fellowship, and Perception or Deception for themself. The group cooldown matches the 30-minute buff, so only one gadget per group runs at a time (fellowship mates can each bring a different one).
- **Grade:** seven grades, one per crafting material tier, as every craft. The grade sets the strength (like food spells I-VII), the material, the difficulty (1/25/50/75/100/125/150) and a use requirement of character level (the level of the loot tier that drops that material), so a low character can't run a Masterwork Horn.
- **Grade names** (decided 2026-12-20): the metals of the seven spell scarabs, as retail named its Horns and Medals (Bronze to Platinum), with Copper in Bronze's place and Lead and Iron added below (retail's Lens handles already used them): 1 Lead, 2 Iron, 3 Copper, 4 Silver, 5 Gold, 6 Pyreal, 7 Platinum ("Lead Horn of Leadership", "Platinum Medal of Vigor", "Gold Lens").
- **Fellowship gadgets** affect every fellowship member, wherever they are (decided 2026-12-22; it was 40 m), or only the user when not in a fellowship. Someone who leaves the fellowship, is dismissed or sees it disband loses the buffs of their fellows' gadgets; buffs from their own stay. Logging out counts as leaving, unless they're put back into a locked fellowship. Someone who joins gets the Horn and Medal buffs the members have, with the time those have left (`Gadgets.ShareActiveBuffs`).

### First gadgets (retail and Daralet side by side)

Retail scaled most of these by a skill that does something else in Daralet (Leadership and Loyalty are allegiance-only, 1000-credit skills here). Daralet scales them by grade instead.

| Gadget | Retail | Daralet (grade 1 → 7) | Duration | Made from |
|---|---|---|---|---|
| **Horn of Leadership** | Fellowship +2 to +10 max Health, by the user's Leadership | Fellowship +4 to +28 max Health (+4 per grade) | 30 min | Horn + **Leather** (see the chains) |
| **Medal of Vigor** | Fellowship +2 to +10 max Stamina, by Loyalty | Fellowship +6 to +42 max Stamina (+6 per grade) | 30 min | Medal + **Beast Sinew** |
| **Medal of Intellect** | Fellowship +2 to +10 max Mana, by Loyalty | Fellowship +6 to +42 max Mana (+6 per grade) | 30 min | Medal + **Wing Membrane** |
| **Mask of Guile** | none (new; replaces the Virindi Essence) | Self +5 to +35 Deception (+5 per grade) | 30 min | Mask + **Spirit Residue** |
| **Lens** | Assess-Creature-gated imperil-like cast on a creature | Self +5 to +35 Perception (+5 per grade) | 30 min | Handle + framed **Crystal Splinter** |

Why these numbers:
- Food already gives the eater +10 to +40 max health or +15 to +60 max stamina or mana. The fellowship gadgets are about 70% of food at the same grade, but cover the whole fellowship and stack with food (their own spell categories). One Horn at grade 7 for a full fellowship of 9 is +28 health for each.
- No Arcane Lore buff (decided 2026-12-20): the Mask of Guile gives Deception and the Lens Perception, both self only, sharing one cooldown. The Virindi Essence is saved for a later batch: retail made it from a Virindi trophy jewel, and Virindi don't appear at every tier.
- The Lens no longer debuffs a target (that overlapped Expose Physical Weakness); it is the Perception buff.

### The crafting chains (decided 2026-12-20)

Retail's recipes and items aren't in our world-db, but upstream ACE has them: [ACE-World-16PY-Patches](https://github.com/ACEmulator/ACE-World-16PY-Patches) `Database/Patches/4 CraftTable` 7599-7628 and 8426-8479, with the items under `9 WeenieDefaults` (41392-41425, 71007-71447). Daralet follows retail's chain for each gadget, swaps retail's last ingredient for a crafting material of the grade, and imports retail's items (names, icons) where they exist. Grades 1 and 2 (Lead, Iron) are new for every chain but the Lens.

**Shared first step.** Smelting Pot (1069006, sold by Blacksmiths, Armorers and Weaponsmiths, used up; a new item with retail's name: retail's Smelting Pot 5940 stays a quest item, given by Harlune in the Impious Temple, and its only recipe (36) is on Iron Ore, so it can't smelt scarabs) on a Scarab → **Smelting Pot of <Metal>** (retail 41437, 71434, 71428 and the rest; retail's "Smelting Pot of Bronze" becomes "of Copper"). Every scarab metal is already sold by spell component vendors.

| Gadget | Retail chain | Daralet chain |
|---|---|---|
| Horn of Leadership | Pot on Sheet Metal Form → Sheet Metal; Hammer on it → Horn; Leather Strap on it → Horn of Leadership | Same, with the **Gearcrafter's Toolkit** as the Hammer and **Leather** of the grade (Rough to Fine, tanned from Beast Hide) as the strap |
| Medal of Vigor | Pot on Medal Mold → Medal; Refining Polish (Stamina) on it | Pot on Medal Mold → <Metal> Medal; **Beast Sinew** on it |
| Medal of Intellect | Pot on Medal Mold → Medal; Refining Polish (Mana) on it | Same Medal; **Wing Membrane** on it |
| Lens | Pot on Handle Mold → Handle; Abrasive Polish on Unfinished Lense, Lense Frame on that → Framed Lense; Framed Lense on Handle | Pot on Handle Mold → <Metal> Handle; Lense Frame on a **Crystal Splinter** → Framed Lense of its tier; Framed Lense on Handle → <Metal> Lens |
| Mask of Guile | none | Pot on a new Mask Mold → <Metal> Mask; **Spirit Residue** on it |

- Tools kept on use: Sheet Metal Form, Medal Mold, Handle Mold, Mask Mold and the Toolkit. Used up: Smelting Pot, Lense Frame. Blacksmiths, Armorers and Weaponsmiths sell the Smelting Pot (smelting is metalwork, and the pot is bought for every craft); Jewelers sell the molds and the Lense Frame (`VendorBaseItems.JewelerItems`). Shirushi Ren is not a vendor, and Shirushi's Assistant sells for Sigil Dust.
- The material's tier must match the grade: each intermediate has one recipe per material of its own tier.
- Each step is a Gearcrafting check at the grade's difficulty (1/25/50/75/100/125/150). As in retail, a failed step loses its parts; the tools stay.
- Golem Rubble and Animal Bone aren't used.
- Counts: 12 items × 7 grades (pots, sheet metal, horns, medals, handles, framed lenses, masks and the 5 gadgets) = 84 items and 84 recipes, plus 6 tools and supplies.

**Broadcast text.** Retail's messages are kept, with its typos ("succesfully", "attatch") and copy-paste metals ("to the copper horn" on every Horn, "pour the Copper" on Gold Medals) fixed. New steps follow the same pattern.

| Step | Success | Failure |
|---|---|---|
| Pot on Scarab | You smelt the <Metal> Scarab in the Smelting Pot. | You fail to make a Smelting Pot of <Metal>. |
| Pot on Sheet Metal Form | You successfully pour the molten scarab into the form and create sheet metal of <metal>. | You fail to make the sheet metal. |
| Toolkit on Sheet Metal | You successfully craft the sheet metal into a <Metal> Horn. | You fail to make a <Metal> Horn, the material is destroyed. |
| Leather on Horn | You successfully attach the leather strap to the <metal> horn, creating a <Metal> Horn of Leadership. | You fail to attach the leather strap, the material is destroyed. |
| Pot on Medal Mold | You pour the <Metal> into the Medal Mold. | You fail to make the <metal> medal. |
| Beast Sinew on Medal | You polish the <Metal> Medal with a stamina infused substance. | You fail to polish the <Metal> Medal. |
| Wing Membrane on Medal | You polish the <Metal> Medal with a mana infused substance. | You fail to polish the <Metal> Medal. |
| Pot on Handle Mold | You pour the <Metal> into the Handle Mold. | You fail to make a <Metal> Handle. |
| Lense Frame on Crystal Splinter | You set the Lense in the Frame. | You fail to set the Lense in the Frame. |
| Framed Lense on Handle | You place the framed lense on the handle completing the examining device. | You fail to combine the framed lense and <metal> handle. |
| Pot on Mask Mold (new) | You pour the <Metal> into the Mask Mold. | You fail to make the <metal> mask. |
| Spirit Residue on Mask (new) | You rub the <Metal> Mask with a spectral residue, and its features begin to shift. | You fail to work the residue into the <Metal> Mask. |

### More gadget ideas (for later batches)

- **Virindi Essence:** retail's (Jeweler's Hand Saw on Sheet Metal → Setting; Lapping Plate on a Virindi trophy Jewel → Cut Gem; Cut Gem on Setting). Saved for a batch where it can need a real Virindi drop, at the tiers Virindi appear.
- **Pocket Forge:** repairs or refreshes the hourly treatment on one item (stone, oil, dubbin) by 15 minutes. Gives treatments a second buyer.
- **Lockpick Set** (retail Lockpicking moved to Lockpick 23): +X Lockpick for one use.
- **Wind-up Decoy:** monsters near you switch target to it for 5 s.
- **Trinket Winder:** resets a Sigil Trinket's cooldown once.
- **Salvage Sifter:** like the Gemcutter's Loupe, for stones.
- Found recipes: Gearcrafting's word would be **Blueprint**, with trait recipes for each gadget and unique gadgets in a later batch, like the other skills.

## IDs

All to be checked in ace_world and the ID Tracking sheets when building, and recorded there.

| What | Range |
|---|---|
| WCIDs | a new Items tab **Gearcrafting (1069000-1069999)**. Unique Crafts (1068000-1068999) is full of Phase 5; 1069xxx has no weenies in world-db |
| Items | Gearcrafter's Toolkit 1069000; tools and supplies 1069001-1069006; 12 × 7 grade items 1069010-1069126 (see Built); Gearcrafter's Recipe Book 1053999; Gearcrafting Gem of Forgetfulness 1053561 |
| Recipes | **10820-10903** (84: 12 steps × 7 grades) |
| Spells | **6895-6929** (5 gadgets × 7 grades), in world-db and the portal dat (iteration 30123) |
| Properties | Int 555 `GadgetKind` (554 went to `SigilTrinketImbue`); trinket tinker floats Float 214-216 (grep to confirm) |
| Dat | SkillTable entry 42 and the skill icon in iteration **30121** (30120 holds the batch 2 food SpellTable); the gadget spells in **30123**; the Mattekar salvage bag overlay `0x060D70CF` in **30124**; the Medal of Intellect icons `0x060D70D0`-`D4` in **30125**; the crafting item icons `0x060D70D5`-`F2` and readable grade numbers in **30126** |

## Build order

1. **Skill:** dat entry and icon, ID 42 wiring, trainer, Toolkit, Recipe Book, Gem of Forgetfulness, contract.
2. **Trinket tinkering:** workmanship and material on trinkets, gem tinkers and imbues, migration.
3. **Gadgets:** the retail-style chains, the five gadgets in seven grades, their spells, `GadgetKind` dispatch, fellowship casting.
4. Tests (`server-tests`), crafting-test-plan lines, Tinkering Guide, website.

## Decided (2026-12-18)

1. **Trinket salvage: the stones** (replaced by gems on 2026-12-19, see Trinket tinkering).
2. **Existing trinkets** get a workmanship and material once, on first load (rolled from their tier band, tracked by a `PropertyBool`), so they can be tinkered too.
3. **Gadget numbers** as in the table: fellowship buffs at about 70% of food for 30 minutes, Virindi Essence +5 Arcane Lore per grade, Lens 2% armor per grade. 10 charges each, 5-minute cooldown per family. (Revised 2026-12-20: Mask of Guile for Deception, Lens for Perception, two shared cooldown groups, retail-style chains; see Gadgets.) Tune after in-game testing.
4. **The Lens is in the first batch** (five gadgets).
5. **Trainer:** the Master Gearcrafter stands in Hebian-to, by Chen. **No cantrips** for now.
6. **Trade skill limit** stays at 2; Gearcrafting competes for a slot like the other nine.

Revised 2026-12-19: gems instead of stones (stones stay for the Sharpening and Weight Stone crafts), no Ivory item-XP tinker, Tiger Eye +5% (was +2%), Bloodstone −10% (was −6%), four imbues, and a gem material on trinkets.

## Built (2026-12-18)

Decisions made while building:
- No `PropertyBool` for the migration: it runs when `ItemWorkmanship` or `MaterialType` is missing.
- **No contract and no aug-spec for now.** The contract needs a dat ContractTable entry and content; Gearcrafting isn't in `AugSpecSkills`, like Woodworking.
- **Trainer:** Shirushi Ren, Sigil Tinkerer (1010213), the Sigil Dust trader in Hebian-to (cell `0xE74E011E`), teaches Gearcrafting; the Use emote runs the Sigil Dust gift check and then the trainer script. A separate trainer (Ai Ling, 1010086) was dropped 2026-12-20 at the user's request.

**daralet-ACE** (`feature/gearcrafting`):
- `Skill.Gearcrafting` (42) in `Skill.cs`, `ValidSkills`; `Player_Skills` (trade skill, can't-raise text, `PlayerSkills`); `Player_Crafting.TinkeringSkills`; `BankCategory.Gearcrafting` (bit 49); market-api names and leaderboard; market salvage target "SigilTrinket".
- PropertyFloat 214-216 `SigilTrinketTinker*`: what each tinker gem added, kept apart from the rolled stats. PropertyInt 554 `SigilTrinketImbue`.
- `TrinketTinkering`: the gems, `SigilTrinketImbue`, `WhyNot` (refusal text), `Apply`, `Revert`, `RemoveTinkerParts`/`RestoreTinkerParts` (around the Stabilization clamp), the imbue hooks (`RollEcho`, `ApplySiphon`, `EffectiveTriggerChance`), `RollMaterial` and `MigrateGearcrafting`.
- `SigilTrinketEvent`: Desperation in the trigger roll, Siphon and Echo after a trigger, Lingering on the cast spell.
- `Salvage`: the seven gems map to Gearcrafting; trinkets refuse every other salvage and imbue; `CheckTinkerType`, `HandleTinkering` and `RevertTinkeredStats` call `TrinketTinkering`.
- Loot trinkets roll workmanship (`WorkmanshipChance.Roll`) and a tinker gem material (`MutateSigilTrinket`, and `GetDefaultMaterialType` for `WeenieType.SigilTrinket`).
- `TinkeringGuide` has the gem lines, so the Gearcrafter's Recipe Book gets a tinkering page.
- Tests: `GearcraftingTests`, and `RecipeBookTests` now checks Gearcrafting's book.

**world-db** (`feature/gearcrafting`): the Gearcrafting trainer emotes added to Shirushi Ren 1010213, Gearcrafter's Recipe Book 1053999, Gearcrafting Gem of Forgetfulness 1053561 (sold by the Prismatic Golem 1010082), Gearcrafter's Toolkit 1069000, and the 70 salvage stacks of the seven gems (Wk1-10) made usable on Jewelry with a Use text.

**Dat** (`Dat Builder\Portal\30121`): SkillTable `0E000004` with entry 42, and the cog icon `0x060D70CE`, plus SpellTable `0E00000E`: 30120's table (food and drink spells through 6894) with spell 6950 Mana Conversion Bonus (category 880, retail Mana Conversion icon 0x06001380) spliced in, every other byte unchanged. 30122 also carries that table with 6950's MetaSpellId fixed to 6950 (it had kept 6854 from the War Magic Bonus it was copied from, and the server uses MetaSpellId as the spell id). If 30120's SpellTable changes again, 30121's must be remade from it. Iteration **30122** (`Dat Builder\Portal\30122`) renames material 0x48 in `27000000` (the generic Wood slot, unused) to Mattekar_Hide, with the Small Mattekar Hide icon 0x1A64 in its ClientEnumToID entry. acclient only handles materials 0x00-0x4D (Teak), so a new 0x4E crashes the client at login and on any item that has it; Mattekar reuses a slot instead. 30120 has to be built first or alongside. Note 30120 already holds 6888-6894 (Drink - Fortifying), so the gadget spells start at 6895, not 6888.

## Built (2026-12-20): gadgets

- **Spells 6895-6929** (world-db `spells/Other/Gadgets`), 7 per gadget, all 30 minutes: Horn of Leadership I-VII (+4 max Health per grade, category 609, retail's Call of Leadership category and icon), Medal of Vigor I-VII (+6 max Stamina, 608), Medal of Intellect I-VII (+6 max Mana, 607), Lens Sight I-VII (+5 Perception, new category 881) and Mask of Guile I-VII (+5 Deception, new category 882). The fellowship ones are copies of retail's FellowEnchantment Call of Leadership / Answer of Loyalty spells; the self ones of Perception Self I and Deception Mastery Self I. Their own categories let them stack with food and with ordinary buffs.
- **Dat iteration 30123** (`Dat Builder\Portal\30123\0E00000E.bin`): 30122's SpellTable with the 35 spells appended (MetaSpellId = own id), no other spell changed. Built with the dumper's `addspells` mode. The server reads its spells from the dat too, so the server's dat needs 30123 as well as the client's.
- **Dat iteration 30124** (`Dat Builder\Portal\30124\060D70CF.bin`): a salvage-bag overlay for Mattekar Hide. The bags used the Small Mattekar Hide item icon `0x06001A64` as their overlay, which fills the whole tile with its white selection outline; retail salvage overlays are small cutouts in the lower part (about 18-20 × 14-17 px, x 7-27, y 13-30). `0x060D70CF` is that icon with the outline removed, scaled to 14 × 17 and placed at (10,13)-(24,30). The ten Mattekar salvage weenies (1059720-29) now point IconOverlay at it. Salvage bags already in a character's pack keep the old overlay; new bags get the new one. Built with the dumper's `iconraw` mode. The material table's 0x48 entry still holds 0x1A64: those values are string keys, not icons, so it doesn't affect the bag.
- **Dat iteration 30125** (`Dat Builder\Portal\30125\060D70D0.bin`-`060D70D4.bin`): icons for the Medal of Intellect, which shared the Medal of Vigor's. Each is the Vigor medal of the same grade mirrored left to right, so the colors match: D0 from `0x06006B2F` (Lead, Iron, Silver), D1 from 6B33 (Copper), D2 from 6B34 (Gold), D3 from 6B2E (Pyreal), D4 from 6B35 (Platinum). Weenies 1069040-46 point at them, so world-db needs 30125 to go out with it.
- **Dat iteration 30126** (`Dat Builder\Portal\30126`): icons for the crafts that shared placeholders, made from the licensed CraftPix packs. `0x060D70D5`-`E8`, in order: Featherweight Padding, Stalker's Dubbin, Hunter's Wraps, Shield Boss, Bulwark Plating, Spiked Plating, Quenched Steel, Serrated Edge, Rending Stone, Slayer's Edge, Honed Edge, Composite Limbs, Barbed Arrowheads, Flight Feathers, Spell Etching, Focusing Lens, Jeweler's Polish, Twin Setting, Crystal Splinter, Gearcrafter's Toolkit; then `E9`-`F2`: Armor Reinforcement, Tempering Compound, Sharpening Stone, Weight Stone, Balanced Grip, Lacquer, Volatile Oil, Siphon Oil, Spellweave, Mender's Bandage (drawn, not from a pack). The outer rim of each is pure white (255,255,255), like retail icons: the client paints pure white with the UiEffects color, or black when there is none.
- **Grade numbers** (same iteration): the retail overlays `0x06006C34`-`3A` drew their digits in pure white too, so they turned black on every item with no UiEffects. The digits are now (254,254,254), which the client leaves alone: white with a black outline on every item, including ones already in packs. Items with a UiEffects color no longer tint the number.
- **Items** (world-db `weenies/Crafting/Gearcrafting`): tools 1069001-1069006, then per grade (Lead to Platinum) Smelting Pots of <Metal> 1069010-16, Horns of Leadership 1069020-26, Medals of Vigor 1069030-36, Medals of Intellect 1069040-46, Masks of Guile 1069050-56, Lenses 1069060-66, Sheet Metal 1069070-76, Horns 1069080-86, Medals 1069090-96, Handles 1069100-06, Framed Lenses 1069110-16, Masks 1069120-26. Retail icons where retail had the metal (Lead and Iron reuse the nearest), the tier overlay 1-7 on every grade item, Toolkit icon `0x060D70E8` (dat 30126). Generated by a script; the item and recipe numbers above are the whole set.
- **Recipes 10820-10903** (world-db `recipes/Gearcrafting`), skill 42, difficulty by grade, retail's broadcast text. Intermediates are ItemType Misc, so the materials' own TargetType (Misc) reaches them: Leather on the Horn, Sinew or Wing on the Medal, Residue on the Mask.
- **Gadgets** are Gems with `GadgetKind` (Int 555), Spell, mana (`ItemCurMana`/`ItemMaxMana`, `GadgetManaCost` Int 556), `UseRequiresLevel` 1/20/30/40/50/75/100, `SharedCooldown` 10078 (Horn and Medals) or 10079 (Lens and Mask) and a 1800 s `CooldownDuration`. `Gem.UseGem` hands them to `Gadgets.Use`: the spell lands on the user and every living fellow, wherever they are (only the user when solo, unlike a plain fellowship spell), scaled per target by Leadership or Loyalty through `Spell.SpellStatModVal`, and `GadgetManaCost` mana is spent. `Gem.CheckUseRequirements` refuses a gadget short of mana before the shared cooldown starts.
- Tests: `GadgetsTests`.

**In-game (2026-12-20, dat 30123):** test plan section L passed except L8 (fellowship reach, not run); see `gearcrafting-test-plan.md`. **Not done:** L8. The Mattekar overlay (dat 30124) was seen in the client on 2026-12-21: new bags show the whole bag with the hide inside. The Medal of Intellect icons (dat 30125) were seen in the client on 2026-12-21: mirrored, same colors as the Vigor medals. The crafting icons and grade numbers (dat 30126) were seen in the client on 2026-12-21: all 30 icons, numbers white on items with and without a UiEffects color. The contract. In-game tests: see `gearcrafting-test-plan.md`. Website: `feature/gearcrafting` in daralet-website (calculator, salvage list, skill text).
