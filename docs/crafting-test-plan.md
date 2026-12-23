# Crafting test plan

In-game checks for the crafting work: [profession-crafts.md](profession-crafts.md), [blacksmithing-split.md](blacksmithing-split.md) and [found-recipes.md](found-recipes.md). Each phase is tested before the next starts. Unit tests run with `NX_DAEMON=false dotnet test apps/server-tests/` (never piped). `ProfessionCraftTests` covers the rules below that don't need a client.

Setup for every phase: a test character with the relevant trade skills trained, plenty of pack space, and salvage of each workmanship band (1-3, 4-5, 6-7, 8-10). Spawn items with `/ci <wcid> [amount]`. Salvage stacks by unit, so `/ci 1059610 25` gives 25 units of Iron Wk1.

Useful admin commands:
- `/lootgen <wcid> <tier>` makes a loot copy of an item at a tier, which sets its wield requirement: tier 2 = 125, 3 = 175, 4 = 200, 5 = 215, 6 = 230, 7 = 250, 8 = 270.
- `/setproperty <Type>.<Name> <value>` changes the last item you appraised, for example `/setproperty PropertyInt.Tier 5`.

Salvage WCIDs run Wk1 to Wk10 in order, so the four bands are base, base+3, base+5 and base+7 (Wk1, Wk4, Wk6, Wk8).

Each command has its own block, with the item it spawns named just above it.

## Phase 0: the profession crafts already built (feature/profession-crafts)

### Tools and trainers
The four tools:

Tanning Kit
```
/ci 1052552
```

Furrier's Kit
```
/ci 1052565
```

Smithing Hammer
```
/ci 1052566
```

Spellcrafter's Mortar
```
/ci 1052567
```

To lose a tool, drop or destroy it. To retrain, use the skill's Gem of Forgetfulness: Leatherworking, Weaving, Blacksmithing, Spellcrafting, Woodworking.

Leatherworking Gem of Forgetfulness
```
/ci 1053548
```

Weaving Gem of Forgetfulness
```
/ci 1053559
```

Blacksmithing Gem of Forgetfulness
```
/ci 1053544
```

Spellcrafting Gem of Forgetfulness
```
/ci 1053547
```

Woodworking Gem of Forgetfulness
```
/ci 1053549
```

- [ ] Training Leatherworking at Almira gives a Tanning Kit; training Weaving at Rashida gives a Furrier's Kit. Training Blacksmithing at Chen gives a Smithing Hammer; training Spellcrafting at Landrew gives a Spellcrafter's Mortar.
- [ ] Each trainer, used again by a trained character who has lost the tool, gives another one with the line about the craft. A character who still has the tool gets nothing.
- [ ] All four tools are bonded and can't be sold.

### Kit bug fix (WeenieType 78 → 44)
Spawn both kits (above), Tattered / plain / Sturdy / Rugged Beast Hide, and a Retaining Chisel. An old WeenieType 78 kit can't be spawned; test that only if a character still has one.

Tattered Beast Hide
```
/ci 1052500
```

Beast Hide
```
/ci 1052501
```

Sturdy Beast Hide
```
/ci 1052502
```

Rugged Beast Hide
```
/ci 1052503
```

Retaining Chisel
```
/ci 1053974
```

- [ ] A Tanning Kit on a Beast Hide makes leather, and a Furrier's Kit on a Beast Hide makes fur. Before the fix this retained the hide instead.
- [ ] A kit made before the fix (still WeenieType 78 in a character's pack) also crafts, through the RetainingChisel fallback.
- [ ] A real Retaining Chisel still retains items.

### Making crafts (each tier)
For each craft, use the tool on salvage of each workmanship band. Give 25 units of each so a stack covers the Exquisite cost. Each block is Wk1, Wk4, Wk6, Wk8 (plain, Superior, Exquisite, Masterwork).

**Armor Padding** (1052540-43), Tanning Kit 1052552: Rough, Cured, Supple, Fine Leather.

Wk1: Rough Leather
```
/ci 1052553
```

Wk4: Cured Leather
```
/ci 1052554
```

Wk6: Supple Leather
```
/ci 1052555
```

Wk8: Fine Leather
```
/ci 1052556
```

**Woven Bandage** (1052561-64), Furrier's Kit 1052565: Coarse Fur, Fur, Thick Fur, Lustrous Fur.

Wk1: Coarse Fur
```
/ci 1052557
```

Wk4: Fur
```
/ci 1052558
```

Wk6: Thick Fur
```
/ci 1052559
```

Wk8: Lustrous Fur
```
/ci 1052560
```

**Armor Reinforcement** (1052568-71), Smithing Hammer 1052566: Iron.

Wk1 Iron
```
/ci 1059610 25
```

Wk4 Iron
```
/ci 1059613 25
```

Wk6 Iron
```
/ci 1059615 25
```

Wk8 Iron
```
/ci 1059617 25
```

**Sharpening Stone** (1052572-75), Smithing Hammer: Granite.

Wk1 Granite
```
/ci 1059670 25
```

Wk4 Granite
```
/ci 1059673 25
```

Wk6 Granite
```
/ci 1059675 25
```

Wk8 Granite
```
/ci 1059677 25
```

**Weight Stone** (1052576-79), Smithing Hammer: Alabaster.

Wk1 Alabaster
```
/ci 1059660 25
```

Wk4 Alabaster
```
/ci 1059663 25
```

Wk6 Alabaster
```
/ci 1059665 25
```

Wk8 Alabaster
```
/ci 1059667 25
```

**Arcane Weave** (1052580-83), Furrier's Kit: Linen.

Wk1 Linen
```
/ci 1059040 25
```

Wk4 Linen
```
/ci 1059043 25
```

Wk6 Linen
```
/ci 1059045 25
```

Wk8 Linen
```
/ci 1059047 25
```

**Arcane Oil** (1052584-87), Spellcrafter's Mortar 1052567: Sapphire.

Wk1 Sapphire
```
/ci 1059390 25
```

Wk4 Sapphire
```
/ci 1059393 25
```

Wk6 Sapphire
```
/ci 1059395 25
```

Wk8 Sapphire
```
/ci 1059397 25
```

**Balanced Grip** (1052588-91), Intricate Carving Tool 9295: Oak.

Intricate Carving Tool
```
/ci 9295
```

Wk1 Oak
```
/ci 1059750 25
```

Wk4 Oak
```
/ci 1059753 25
```

Wk6 Oak
```
/ci 1059755 25
```

Wk8 Oak
```
/ci 1059757 25
```

**Weighted Grip** (1052592-95), Intricate Carving Tool: Ebony.

Wk1 Ebony
```
/ci 1059730 25
```

Wk4 Ebony
```
/ci 1059733 25
```

Wk6 Ebony
```
/ci 1059735 25
```

Wk8 Ebony
```
/ci 1059737 25
```

**Lacquer** (1052596-99), Intricate Carving Tool: Amber.

Wk1 Amber
```
/ci 1059110 25
```

Wk4 Amber
```
/ci 1059113 25
```

Wk6 Amber
```
/ci 1059115 25
```

Wk8 Amber
```
/ci 1059117 25
```

Other materials each recipe takes, Wk1 (add 3, 5 or 7 to the WCID for the other bands). Arcane Oil takes every gem.

Metals for Reinforcement: Steel, Brass, Bronze, Copper, Gold, Pyreal, Silver.

Steel
```
/ci 1059640 25
```

Brass
```
/ci 1059570 25
```

Bronze
```
/ci 1059580 25
```

Copper
```
/ci 1059590 25
```

Gold
```
/ci 1059600 25
```

Pyreal
```
/ci 1059620 25
```

Silver
```
/ci 1059630 25
```

Stones: Sandstone, Obsidian (Sharpening Stone); Marble, Serpentine (Weight Stone).

Sandstone (Sharpening Stone)
```
/ci 1059700 25
```

Obsidian (Sharpening Stone)
```
/ci 1059690 25
```

Marble (Weight Stone)
```
/ci 1059680 25
```

Serpentine (Weight Stone)
```
/ci 1059710 25
```

Cloth for Arcane Weave: Satin, Silk, Velvet, Wool.

Satin
```
/ci 1059050 25
```

Silk
```
/ci 1059060 25
```

Velvet
```
/ci 1059070 25
```

Wool
```
/ci 1059080 25
```

Woods: Pine, Teak (Balanced Grip); Mahogany (Weighted Grip).

Pine (Balanced Grip)
```
/ci 1059760 25
```

Teak (Balanced Grip)
```
/ci 1059770 25
```

Mahogany (Weighted Grip)
```
/ci 1059740 25
```

Jet (Lacquer, and Arcane Oil with the Mortar).
```
/ci 1059270 25
```

Bandages are applied to healing kits: Crude Healing Kit, Treated, Plentiful.

Crude Healing Kit
```
/ci 628
```

Treated Healing Kit
```
/ci 28807
```

Plentiful Healing Kit
```
/ci 28811
```

Too-small stack check (plain Reinforcement needs 5).
```
/ci 1059610 4
```

- [ ] The right quality comes out: plain 1-3, Superior 4-5, Exquisite 6-7, Masterwork 8-10.
- [ ] 5 / 10 / 15 / 20 units are taken on success, and the same on failure.
- [ ] A stack below the unit count gives the "You need at least N units" message and nothing is used.
- [ ] Salvage of the wrong material for that tool does nothing, or runs the other recipe for that tool. Examples: granite on the Hammer makes a Sharpening Stone, not a Reinforcement. Cloth on the Furrier's Kit makes an Arcane Weave, and fur on the kit still makes bandages.
- [ ] Crafting XP is awarded to the right skill.
- [ ] The Recipe Books for each skill list the new recipes.

Crafts: Armor Padding (leather on the Tanning Kit), Armor Reinforcement (metal), Sharpening Stone (granite, sandstone, obsidian), Weight Stone (alabaster, marble, serpentine), Arcane Weave (cloth), Arcane Oil (gems), Balanced Grip (oak, pine, teak), Weighted Grip (ebony, mahogany), Lacquer (amber, jet).

### Armor crafts
Armor: heavy Platemail Hauberk (multi-slot) and Platemail Breastplate, light Leather Cuirass. Then one of each craft at Exquisite: Padding, Reinforcement, Weave.

Platemail Hauberk (heavy, multi-slot)
```
/ci 72
```

Platemail Breastplate (heavy)
```
/ci 1703456
```

Leather Cuirass (light)
```
/ci 50
```

Masterwork Armor Padding
```
/ci 1052543
```

Masterwork Armor Reinforcement
```
/ci 1052571
```

Masterwork Arcane Weave
```
/ci 1052583
```

Ward for the Weave test: appraise the armor, then run the first line. Or roll loot armor with ward with the second.

Give the appraised armor ward
```
/setproperty PropertyInt.WardLevel 20
```

Or roll a tier 6 loot hauberk, which has ward
```
/lootgen 72 6
```

Wield caps, in pairs: tier 3 armor (175) refuses a plain craft; tier 5 (215) refuses a Superior one; tier 7 (250) refuses an Exquisite one; tier 8 (270) takes a Masterwork one.

Tier 3 hauberk (175)
```
/lootgen 72 3
```

Armor Padding: refused by the tier 3 hauberk
```
/ci 1052540
```

Tier 5 hauberk (215)
```
/lootgen 72 5
```

Plain Armor Padding: refused by the tier 5 hauberk
```
/ci 1052541
```

Tier 7 hauberk (250)
```
/lootgen 72 7
```

Exquisite Armor Padding: refused by the tier 7 hauberk
```
/ci 1052542
```

Tier 8 hauberk (270): takes the Masterwork Armor Padding
```
/lootgen 72 8
```

Revert: Scouring Stone, and Iron salvage to tinker the armor first.

Scouring Stone
```
/ci 1054003
```

Wk8 Iron, to tinker the armor before scouring
```
/ci 1059617 100
```

- [ ] Padding, Reinforcement and Weave each refuse armor that is worn, and refuse armor above their wield cap (125 / 200 / 230 / 270).
- [ ] Padding adds 5% of base armor and lowers the resource cost penalty by 1% per armor slot; it can take the penalty below zero, and appraisal then shows "Reduction to Stamina/Mana usage".
- [ ] Reinforcement adds 15% of base armor and raises the penalty by 1% per slot.
- [ ] Weave adds 10% of base ward, and refuses armor with no ward.
- [ ] Multi-slot armor uses one craft per slot.
- [ ] Armor holds one permanent modification. A second warns that the first is lost, then replaces it, and the first one's armor, ward, penalty and burden come off.
- [ ] Reverting tinkers (scouring stone) keeps the craft's bonus.
- [ ] Armor Reinforcements made before the change (now Armor Padding) still apply.
- [ ] Stamina and mana costs actually change in play with a negative penalty.

## Phase 1: two slots for weapons

### Treatment slot (1 hour)
Weapons: slashing Long Sword, piercing Dagger, bludgeoning Mace, thrown Throwing Axe and Throwing Dart, Longbow, Wand, Orb.

Long Sword (slashing)
```
/ci 351
```

Dagger (piercing)
```
/ci 23668
```

Mace (bludgeoning)
```
/ci 331
```

Throwing Axes
```
/ci 304 20
```

Throwing Darts
```
/ci 316 20
```

Longbow
```
/ci 306
```

Wand
```
/ci 2472
```

Orb
```
/ci 2366
```

Exquisite crafts: Sharpening Stone, Weight Stone, Arcane Oil.

Masterwork Sharpening Stones
```
/ci 1052575 5
```

Masterwork Weight Stones
```
/ci 1052579 5
```

Masterwork Arcane Oil
```
/ci 1052587 5
```

To give a weapon a proc for the oil test, appraise it, then set Flame Bolt I as its proc at a rate of every hit, so the bonus is easy to see.

Proc spell Flame Bolt I on the appraised weapon
```
/setproperty PropertyDataId.ProcSpell 27
```

Proc on every hit
```
/setproperty PropertyFloat.ProcSpellRate 1
```

The timer tests need no waiting at the start: appraisal shows the time left.

- [ ] A Sharpening Stone fits slashing and piercing melee and thrown weapons; a Weight Stone fits bludgeoning ones. Each refuses bows and casters, and refuses the wrong damage type with a hint to the other stone.
- [ ] A stone adds 5% damage (compare hits before and after), for melee and for thrown.
- [ ] Arcane Oil fits casters and any melee, thrown or missile weapon with a proc spell, and refuses weapons without one. It adds 5% to the caster's spells and to the weapon's proc spell, and nothing to physical hits.
- [ ] A stone on a weapon that has Arcane Oil asks "has Arcane Oil for … more. … replaces it" and, on yes, removes the oil. The other way round works too.
- [ ] The same stone again asks "starts its hour again" and resets the timer to 60 minutes.
- [ ] Saying no to either question changes nothing and uses no item.
- [ ] Treatments go on a wielded weapon as well as one in a pack.
- [ ] Appraisal shows the treatment and the time left, and it disappears when the hour is up.
- [ ] The timer keeps running across logout and server restart, in real time.

### Modification slot (permanent)
The weapons above, plus Light Crossbow with Quarrels, Atlatl with Throwing Darts, and arrows for the Longbow.

Light Crossbow
```
/ci 312
```

Quarrels
```
/ci 305 100
```

Atlatl
```
/ci 12463
```

Throwing Darts
```
/ci 316 100
```

Arrows
```
/ci 300 100
```

Exquisite crafts: Balanced Grip, Weighted Grip, Lacquer.

Masterwork Balanced Grips
```
/ci 1052591 5
```

Masterwork Weighted Grips
```
/ci 1052595 5
```

Masterwork Lacquer
```
/ci 1052599 5
```

Wield caps, in pairs: a tier 3 sword (175) refuses a plain grip; a tier 8 sword (270) takes a Masterwork one.

Tier 3 Long Sword (175)
```
/lootgen 351 3
```

Balanced Grip: refused by the tier 3 sword
```
/ci 1052588
```

Tier 8 Long Sword (270): takes an Exquisite grip
```
/lootgen 351 8
```

- [ ] Balanced and Weighted Grips fit melee weapons, bows, crossbows, atlatls and thrown weapons. They refuse casters.
- [ ] Lacquer fits casters only.
- [ ] Balanced Grip: melee swings and missile launch/reload animations are about 5% faster. Check the attack rate at the same power or accuracy bar.
- [ ] Weighted Grip: attacks are about 10% slower and hits about 17% stronger, for melee, missile and thrown.
- [ ] Lacquer: non-portal spells cast with that caster cost 5% less mana. Portal spells are unchanged.
- [ ] A grip never wears off: it's still there after hours, relogging and a server restart.
- [ ] A Weighted Grip on a weapon with a Balanced Grip asks "is lost" and, on yes, replaces it.
- [ ] The same grip again is refused with "already has".
- [ ] A grip and a stone together: damage is ×1.17 × 1.05 with a Weighted Grip and a stone.
- [ ] Appraisal shows the grip or Lacquer with no timer.
- [ ] Wield caps: a plain grip refuses a weapon above 125, and so on.

### Thrown stacks
Two stacks of Throwing Axes and one Balanced Grip.

Throwing Axes, first stack
```
/ci 304 10
```

Throwing Axes, second stack
```
/ci 304 10
```

Plain Balanced Grip
```
/ci 1052589
```

- [ ] A grip or stone on a thrown stack applies to every throw from that stack.
- [ ] Watch for: merging an untreated stack into a treated one, or the reverse. Note which properties survive the merge. If merging lets one Grip cover any number of thrown weapons, we need a rule (for example, refuse merges between stacks with different crafts).

### Regression
Arrows, Quarrels, Throwing Darts, and a Sharpening Stone.

Arrows
```
/ci 300 100
```

Quarrels
```
/ci 305 100
```

Throwing Darts
```
/ci 316 100
```

Plain Sharpening Stone
```
/ci 1052573
```

- [ ] Weapons treated before Phase 1 (on the test server) with the old timed Hafts or Lacquer show nothing and get no bonus. The old properties are gone.
- [ ] Ammo Sharpening (recipe 10403) still works on arrows, bolts and darts.

## Phase 2: Blacksmithing split

### Dat (iterations 30114 to 30116)
- [x] 30114 (`0E000004.bin`, the skill table): built from 30113 with the dat-editor and put in the server's Dats folder (the 30113 original is in `backup\client_portal_30113.dat`).
- [x] 30115 (`0E00001D.bin`, the contract table): built from 30114 (the original is in `backup\client_portal_30114.dat`).
- [x] 30116 (`0E000004.bin` again): Weaponsmithing's icon goes back to retail Weapon Tinkering's `0x0600209D` (the sword without the shield under it), replacing the custom Blacksmithing icon `0x06037755`. Nothing else in the skill table changed. Built from 30115 (the original is in `backup\client_portal_30115.dat`). `ITERATION_PORTAL` is 30116 in Config.js.
- [x] The client is patched on login (DDD sent `0x0E000004` for 30113 → 30114, `0x0E00001D` for 30114 → 30115, and `0x0E000004` for 30115 → 30116).
- [ ] The skill list shows Weaponsmithing (retail Weapon Tinkering icon, `0x0600209D`) and Armorsmithing (retail Armor Tinkering icon, `0x0600209A`), with the new descriptions. (The character panel ignores injected clicks, so check by eye.)
- [ ] Leatherworking's description says "armor padding".
- [x] The server starts with the new dat and doesn't log skill table errors.

### Skills and migration
Weaponsmithing Gem of Forgetfulness (was the Blacksmithing gem), Armorsmithing Gem of Forgetfulness, Weapon Tinkering Gem of Forgetfulness. The Prismatic Golem sells both smithing gems.

Weaponsmithing Gem of Forgetfulness
```
/ci 1053544
```

Armorsmithing Gem of Forgetfulness
```
/ci 1053560
```

Weapon Tinkering Gem of Forgetfulness
```
/ci 22349
```

- [x] A character with Blacksmithing Trained logs in and has Weaponsmithing Trained and Armorsmithing Trained with the same XP (+Trader: 20 ranks, 10,000 XP on both). Specialized is covered by the unit tests.
- [x] Their trade skill count goes up by one (capped at 2), and they keep all their trade skills even past the cap (+Trader stayed at 2 with Weaving, Leatherworking and both smithing skills).
- [x] The migration runs once: logging in again changes nothing.
- [ ] A character without Blacksmithing gets nothing.
- [ ] The Weapon Tinkering augmentation specializes both skills.
- [x] The Gems of Forgetfulness work for both skills: each one's prompt names its skill, and on yes the skill goes to untrained and the TradeSkill count goes down by one.
- [x] A gem used on a trade skill says "You have succeeded in untraining" once. (Fixed on fix/gift-side-packs: the trade-skill branch ran the general untrain too. Skill gems don't stack, so it never used two.)

### Tinkering routing
Long Sword, Throwing Axe, Platemail Hauberk, Iron salvage, Steel salvage, and Sunstone for the heavy-armor imbue (Armor Tempering).

Long Sword
```
/ci 351
```

Throwing Axe
```
/ci 304
```

Platemail Hauberk
```
/ci 72
```

Wk8 Iron
```
/ci 1059617 100
```

Wk8 Steel
```
/ci 1059647 100
```

Wk8 Sunstone
```
/ci 1059417 100
```

Weaponsmith's Recipe Book
```
/ci 1053993
```

Armorsmith's Recipe Book
```
/ci 1053998
```

- [x] Weaponsmithing tinkers melee and thrown weapons. Armorsmithing tinkers heavy armor and does heavy-armor imbues. (Iron on the Long Sword and Throwing Axe gave Weaponsmithing XP; Iron and Sunstone on the Platemail Hauberk gave Armorsmithing XP. The "Continue?" prompt names the skill.)
- [x] Each refuses items that are not theirs (Iron on a Shortbow: "does not pass the requirements"). Metals have no wrong target between the two smithing skills: the target picks the skill.
- [x] Recipes and Recipe Books list the right skill. The Armorsmith's book lists Armor Reinforcement (4 tiers); the Weaponsmith's book lists Sharpening and Weight Stones (4 tiers each).

### Trainers (Hebian-to)
```
/telepoi Hebian-to
```

Talk to them with `/use Mei` and `/use Chen` (a developer command; the AC client won't let injected clicks use an NPC).

- [x] Chen, the Tinker (Master Weaponsmith) is in the Weaponsmith building, and sends you to Mei for heavy armor.
- [x] Mei, the Armorsmith stands in the Armorer's hallway, inside the building, near Rayyib al-Afij, and sends you to Chen for weapons.
- [x] Each trains its skill after the yes/no prompt ("Armorsmithing trained.", "Weaponsmithing trained.") and then gives the Smithing Hammer and its own Recipe Book.
- [ ] Replacing a lost Smithing Hammer. (Not seen: +Trader carries two hammers.)
- [x] A migrated character who talks to Mei gets the Armorsmith's Recipe Book, and gets nothing more once they have it.
- [x] NPC gifts go into a side pack when the main pack is full (+Trader, main pack 102/102: Mei's book and hammer went into a side pack). Fixed on fix/gift-side-packs: `Container.GetFreeInventorySlots` treated an ordinary pack's missing MerchandiseItemTypes (null) as specialized, so no side pack was counted, and gifts said "tries to give you …". Gifts also skip specialized packs that can't hold the item.

### Contracts (Crafting skill tasks)
- [x] The contract table in 30115 renames 344 to "Crafting skill: Weaponsmithing" and 348 to "Crafting skill: Leatherworking", and adds 376 "Crafting skill: Armorsmithing" (Mei) and 377 "Crafting skill: Weaving" (Rashida). They use the same flags as the other crafting contracts (start: HornOfHometownComplete, done: TwoTradeSkillsLearned).
- [x] A character already past the Horn of Hometown gets 376 and 377 on their next login (a "New Tasks" popup; tested on +Trader). PropertyBool 192 records it, so it happens once.
- [ ] A new character who finishes the Horn of Hometown gets all nine crafting contracts together.
- [ ] The two new tasks show the trainer's location in the contract panel.

## Phase 3: creature parts, armor treatments, vendors

### Drops
Spawn creatures with `/create <wcid>` or kill them in the field. Their WCIDs per creature type get listed when Phase 3 is built.

Test creatures: Copper Golem 194, Fragment 6040 (crystal), Water Wisp 1986, Olthoi Worker 3, Male Tusker 11, Cutthroat 11502 (human), Shadow 1758. Wisps leave a "Treasure of" pile, not a corpse. `/modifydouble creature_part_bonus_chance 1` makes the bonus part certain for one kill each; set it back to 0.5 after.

- [ ] Each creature type drops only its families (see the table in blacksmithing-split.md), at the tier's quality. Kill at least 20 of each of a few types and tally.
- [x] Humanoids drop no animal parts. (Cutthroat: 5 loot items, no parts, bonus at 100%.)
- [x] Golems and the other constructs, ghosts, wisps and elementals drop no generated loot. Golems still drop hearts and pyreal motes. Crystals, statues and idols drop Crystal Splinters, golems and the other constructs drop Golem Rubble, and ghosts, wisps and elementals drop Spirit Residue. (Copper Golem: 3 Golem Rubble + Pyreal Mote. Fragment: 3 Crystal Splinters. Water Wisp: 1 Faint Spirit Residue.)
- [x] Undead, Virindi and Shadows still drop generated loot and no Spirit Residue. (Shadow: 5 loot items, no residue, bonus at 100%.)
- [x] Animals and Olthoi drop their normal loot plus the bonus part. (Olthoi Worker: 5 items + Hardened Chitin. Male Tusker: 5 items + Beast Hide.)
- [ ] Stacks of Meat, Chitin, Golem Rubble and Spirit Residue read as the same word in plural ("3 Golem Rubble", not "Golem Rubbles"). PluralName was added after the first test; recheck in a corpse.

### Vendors
- [ ] The Leather Trader, Ivory Trader and Butcher are gone from every town (Cragstone, Hebian-to, Zaikhal, Al-Arqas and the rest). The Aluvian Ivory Collector and Leather Crafter that bought parts are gone too; the Gharundim and Sho crafters remain.
- [ ] The Trophy Collector buys every part family and quality: 25, 50, 100 and 200 pyreals. Parts still bank under Animal parts, not Trophies.
- [ ] The Tanning Kit, Furrier's Kit, Smithing Hammer and Spellcrafter's Mortar still target the parts (they are Useless items now).

### Armor treatments
Spawn the armor above. The treatments are 1052624-1052635 (plain, Superior, Exquisite, Masterwork of each). Their protection bonus is the server property `armor_treatment_bonus` (default 0.10).

Tempering Compound
```
/ci 1052624 5
```

Masterwork Tempering Compound
```
/ci 1052627 5
```

Hide Dubbin
```
/ci 1052628 5
```

Fur Lining
```
/ci 1052632 5
```

Chitin, for the Tempering recipe (10 makes a plain Tempering Compound)
```
/ci 1052601 10
```

Cured Leather, for the Hide Dubbin recipe on the Tanning Kit
```
/ci 1052554 10
```

Fur, for the Fur Lining recipe (use the Furrier's Kit on it)
```
/ci 1052558 10
```

Leather salvage Wk 4, for Armor Padding on the Tanning Kit
```
/ci 1059523 10
```

- [x] Recipes: Smithing Hammer on Chitin → Tempering Compound (Armorsmithing); Cured Leather on the Tanning Kit → Hide Dubbin (Leatherworking); Furrier's Kit on Fur → Fur Lining (Weaving), while Fur on the Kit still makes Woven Bandages; Tanning Kit on leather salvage → Armor Padding. Tested 2026-12-16 with fresh tools (tools made before the TargetType change can't target the parts).

- [ ] Tempering Compound, Hide Dubbin and Fur Lining each raise the armor's protection against their damage types by the set %, for 1 hour. Check with appraisal and with damage taken.
- [x] They work on worn armor. (Hide Dubbin on the worn hauberk.)
- [x] Used on yourself, a treatment asks with the piece count. On yes it treats every worn piece that qualifies and uses one item per piece. With too few items it treats as many as it has and says how many pieces were left out. Pieces under another kind of treatment are skipped, not replaced. Tested: 3 worn pieces with one dubbined → "Treat 2 worn pieces"; one item for two pieces → "enough for 1 of the 2"; none eligible → a refusal naming the wield cap and other treatments.
- [x] One treatment per piece: a second kind asks and replaces; the same kind refreshes. (No on the refresh prompt used nothing.)
- [ ] Appraisal lists the treatment by name under Additional Properties, with its damage types, bonus and time left under Property Descriptions, not above Ward Level. The client updates without relogging.
- [ ] After a treatment goes on (one piece, or yourself), the cursor leaves the hourglass and you can use the next item at once. Same for the weapon stones and oil.
- [ ] Treatments stack with Alchemy protection potions.
- [ ] Armor Padding is made from leather salvage. Tempering Compound is made from Chitin, Sharpening Stones from Crystal Splinters, Weight Stones from Golem Rubble, Arcane Oil from Spirit Residue, and Reinforcement takes all 8 metals again. (Padding, Tempering, stones and oil done; the 8 metals not checked.)
- [x] Part recipes (3a): 10 Crystal Splinters + Smithing Hammer → Sharpening Stone; 10 Golem Rubble + Hammer → Weight Stone; Faint Spirit Residue + Spellcrafter's Mortar → Arcane Oil. Tested with `/usewith`.

## Phase 4: found recipes

### Drops and learning
Recipe items: 1052636-1052648 Cooking ("Recipe: X"), 1052649-1052657 Alchemy ("Formula: X"). Test commands: `/use <guid or name>` learns, `/usewith Cooking Pot on Chicken Piece` tries a Home Cooking recipe (51), `/modifydouble found_recipe_humanoid_chance 1` forces drops (restore 0.0033333333).

In-game results 2026-12-16 (+Trader, Home Cooking 1052637):

- [x] Found recipes drop from humanoids at the creature's tier: at chance 1, a tier-1 Drudge Skulker corpse held Formula: Lesser Gems of Protection. Chests not checked in game.
- [ ] Each recipe item shows which recipe it teaches, its quality and band, and its trait ("Teaches: Bountiful 60 (30% chance of one more)"). Quality rolls on creation (copies got 98 and 50); the appraisal panel itself not checked: /examine doesn't open it.
- [x] Learning one needs the skill trained (untrained: refused, item kept), consumes the item ("You learn Recipe: Home Cooking (quality 50)"), and adds it to the "Learned recipes" section of that skill's Recipe Book (shown after the introduction).
- [x] Learning another copy adds its trait, or raises that trait if better. A copy that adds nothing is refused and kept. 2026-12-17: Thrifty 54 learned ("27% chance an ingredient isn't used up"), Thrifty 23 refused ("You already know Recipe: Home Cooking with Thrifty 54. This one teaches nothing new; keep it to trade."), then Deft 95 ("48% less chance to fail") and Bountiful 44 added; the stamp saved as all three. Recipe Book listing not looked at.
- [x] Copies made before traits get a trait, the current description and the current icons when they load (2026-12-17: old q95/q92 copies showed gold, q11/q18/q24 plain). Old learned stamps (trait * 1000 + quality) still count as known, with no trait (unit tested).
- [x] The parchment shows the quality band: Common 1-40 plain, Superior 41-70 bronze, Exquisite 71-90 silver, Masterwork 91-100 gold (dat 30117, metallic). Seen in the pack 2026-12-17: plain, bronze (54/64/66/67) and gold (92/95); a silver (78) rolled but was not looked at. Qualities roll squared: 16 of 21 test copies were Common.
- [ ] Recipe items can be traded; learned recipes can't.
- [x] A Gem of Forgetfulness for the skill wipes its learned recipes when the skill ends untrained ("You forget the 1 found recipe you knew for Cooking"); specialized to trained keeps them.

### Crafting
- [x] A learned-only recipe refuses a character who hasn't learned it: "You don't know how to make that yet. It's taught by a found recipe: Recipe: Home Cooking."
- [x] Each trait works at half its quality, all at once (2026-12-17, Home Cooking with Bountiful 44, Thrifty 54, Deft 95; 17 Apple Pie crafts read from the [CRAFTING] log): Thrifty kept 9 of 28 ingredients ("Thrifty: you keep the Apple."); Bountiful made 2 pies in 2 of 14 successes; at Cooking 13 vs difficulty 20, 5 of 8 crafts succeeded (45% base, 71% with Deft). The craft dialog's number not seen: the character has the success dialog off.

### Crafting cleanup (2026-12-17, feature/crafting-cleanup)
- [ ] Dyes: each colour has two found recipes, Formula: X Dye (the vial, Alchemy) and Recipe: X Dye Pot (the pot, Cooking), tiers 4-8. Dyeing an item with a pot needs no found recipe. Home Cooking, Sweets, Field Rations and Olthoi Egg Cookery no longer teach any dye step.
- [ ] Hot Sauce, Health Oil and the infusions the steaks and Osseus potions use need no found recipe.
- [ ] Stamps on Flags need no skill and can't fail.
- [ ] Gems of Protection found recipes never drop (tiers 0-0); a copy already learned still works.
- [ ] Tailors sell Tanner's Oil and Linen Thread. Tanner's Oil on 10 Cured Leather makes Superior Hide Dubbin and uses one oil; Linen Thread on 5 Coarse Fur makes a Woven Bandage. Leather on the Tanning Kit and fur on the Furrier's Kit no longer do anything.
- [ ] Crafts show the new grade names (plain, Superior, Exquisite, Masterwork) in packs, recipe messages and Recipe Books; an item made before the rename takes its new name after a relog.

### Bundles
- [ ] Each retail food and alchemy end product needs its bundle. Ungated: Daralet steaks, Osseus potions, trophy essences and their ingredients, dyes, quest and holiday items.
- [ ] A bundle unlocks its whole chain, intermediate steps included.
- [ ] All 1-hour foods replace each other.

## Phase 5: unique crafts

Each batch gets its own checks when it's built: the effect works, its numbers match what was decided, it takes the right slot, and it doesn't stack with that slot's other crafts.

## Gearcrafting (feature/gearcrafting, see gearcrafting.md)

Needs dat iteration 30121 (SkillTable entry 42 and the skill icon) on the client, with 30120 built first or alongside.

### Skill and trainer
```
/telepoi Hebian-to
```
- [ ] Gearcrafting shows in the skill panel as untrained, with the cog icon, and costs 1000 / 1000 credits.
- [ ] Shirushi Ren, Sigil Tinkerer (1010213) in Hebian-to still trades Sigil Trinkets for Sigil Dust and now also teaches Gearcrafting.
- [ ] `/use Shirushi Ren` trains Gearcrafting after the yes/no prompt, then gives the Gearcrafter's Recipe Book and the Gearcrafter's Toolkit.
- [ ] Gearcrafting counts toward the two-trade-skill limit.
- [ ] The Prismatic Golem sells a Gearcrafting Gem of Forgetfulness, and it untrains the skill.
- [ ] The Recipe Book's tinkering page lists the seven gems and what each does.

### Trinket tinkering
Get a trinket with `/lootgen` (a Sigil Trinket of tier 3 or higher) and gem salvage stacks (`/create` Wk1: Hematite 1059250, Tiger Eye 1059420, Bloodstone 1059170, Sapphire 1059390, Ruby 1059380, Amber 1059110, Diamond 1059200; add 0-9 for Wk1-10).
- [ ] A new loot trinket shows a workmanship and a gem material (Hematite, Tiger Eye or Bloodstone). A trinket from before the update gets both on the next login; a vendor or boxed trinket with no level requirement gets neither.
- [ ] Salvaging a loot trinket gives salvage of its gem.
- [ ] Each tinker gem can be dragged onto a trinket, shows the chance prompt, and on success says what it changed: Hematite −4% cooldown, Tiger Eye +5% trigger chance, Bloodstone −10% reserved vitals.
- [ ] Bloodstone on a trinket that reserves no vital is refused with a message, and nothing is used up.
- [ ] An imbue gem (Sapphire, Ruby, Amber, Diamond) on a trinket that isn't fully tinkered is refused ("must be fully tinkered"). On a fully tinkered one it imbues; a second imbue is refused ("already been imbued").
- [ ] Echo (Sapphire): some triggers say "echoes, and is ready again!" and the trinket shows no cooldown after them.
- [ ] Siphon (Ruby): a trigger refills the reserved vital by the reserved share (half on a Fast trinket, double on a Long one) (watch the vital bar).
- [ ] Lingering (Amber): a buff the trinket casts lasts 50% longer than from an unimbued trinket.
- [ ] Desperation (Diamond): under 50% health the trinket triggers noticeably more often.
- [ ] Any other salvage on a trinket (a metal, a weapon imbue gem) is refused with the "can only be tinkered with Hematite, ..." message.
- [ ] A trinket gem on a weapon, armor or jewelry is refused ("can only be applied to Sigil Trinkets").
- [ ] The trinket takes at most its workmanship in tinkers, and each tinker uses its workmanship in units.
- [ ] A Stabilization Device on a tinkered trinket keeps the tinkered gains.
- [ ] A Scouring Stone undoes every gem tinker and the imbue.
- [ ] The seven gem salvage stacks bank under Gearcrafting, and the market lists them as "SigilTrinket" salvage.

## Tinker rework (2026-12-19, feature/gearcrafting)

Every weapon, launcher, caster and armor salvage gives its kind's main bonus plus one secondary (see `TinkerEffects` and salvage-audit.md). Gold and Silver now drop from loot. Get loot with `/lootgen` and salvage with `/create` (Iron 1059610, Brass 1059570, Steel 1059640, Pyreal 1059620, Oak 1059750, Opal 1059330, Velvet 1059070, Wk1).
- [ ] Iron, Copper and Pyreal tinker melee and thrown weapons only: Iron +7.5% Damage and 2.5% slower Weapon Time; Copper +5% Damage and +2.5% Attack; Pyreal +5% Damage and 2.5% less Weapon Time. They're refused on armor.
- [ ] Steel, Bronze and Gold tinker Heavy armor only, under Armorsmithing: +5% Armor and Ward (Steel +7.5% and +0.5% stamina/mana cost penalty per slot), and their secondary: Bronze Attack and Two-Handed, Gold Perception and Health Regeneration. They're refused on weapons.
- [ ] Bronze on a Heavy piece with a Shield modifier, and Armoredillo on a shield, raise Shield instead of Two-Handed or Dual Wield.
- [ ] Brass and Silver on a weapon use Weaponsmithing (+5% Damage, +2.5% Physical or Magic Defense); on Heavy armor they use Armorsmithing (Brass: +5% Armor and Ward, Physical and Magic Defense per slot; Silver: +5% Armor and Ward, Deception and Health Regeneration per slot); on Light or Cloth armor they're refused.
- [ ] Hides on Light armor and cloth on Cloth armor give +5% Armor and Ward (Leather and Linen +7.5%, with +0.5% stamina/mana cost penalty per slot) and their secondary (Reedshark Run alone at 0.25% per slot; Mattekar Perception, Gromnie Deception, each with Stamina Regeneration; Velvet War Magic, Silk Life Magic, each with Mana Conversion; Wool Perception, Satin Deception, each with Mana Regeneration). Linen now works on armor with no Resource Penalty.
- [ ] Woods on bows: +5% Damage modifier (Mahogany +7.5% and 2.5% slower Weapon Time), Pine Attack, Oak Weapon Time, Teak Physical Defense, Ebony Magic Defense.
- [ ] Spellcrafting gems on a war wand and a life wand: +5% of the Elemental Damage or Restoration bonus, and their secondary: Green Garnet War Magic, Lavender Jade Life Magic, Malachite Physical Defense, Amethyst Magic Defense, Opal Mana Conversion. Rose Quartz no longer tinkers.
- [ ] Cloth gloves or a hat with a Mana Conversion mod give the Mana Conversion Bonus enchantment and raise the Mana Conversion skill in the character window; removing them takes it off. Needs dat iteration 30121 and spell 6950 in the world db.
- [ ] Mattekar Hide (needs dat iteration 30122): Light armor drops with Mattekar Hide as its material and shows the name on appraisal; salvaging it gives a Salvage stack (WCIDs 1059720-1059729) with the Small Mattekar Hide overlay; it tinkers Light armor with Leatherworking for Perception and Stamina Regeneration, and Salvage combine and the bank sort it with the other hides.
- [ ] Every salvage stack's Use text matches what it does.
- [ ] A Scouring Stone still reverts an item tinkered before the update to its untinkered stats.
- [ ] Weaponsmithing's and Armorsmithing's Recipe Books each list their five metals, with Brass and Silver in both.
- [ ] Gold and Silver salvage turns up from heavy armor, melee weapons and jewelry.

## Jewelry imbues (feature/jewelry-imbues, see profession-crafts.md)

Get jewelry with `/lootgen` and gem salvage with `/create` (Wk1: Black Opal 1059160, Fire Opal 1059220, Sunstone 1059410, Tourmaline 1059430).
- [ ] Each gem can be used on a fully tinkered ring, bracelet and necklace, including from a stack made before the update. On one that isn't fully tinkered it's refused, and so is a second imbue.
- [ ] Appraising the piece names the imbue and says what it does.
- [ ] Resonance (Black Opal): a Carnelian ring gives 25% more Strength than before (quality 6: +20 instead of +16), and the appraisal shows the same number.
- [ ] Afterglow (Fire Opal): a Steak eaten with the piece on gives a 75-minute buff; with it off, 60 minutes. A Sudden food and other foods are unchanged.
- [ ] Second Wind (Sunstone): spending stamina to under 25% restores 25% and says so. It doesn't happen again for 5 minutes, also after logging out and in.
- [ ] Deep Well (Tourmaline): the same with mana, when casting.
- [ ] A Scouring Stone takes the imbue off.
- [ ] The gems still give weapons and armor the same imbues as before.
- [ ] Carnelian, Lapis Lazuli, Onyx, Citrine and Moonstone (Wk1: 1059180, 1059280, 1059320, 1059190, 1059310) tinker jewelry with Jewelcrafting: +2% of the untinkered Ward and +0.125% to their modifiers (Attack; War and Life Magic; Physical and Magic Defense; Health, Stamina and Mana Regeneration; Mana Conversion). The appraisal and the character window show the bonus while worn, and a Scouring Stone takes it off. They're refused on weapons and armor.
