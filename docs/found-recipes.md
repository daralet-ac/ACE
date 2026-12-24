# Found recipes (design)

Status: design only, nothing built. Related: [profession-crafts.md](profession-crafts.md), [blacksmithing-split.md](blacksmithing-split.md) (the modification and treatment slots, and the material plan).

## Idea

Recipe items drop from humanoids and chests. Using one teaches the player a recipe for good. Most are **unique crafts** that can't be learned any other way. Some are **Improved** versions of a basic craft. Every copy also rolls a quality and a trait, so two copies of the same recipe are worth different amounts, and players can collect several.

Found recipes are rare, spread across tiers, and every profession has several.

## The recipe item

- **Name:** each profession has its own word for it:
  - Recipe: Cooking
  - Formula: Alchemy
  - Pattern: Leatherworking, Weaving
  - Schematic: Armorsmithing, Weaponsmithing
  - Design: Woodworking, Jewelcrafting
  - Arcanum: Spellcrafting
- **Drops:** from humanoid creatures and chests, through loot generation, from a pool for each tier. The item's tier decides which recipes can drop. The starting rate is 1 in 300 humanoid kills at the creature's tier; chests get better odds.
- **Rolls at drop:** which recipe it teaches, a quality from 1 to 100, and one trait (below).
- **Learning:** using it needs the skill trained, and the item is consumed. It stamps a quest `LearnedRecipe_<recipe item WCID>`, and the stamp's count holds the quality of each trait learned from it, 7 bits each (`QuestManager.SetQuestValue`). No new table is needed. One recipe item can unlock several recipes (a bundle, see Cooking and Alchemy): it lists their IDs, the same way Recipe Books list includes (PropertyString 60).
- **Forgetting:** a Gem of Forgetfulness for the skill also clears every `LearnedRecipe_` stamp of that skill.
- **Learning more copies:** a copy adds its trait, or raises it if it's better than the one known; nothing is ever lowered. A copy that adds nothing is refused and stays in the pack. Recipe items can be traded but learned recipes can't, so well-rolled copies become something to trade.
- **Recipe Book:** pages are already generated each time the book is opened (`RecipeBookService`), so the book adds a "Learned recipes" section with the player's own versions and their numbers.

## How the variation works

### Quality

Quality is rolled like loot: a uniform roll, squared, so high qualities are rare. It falls in one of four bands, shown by the parchment:

| Quality | Band | Chance |
|---|---|---|
| 1–40 | Common (plain parchment) | 63% |
| 41–70 | Superior (bronze) | 20% |
| 71–90 | Exquisite (silver) | 11% |
| 91–100 | Masterwork (gold) | 5% |

### Traits

Every copy rolls one of three traits, each as likely. A trait works at half the quality as a percent, so quality 60 is 30%:

- **Bountiful:** that chance of one more item, for results that stack.
- **Thrifty:** that chance an ingredient isn't used up, rolled for each ingredient the craft would use up.
- **Deft:** removes that share of the chance to fail. At quality 80, a 50% craft becomes 70%. The success dialog shows the raised chance.

Every trait a player knows applies. Thrifty and Bountiful only roll on success. When a recipe is taught by more than one found recipe (shared ingredient steps), each trait takes the best the player knows among them.

Enduring (longer treatments) was dropped: it would change the item, and different items can't stack. Item grades (one WCID per quality band) were dropped too; traits are the variation.

## Unique crafts

They follow the slot rules: modifications are permanent with one per item, treatments last an hour with one per item. A unique competes for a slot with the basic crafts, so learning one adds a choice and doesn't add more stacking. Tiers are rough: early, mid, late.

### Cooking and Alchemy: every retail recipe is gated, in bundles

Every retail food and alchemy end product needs a found recipe. Weaker recipes come in big bundles and stronger ones in small bundles. The most powerful get a recipe each. Rule of thumb: **the more a recipe does, the fewer recipes it unlocks with it.**

A bundle gates its whole chain. Its intermediate steps (batters, doughs, crucibles) are learned along with the dishes, so nobody makes ingredients that lead nowhere.

**Not gated:**
- Daralet's own baseline: steaks, Osseus potions, campfire and trophy essences, and the ingredients they use (Hot Sauce, Brine, Health/Stamina/Mana Oil).
- Retail dyes and dye pots, which the Recipe Books already list.
- Quest and holiday items: Jack o' Lanterns, Gromnie toothbrushes and pastes, skill puzzles, diamond-infused ingots, cured sinew.

#### Cooking bundles

| Recipe | Tier | Unlocks (retail dishes) | Niche |
|---|---|---|---|
| Common Fare | early | about 40 basics: breads, fried foods, kebabs, rice dishes, sushi, pickles, coleslaw, kimchi, toast, cheese, sandwiches, juice, applesauce | Small instant restore of one vital |
| Home Cooking | early | stews, noodles, pies, pizza, cakes, cookies, soups, and their Healing and Mana versions | Instant restore plus a small heal or mana over time |
| Sweets | mid | chocolate, candy bars, hot chocolate, ice cream, nanner dishes, peppermint, gingerbread, eggnog | Stamina restore and a short stamina regeneration bonus |
| Hearty Cooking | mid | every Hearty dish | Larger restores of the Home Cooking dishes |
| Field Rations | mid | Simple and Elaborate Field Rations | Large instant restore, short cooldown: the food you eat in a fight |
| Cooling Fare | mid | Cold Milk, ice creams that give protection | 1-hour Fire protection food |
| Fiery Fare | mid | Flaming Kimchi, Hot Kimchi | 1-hour Cold protection food |
| Feast (new) | mid | Feast | A 1-hour food shared with the fellowship members near you when you eat it |
| Trail Jerky (new) | mid | Trail Jerky | A 1-hour food that lasts through death |
| Olthoi Egg Cookery | late | the four Olthoi Eggs | 1-hour ward against one element (Acid, Fire, Cold, Lightning) |
| One recipe per Olthoi Cake | late | Olthoi Toast, Olthoi Cake, Chocolate Olthoi Cake, Olthoi Carrot Cake, Olthoi Pumpkin Pie, and their Healing, Mana and Hearty versions | The strongest 1-hour foods |

All 1-hour foods share one food slot (eating another replaces it), so the bundles are choices, not stacking.

#### Alchemy bundles

| Recipe | Tier | Unlocks (retail) | Niche |
|---|---|---|---|
| Trade Elixirs | early–mid | Health, Mana, Stamina Elixir | Large instant restore |
| Gems of Protection, one per level (Lesser, plain, Improved, Greater) | early–late | all 11 gems of that level: Blade, Pierce, Bludgeon, Acid, Fire, Cold, Lightning, Armor, Regeneration, Rejuvenation, Mana Renewal | Cast-on-others protection gems: support buffs for fellowship members |
| One recipe per Dispel strength | mid–late | Dispel, Strong, Concentrated, Condensed Dispel Potion | Remove harmful magic from yourself |
| Volatile Flask (new) | mid | Volatile Flask | A thrown bomb that does elemental damage |
| Fortifying Tonic (new) | late | Fortifying Tonic | 1-hour reduction to critical damage taken |

A found recipe's traits apply to everything in its bundle.

### Leatherworking

| Craft | Slot | Tier | Effect |
|---|---|---|---|
| Improved Armor Padding | modification | mid | Padding with a slightly larger armor and resource cost bonus |
| Featherweight Padding | modification | mid | −X% armor burden instead of armor (an alternative to Padding) |
| Stalker's Dubbin | treatment | mid | +Deception (stealth) while worn |
| Hunter's Wraps | treatment | late | +X% armor against one creature type (a slayer treatment) |

### Weaving

| Craft | Slot | Tier | Effect |
|---|---|---|---|
| Improved Arcane Weave | modification | mid | Slightly more ward |
| Spellweave | modification | late | −X% mana cost on a robe or cloth armor (an alternative to Weave) |
| Gossamer Lining | treatment | mid | Covers every damage type, at a lower % than the single treatments |
| Mender's Bandage | kit | early–mid | A stronger kit bandage that also adds a small heal over time |

### Armorsmithing

| Craft | Slot | Tier | Effect |
|---|---|---|---|
| Improved Reinforcement | modification | mid | Slightly more armor |
| Shield Boss | modification (shields) | mid | +X% shield armor, or a better chance to block |
| Bulwark Plating | modification | late | A large armor bonus, but more burden and resource cost |
| Spiked Plating | treatment | mid | Reflects X% of melee damage taken |
| Quenched Steel | treatment | late | −X% critical damage taken |

### Weaponsmithing

| Craft | Slot | Tier | Effect |
|---|---|---|---|
| Improved Sharpening and Weight Stones | treatment | mid | A slightly larger damage bonus |
| Serrated Edge | treatment | mid | A chance to make the target bleed (damage over time) |
| Rending Stone | treatment | late | 1-hour armor rending against one damage type |
| Slayer's Edge | treatment | late | +X% damage against one creature type |
| Honed Edge | modification | early–mid | +X% critical chance |

### Woodworking

| Craft | Slot | Tier | Effect |
|---|---|---|---|
| Improved Grips | modification | mid | A slightly larger speed or damage bonus |
| Composite Limbs | modification (launchers) | late | More range and missile damage, but slower (an alternative to Grips) |
| Barbed Arrowheads | ammo | mid | Ammunition that makes the target bleed |
| Flight Feathers | ammo | early–mid | Ammunition that flies straighter and further |

### Spellcrafting

| Craft | Slot | Tier | Effect |
|---|---|---|---|
| Improved Arcane Oil | treatment | mid | A slightly larger spell damage bonus |
| Volatile Oil | treatment | late | Spells also splash a small amount of elemental damage nearby |
| Siphon Oil | treatment | mid | X% of spell damage is returned as mana |
| Spell Etching | modification | late | +X% proc chance on a weapon with a proc spell |
| Focusing Lens | modification (casters) | late | +X% spell critical chance (an alternative to Lacquer) |

### Jewelcrafting

| Craft | Slot | Tier | Effect |
|---|---|---|---|
| Resonant Cut | jewel carving | mid | Raises the lowest quality the carved jewel can have |
| Jeweler's Polish | treatment (jewelry) | mid | +X to one rating for 1 hour |
| Twin Setting | modification (jewelry) | late, very rare | One more jewel socket |
| Gemcutter's Loupe | tool | mid | Better chance of gems when salvaging |

## Phase 4 build plan (design pass, 2026-12-16)

Every Cooking (39) and Alchemy (38) recipe in ace_world was classified: 827 retail recipes plus 24 Daralet ones (10000+). Dishes are put in a bundle by name. Each ingredient step (batters, doughs, crucibles) then joins every bundle whose chain uses it, so the recipe gate is "the player knows any bundle that lists this recipe". 244 ingredient steps are shared by more than one bundle (flour, dough and other basics).

| Bundle | Recipes (dishes + ingredient steps) |
|---|---|
| Common Fare | 70 (was 71) |
| Home Cooking | 115 (was 296) |
| Sweets | 77 (was 258) |
| Hearty Cooking | 108 (was 118) |
| Field Rations | 11 (was 186) |
| Cooling Fare | 2 (Cold Milk + 1) |
| Fiery Fare | 9 (was 11) |
| Olthoi Egg Cookery | 5 (was 180) |
| Olthoi Toast / Cake / Chocolate Cake / Carrot Cake / Pumpkin Pie | 4 / 8 / 15 / 6 / 8 (was 4 / 12 / 25 / 10 / 8) |
| Trade Elixirs | 10 (was 17) |
| Gems of Protection, each level | 62 (11 + 51), not dropped |
| Dispel / Strong / Concentrated / Condensed | 3 / 4 / 5 / 1 |
| Dye, one per colour (Alchemy: the vial) | 2 each (the vial and its crushed plant) |
| Dye Pot, one per colour (Cooking: the pot) | 1 each |

The "was" counts are the first build. Dyeing an item hands back the Cooking Pot, so the classifier took the 147 dyeing recipes for steps that make a Cooking Pot, and every bundle that cooks in a pot pulled in the whole dye chain. The 2026-12-17 cleanup excludes the dyeing recipes and keeps the baseline's own ingredients open, which shrank the bundles to their real chains.

Findings:

- **No ice cream gives protection.** Only Cold Milk has a protection spell (Fire Protection Self I), so Cooling Fare is Cold Milk alone. Flaming Kimchi carries Cold Protection Self I; Hot Kimchi has none.
- **Hearty dishes are made from the Home Cooking dish** (Hearty Apple Pie needs an Apple Pie). The chain stops at a dish that belongs to another bundle.
- **Not gated, beyond the list above:** 28 quest and holiday recipes (Gromnie, skill puzzles, Jack o' Lanterns, cured Lugian sinew), and 54 alchemy outputs no bundle uses. Most feed other trades: weapon oils and infusions (Acid, Frost, Lightning, Bloodseeker, Bloodhunter) go into elemental thrown weapons and arrowheads, Oiled String into bows, Stamina Oil into Osseus potions. A few are used by nothing: lodestones, powdered metals, Slag, Powdered Azurite, Condensed Chorizite Oil.
- **Code hooks:** `RecipeManager.UseObjectOnTarget` / `VerifyRequirements` (the gate), `QuestManager.SetQuestCompletions` / `GetCurrentSolves` / `Erase` (stamps), `Player.UntrainSkill` (the Gem of Forgetfulness path), `RecipeBookService.GetPages` (Learned recipes section), the 3a bonus-part roll in `Creature_Death` (the humanoid drop), and `LootGenerationFactory` (chests).
- **WCIDs:** the Crafting tab (1053900-1053999) is full. Recipe items can follow the profession crafts in the Animal Parts / Rewards tab from 1052636.
- The full recipe → bundle list is generated by a script over ace_world; it becomes a world-db data file when built.

Built (2026-12-16): the 22 found recipes are world-db weenies 1052636-1052657 in `src/universal/weenies/Crafting/Found Recipes/` (13 Cooking "Recipe: X", 9 Alchemy "Formula: X"; 746 recipes gated in all). Each carries FoundRecipeSkill, its tier range (FoundRecipeMinTier/MaxTier) and its recipe list (FoundRecipeRecipes, ID ranges). Common Fare shrank from 247 to 71 once cured Lugian sinew moved to the quest list: its 176 recipes had come in through the sinew's chain. Tiers: Common Fare, Home Cooking and Lesser Gems 1-3; Trade Elixirs 2-5; Sweets, Hearty, Field Rations, Cooling and Fiery Fare 3-6; Olthoi dishes 6-8; Gems 3-5, Improved 5-7, Greater 7-8; Dispel 3-5, Strong 4-6, Concentrated 5-7, Condensed 7-8.

Icons (2026-12-16): a found recipe is a parchment with its skill's emblem (cut from the skill icon) in the middle. Common is the plain parchment; Superior, Exquisite and Masterwork are bronze, silver and gold metal, with a diagonal sheen. Portal dat 30117 adds them: Cooking 0x060D70AA-AD, Alchemy 0x060D70AE-B1 (Common, Superior, Exquisite, Masterwork). The weenie's Icon is the Common one, and DIDs 69, 70 and 71 (FoundRecipeSuperiorIcon, ExquisiteIcon, MasterworkIcon) the others; the server sets a new copy's icon when it rolls the quality, and the appraisal names the band. The other skills get theirs in Phase 5.

Decided (2026-12-16):

- **Hearty Cooking needs Home Cooking:** it teaches only the Hearty step, not the base dish.
- **The 54 leftover alchemy recipes stay ungated:** they feed other trades, and the unused ones do no harm.
- **Phase 4 scope:** the recipe items, drops, learning and forgetting, the recipe gate, the Recipe Book section and the retail bundles. Feast, Trail Jerky, Volatile Flask and Fortifying Tonic move to Phase 5 with the unique crafts.
- **Chests:** 1 in 30, next to 1 in 300 humanoid kills; both are server properties.
- **Traits replace yield (later 2026-12-16):** every copy rolls Bountiful, Thrifty or Deft at half its quality; learned traits stack, each at its best; the squared roll and the four bands above. The quality-to-yield multiplier, the replace prompt and the rare-trait chance are gone.
- **Older copies and stamps (2026-12-17):** a copy made before traits rolls its trait, and takes its weenie's current description and icons, when it loads. Stamps now carry a format bit (1 << 21); an older stamp (trait * 1000 + quality) still counts as known, with no trait, except a rare old Bountiful or Thrifty, which keeps that trait at its quality.

Cleanup (2026-12-17, feature/crafting-cleanup):

- **Dyes get their own found recipes,** one per colour for each skill: Formula: X Dye teaches the vial (Alchemy, with its crushed plant), Recipe: X Dye Pot teaches the pot (Cooking). Nine colours, so 18 recipe items (1052658-1052675), tiers 3-7. Dyeing an item with a pot needs no found recipe, so the pots are what gets traded.
- **The baseline's ingredients stay open:** Hot Sauce, Health Oil, Concentrated Health Oil, the infusions and Aqua Incanta are steps of Daralet's steaks and Osseus potions, so no bundle gates them, as the design above says.
- **Gems of Protection are kept but don't drop:** their four found recipes have tiers 0 to -1, and `FoundRecipeRegistry.RollDrop` skips a found recipe with MaxTier -1. The recipes stay gated, so nobody can make the gems until they have a use. A player who already learned one keeps it.
- **Stamps:** the ten Flag stamps that needed a skill (3834-3843: Jewelcrafting, Alchemy, Cooking, Woodworking, Leadership) need none now.
- **Siraluun crafts stay as they are:** the claws only drop from Siraluun, which never spawn (no archetype settings), so nothing else drops them. The hairpins, scissors, hairgel and brushes come back with the Siraluun.

## Phase 5 build plan (decided 2026-12-17)

The unique crafts above were written before seven-tier crafting (`profession-crafts.md`) and the ammo crafts (`ammo-crafting.md`). These decisions update them.

- **Improved crafts become trait recipes.** A found recipe for a basic craft (for example "Pattern: Armor Padding") teaches no new item and no stronger effect: it gives the player a trait (Bountiful, Thrifty or Deft) on that basic craft, at every grade. The item made is the same as anyone's, so it stacks and trades freely, and the basic crafts keep their value. Trait recipes don't gate their craft: everyone can still make it. This replaces Improved Armor Padding, Arcane Weave, Reinforcement, Sharpening and Weight Stones, Grips and Arcane Oil, and every basic craft can get one.
- **Unique crafts come in all seven grades.** One found recipe teaches the craft at every grade; each grade needs that tier's material and passes that grade's difficulty, and its wield cap is the grade's, as with the basic crafts. Twin Setting is graded too: its grade limits which gear it fits, and a jewel can't exceed the item's workmanship anyway. It raises the item's socket limit by one (to 3 on jewelry, two-handed weapons, launchers and casters, 2 elsewhere), which Bezel Fragments then fill. Crafts that aren't graded are single items: Gemcutter's Loupe, and the Phase 4 carry-overs (Feast, Trail Jerky, Volatile Flask, Fortifying Tonic) unless their batch decides otherwise.
- **No early, mid and late.** Grades and the quality ceiling already scale a craft's power, so the found recipes of graded crafts and trait recipes drop at every tier. Only single items keep a minimum drop tier, set in their batch. The Phase 4 Cooking and Alchemy bundles keep their tier ranges.
- **Quality ceiling by drop tier.** A dropped copy's quality is `ceiling × roll²`, with the ceiling `100 − 10 × (7 − tier)` of the creature or chest that dropped it (tier 0: 30, tier 7: 100), so good copies can't be farmed in low areas. A server property holds the ceilings. Copies made with `/ci` keep the full range; copies already dropped keep their quality.

| Drop tier | Ceiling | Common | Superior | Exquisite | Masterwork |
|---|---|---|---|---|---|
| 0 | 30 | 100% | – | – | – |
| 1 | 40 | 100% | – | – | – |
| 2 | 50 | 89% | 11% | – | – |
| 3 | 60 | 82% | 18% | – | – |
| 4 | 70 | 76% | 24% | – | – |
| 5 | 80 | 71% | 23% | 7% | – |
| 6 | 90 | 67% | 22% | 12% | – |
| 7 | 100 | 63% | 20% | 11% | 5% |

- **Barbed Arrowheads and Flight Feathers** fit into the ammo crafts (Long Sticks, arrowhead tiers, elemental oils); how is decided in their batch.

**Batches**, each tested and merged on its own:

1. **Framework:** found-recipe icons and drop pools for the six other skills, trait recipes (the server change: a found recipe that adds traits without gating its recipes), the quality ceiling.
2. **Cooking and Alchemy carry-overs:** Feast, Trail Jerky, Volatile Flask, Fortifying Tonic. Set aside on 2026-12-18: built, then left out of the branch so batch 3 could go first. The code, generator and SQL are saved in `.claude/handoff/batch2-saved/` (gitignored).
3. **New combat effects,** grouped by shared code: bleed (Serrated Edge, Barbed Arrowheads); creature-type bonuses (Slayer's Edge, Hunter's Wraps); critical chance and critical damage taken (Honed Edge, Quenched Steel, Focusing Lens); reflection and splash (Spiked Plating, Volatile Oil); the rest (Featherweight Padding, Stalker's Dubbin, Spellweave, Gossamer Lining, Mender's Bandage, Shield Boss, Bulwark Plating, Rending Stone, Composite Limbs, Flight Feathers, Siphon Oil, Spell Etching); then jewelry (Resonant Cut, Jeweler's Polish, Twin Setting, Gemcutter's Loupe).

Still to decide: each craft's materials and numbers, in its batch.

**Batch 1, built (2026-12-17, feature/phase-5-unique-crafts):**

- **Trait recipes:** PropertyBool 193 `FoundRecipeTraitOnly` marks a found recipe whose recipes stay open; `FoundRecipeRegistry.CanMake` and the refusal only count found recipes without it, and `GetCombined` (the traits) counts all of them. Sixteen trait recipes, 1052761-1052776, each listing every grade of one basic craft and dropping at tiers 0-7:

| Skill | Found recipes |
|---|---|
| Leatherworking | Pattern: Armor Padding, Hide Dubbin, Tanning (leather from hides) |
| Weaving | Pattern: Woven Bandage, Arcane Weave, Fur Lining, Fur Dressing (fur from hides) |
| Armorsmithing | Schematic: Armor Reinforcement, Tempering Compound |
| Weaponsmithing | Schematic: Sharpening Stone, Weight Stone |
| Woodworking | Design: Balanced Grip, Weighted Grip, Lacquer, Arrowheads (stick bundles and every arrowhead, 10450-10556) |
| Spellcrafting | Arcanum: Arcane Oil |

  Jewelcrafting has no trait recipe: jewel carving is server code (`Jewel.cs`), not a recipe.
- **Quality ceiling:** `FoundRecipeRegistry.CreateDrop` re-rolls the copy with `FoundRecipe.RollQualityForTier`; server property `found_recipe_quality_tier_step` (long, 10; 0 for no ceiling).
- **Icons:** portal dat 30119 adds the parchments of the other seven skills, four bands each (Common, Superior, Exquisite, Masterwork): Armorsmithing 0x060D70B2-B5, Weaving B6-B9, Weaponsmithing BA-BD, Leatherworking BE-C1, Spellcrafting C2-C5, Woodworking C6-C9, Jewelcrafting CA-CD (for its later batch). Made by `.claude/handoff/icons/compose4.ps1`.

**Batch 3, built (2026-12-18, feature/phase-5-batches-2-3).** Every unique craft is made by using one crafting material on another of the same tier (no tool), so no recipe pair clashes with the basic crafts. Permanent modifications use the target material's tier squared plus one of the source; treatments use one of each. The effect doesn't scale with grade: as with the basic crafts, the grade sets the wield cap, the materials and the difficulty.

| Craft | Skill | Slot | Made from (source on target) | Effect |
|---|---|---|---|---|
| Featherweight Padding | Leatherworking | armor modification | Wing Membrane on Leather | −25% of the armor's burden and −1% resource penalty per armor slot, instead of armor |
| Stalker's Dubbin | Leatherworking | armor treatment | Spirit Residue on Leather | +5 Deception per treated worn piece |
| Hunter's Wraps | Leatherworking | armor treatment | Beast Sinew on Leather | Attunes to the creature type of the first monster that damages you; −2% damage from that type per treated worn piece |
| Spellweave | Weaving | armor modification (armor with ward) | Spirit Residue on Fur | −2% spell mana cost per armor slot, instead of ward |
| Gossamer Lining | Weaving | armor treatment | Wing Membrane on Fur | +4% protection against every damage type (the single treatments give 10% to two or three) |
| Mender's Bandage | Weaving | healing kit bandage | Linen Thread on Beast Sinew | The kit's heal over time is 20% stronger; its initial heal doesn't change (a Woven Bandage gives both 10%) |
| Shield Boss | Armorsmithing | armor modification (shields) | Golem Rubble on Chitin | +25% of the shield's base armor level, no resource penalty |
| Bulwark Plating | Armorsmithing | armor modification | Animal Bone on Chitin | +30% base armor level, +3% resource penalty per armor slot, +20% burden |
| Spiked Plating | Armorsmithing | armor treatment | Crystal Splinter on Chitin | Reflects 1.5% of melee damage taken per treated worn piece |
| Quenched Steel | Armorsmithing | armor treatment | Spirit Residue on Chitin | +2 critical damage resistance rating per treated worn piece |
| Serrated Edge | Weaponsmithing | weapon treatment (slashing/piercing melee and thrown) | Chitin on Crystal Splinter | 10% chance per hit to make the target bleed for 100% of the hit, over the bleed's 4 ticks (20 seconds) |
| Rending Stone | Weaponsmithing | weapon treatment (melee and thrown) | Crystal Splinter on Golem Rubble | +10% armor penetration (`ArmorPenetration`) |
| Slayer's Edge | Weaponsmithing | weapon treatment (melee, thrown and launchers) | Animal Bone on Crystal Splinter | Attunes to the creature type of the first monster it damages; +15% damage against that type |
| Honed Edge | Weaponsmithing | weapon modification (melee and thrown) | Beast Sinew on Crystal Splinter | +5% critical chance |
| Composite Limbs | Woodworking | weapon modification (launchers) | Animal Bone on Beast Sinew | +12% damage, 5% slower |
| Barbed Arrowheads | Woodworking | ammo (a stack's next 1,000 arrows or 500 quarrels or darts, like Ammo Sharpening) | Chitin on Golem Rubble | As Serrated Edge: 10% chance per hit to bleed for 100% of the hit |
| Flight Feathers | Woodworking | ammo (as above) | Wing Membrane on Beast Sinew | +5% missile attack skill |
| Volatile Oil | Spellcrafting | weapon treatment (casters, proc weapons) | Crystal Splinter on Spirit Residue | 20% of a war spell's damage also hits monsters within 3 m of the target |
| Siphon Oil | Spellcrafting | weapon treatment (casters, proc weapons) | Animal Bone on Spirit Residue | 3% of spell damage dealt comes back as mana |
| Spell Etching | Spellcrafting | weapon modification (weapons with a proc spell) | Crystal Splinter on Animal Bone | 25% more often procs |
| Focusing Lens | Spellcrafting | weapon modification (casters) | Spirit Residue on Crystal Splinter | +5% spell critical chance, instead of Lacquer |
| Jeweler's Polish | Jewelcrafting | jewelry treatment | Wing Membrane on Crystal Splinter | +1 damage rating per polished worn piece of jewelry |
| Twin Setting | Jewelcrafting | weapon or armor modification, or jewelry | Golem Rubble on Crystal Splinter | +1 to the item's jewel socket limit; Bezel Fragments then fill it |
| Resonant Cut | Jewelcrafting | learned only (no item) | | A botched carve loses at most one quality (a carve that succeeds has no roll to improve) |
| Gemcutter's Loupe | Jewelcrafting | tool, single item | Shimmering Wing Membrane on 25 Dense Golem Rubble (tier 5, difficulty 100) | Carried while salvaging: +25% salvage from gems |

Slots: armor modifications share the one-per-armor slot with Padding, Reinforcement and Weave; armor and jewelry treatments share the hour-long treatment slot; weapon treatments share the stone and oil slot; weapon modifications share the Grip and Lacquer slot; ammo crafts replace Ammo Sharpening on the stack. Twin Setting takes the item's one permanent modification: like every permanent modification, it replaces the one the item has, and another replaces it, after a warning. Replacing it takes its socket off, which is refused while every socket holds a jewel. The attuning crafts (Hunter's Wraps, Slayer's Edge) attune once and keep that type until they wear off.

**Balance changes (2026-12-22).** Honed Edge became permanent, so Weaponsmithing has a permanent modification; it now costs its Crystal Splinters' tier squared, like the others. Twin Setting moved into the shared modification slot. Bleeds went to 10% for 100% of the hit: the bleed is raised by what the target's ward, damage resistance rating and level scaling take off each tick, so only bleed and damage over time resistance lower it, and a new bleed from the same player adds what was left of the last one. Each player has one bleed on a target, and bleeds from different players all tick, Weapon Master's and Dirty Fighting's too (`EnchantmentManager.WithEveryPlayersBleeds`). The numbers in the table are the new ones.

What was built:

- **Items:** 23 crafts in seven grades, 1068000-1068160 (seven IDs each, in the table's order), and the Gemcutter's Loupe, 1068161. Each grade copies that grade's basic craft (same weenie type, wield cap, stack and icon, value doubled) and sets its kind. Icons are the basic crafts' for now.
- **Recipes:** 10651-10811, one per craft and grade (difficulty 1/25/50/.../150, skill as in the table); 10812 the Loupe; 10813-10819 put a Mender's Bandage into each kit tier (copies of the Woven Bandage recipes 10024-10034 that also set `PropertyFloat.HealkitHealOverTimeMod` 213 to 1.2, and don't touch the kit bonus).
- **Found recipes:** 1052777-1052801, one per craft in the table's order, then Technique: Gemcutter's Loupe (1052800) and Technique: Resonant Cut (1052801, no recipes). They drop at tiers 0-7. Jewelcrafting's word is Technique, with icons 0x060D70CA-CD.
- **Server:** `ArmorCraftKind` 4-7, `ArmorTreatmentKind` 4-9 and `WeaponTreatmentKind` 7-18 (Twin Setting is kind 18 of WeaponTreatment, so it needs no new weenie type). New properties: Int 552 `WeaponTreatmentActiveKind` (which hourly treatment a weapon has; older stones are still told apart by damage type), Int 553 `CraftAttunedCreatureType`, Float 213 `HealkitHealOverTimeMod`, Bool 194 `TwinSetting`. `AmmoEffect` adds Barbed 1 and Fletched 2. Splash damage is in `CraftSplash.cs`.
- **Crafted bleed:** the Bleeding spell (6410), scaled so its four ticks come to 100% of the hit (40% until 2026-12-22) before the target's bleed resistance.
- **Tests:** `UniqueCraftTests`.

## Server work

1. **Recipe item:** a new WeenieType with `PropertyInt LearnedRecipeId`. Quality and trait are rolled when the item is made. Using it merges the trait into the stamp, as above.
2. **Learned-only recipes:** `RecipeManager` refuses a recipe whose ID is in any recipe item's list unless the player has that item's stamp. The map from recipe ID to recipe item is built at startup from the recipe-item weenies, so no recipe columns are needed.
3. **Traits:** Deft raises the chance in `UseObjectOnTarget` (so the dialog shows it); Thrifty and Bountiful roll in `CreateDestroyItems`.
4. **Loot:** the found-recipe drop chance and tier pools are hooked into `LootGenerationFactory` for humanoids and chests.
5. **Recipe Book:** a "Learned recipes" section in `RecipeBookService`.
6. **Gem of Forgetfulness:** clears the skill's `LearnedRecipe_` stamps.

## Decided

- Drop rate starts at 1 in 300 humanoid kills at the creature's tier.
- A Gem of Forgetfulness wipes that skill's learned recipes.
- No "Crafted by" inscription for now.
- All retail food and alchemy end products are gated, in bundles sized by power.
- Every "X%" is set when its effect is built, and checked then against `docs/combat-balance-model.py`. Effects that need their own code (bleed, reflection, slayer, splash and so on) are built in batches.
