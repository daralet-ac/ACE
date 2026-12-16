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
For each craft, use the tool on salvage of each workmanship band. Give 25 units of each so a stack covers the Exquisite cost. Each block is Wk1, Wk4, Wk6, Wk8 (Poor, plain, Quality, Exquisite).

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

Too-small stack check (Poor Reinforcement needs 5).
```
/ci 1059610 4
```

- [ ] The right quality comes out: Poor 1-3, plain 4-5, Quality 6-7, Exquisite 8-10.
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

Exquisite Armor Padding
```
/ci 1052543
```

Exquisite Armor Reinforcement
```
/ci 1052571
```

Exquisite Arcane Weave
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

Wield caps, in pairs: tier 3 armor (175) refuses a Poor craft; tier 5 (215) refuses a plain one; tier 7 (250) refuses a Quality one; tier 8 (270) takes an Exquisite one.

Tier 3 hauberk (175)
```
/lootgen 72 3
```

Poor Armor Padding: refused by the tier 3 hauberk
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

Quality Armor Padding: refused by the tier 7 hauberk
```
/ci 1052542
```

Tier 8 hauberk (270): takes the Exquisite Armor Padding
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
- [ ] Armor takes only one of the three. A second is refused.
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

Exquisite Sharpening Stones
```
/ci 1052575 5
```

Exquisite Weight Stones
```
/ci 1052579 5
```

Exquisite Arcane Oil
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

Exquisite Balanced Grips
```
/ci 1052591 5
```

Exquisite Weighted Grips
```
/ci 1052595 5
```

Exquisite Lacquer
```
/ci 1052599 5
```

Wield caps, in pairs: a tier 3 sword (175) refuses a Poor grip; a tier 8 sword (270) takes an Exquisite one.

Tier 3 Long Sword (175)
```
/lootgen 351 3
```

Poor Balanced Grip: refused by the tier 3 sword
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
- [ ] Wield caps: a Poor grip refuses a weapon above 125, and so on.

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

### Dat (iteration 30114, `0E000004.bin`)
- [ ] Build the iteration in Dat Builder. The skill list shows Weaponsmithing (old Blacksmithing icon) and Armorsmithing (retail Armor Tinkering icon), with the new descriptions.
- [ ] Leatherworking's description says "armor padding".
- [ ] The server starts with the new dat and doesn't log skill table errors.

### Skills and migration
Blacksmithing Gem of Forgetfulness, Weapon Tinkering Gem of Forgetfulness. New gems for Weaponsmithing and Armorsmithing will get WCIDs in Phase 2.

Blacksmithing Gem of Forgetfulness
```
/ci 1053544
```

Weapon Tinkering Gem of Forgetfulness
```
/ci 22349
```

- [ ] A character with Blacksmithing Trained logs in and has Weaponsmithing Trained and Armorsmithing Trained with the same XP. The same goes for Specialized.
- [ ] Their trade skill count goes up by one (capped at 2), and they keep all their trade skills even past the cap.
- [ ] The migration runs once: logging in again changes nothing.
- [ ] A character without Blacksmithing gets nothing.
- [ ] The Weapon Tinkering augmentation specializes both skills.
- [ ] The Gems of Forgetfulness work for both skills.

### Tinkering routing
Long Sword, Throwing Axe, Platemail Hauberk, Iron salvage, Steel salvage. Imbue salvage for the heavy-armor imbue test gets listed when Phase 2 is built.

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

- [ ] Weaponsmithing tinkers melee and thrown weapons. Armorsmithing tinkers heavy armor and does heavy-armor imbues.
- [ ] Each refuses the other's items.
- [ ] Recipes and Recipe Books list the right skill. Armor Reinforcement is Armorsmithing; stones are Weaponsmithing.

### Trainers (Hebian-to)
```
/telepoi Hebian-to
```

- [ ] The Master Weaponsmith is in the Weaponsmith building and the Master Armorsmith in the Armorsmith building.
- [ ] Each trains its skill, gives the Smithing Hammer, and replaces a lost one.

## Phase 3: creature parts, armor treatments, vendors

### Drops
Spawn creatures with `/create <wcid>` or kill them in the field. Their WCIDs per creature type get listed when Phase 3 is built.

- [ ] Each creature type drops only its families (see the table in blacksmithing-split.md), at the tier's quality. Kill at least 20 of each of a few types and tally.
- [ ] Humanoids drop no animal parts.
- [ ] Golems and the other constructs, spirits, wisps and elementals drop no generated loot. Golems still drop hearts and pyreal motes. Constructs drop Construct Shards, and spirits, wisps and elementals drop Ectoplasm.
- [ ] Undead and Virindi still drop generated loot and no Ectoplasm.

### Vendors
- [ ] The old hide, meat and bones buyers no longer buy them.
- [ ] The Animal Parts vendor in each town buys every part family and every quality, at the intended prices.
- [ ] Capitals: the vendor stands near the trophy vendor.

### Armor treatments
Spawn the armor above. Treatment and part WCIDs get added when Phase 3 is built.

- [ ] Tempering Compound, Hide Dubbin and Fur Lining each raise the armor's protection against their damage types by the set %, for 1 hour. Check with appraisal and with damage taken.
- [ ] They work on worn armor.
- [ ] Used on yourself, a treatment asks with the piece count. On yes it treats every worn piece that qualifies and uses one item per piece. With too few items it treats as many as it can, or refuses; check that this matches the design.
- [ ] One treatment per piece: a second kind asks and replaces; the same kind refreshes.
- [ ] Appraisal shows the treatment and time left. The client updates without relogging.
- [ ] Treatments stack with Alchemy protection potions.
- [ ] Armor Padding is made from leather salvage. Tempering Compound is made from Chitin, stones from Construct Shards, Arcane Oil from Ectoplasm, and Reinforcement takes all 8 metals again.

## Phase 4: found recipes

### Drops and learning
Recipe item WCIDs get added when Phase 4 is built.

- [ ] Found recipes drop from humanoids at about 1 in 300 kills at the creature's tier, and from chests at better odds. Use a debug rate to test, then the real one.
- [ ] Each recipe item shows which recipe it teaches, its quality (and grade), and any trait.
- [ ] Learning one needs the skill trained, consumes the item, and adds it to the "Learned recipes" section of that skill's Recipe Book.
- [ ] Learning a recipe already known asks, showing the current and new quality. On yes, the new quality replaces the old one.
- [ ] Recipe items can be traded; learned recipes can't.
- [ ] A Gem of Forgetfulness for the skill wipes its learned recipes.

### Crafting
- [ ] A learned-only recipe refuses a character who hasn't learned it, with a clear message.
- [ ] Item crafts make the player's grade (Fine / Superior / Masterwork / Legendary), and stacks of the same grade merge.
- [ ] Cooking and Alchemy crafts make the bundle's yield.
- [ ] Each trait works: Bountiful +1, Thrifty fewer units, Enduring 90 minutes.

### Bundles
- [ ] Each retail food and alchemy end product needs its bundle. Ungated: Daralet steaks, Osseus potions, trophy essences and their ingredients, dyes, quest and holiday items.
- [ ] A bundle unlocks its whole chain, intermediate steps included.
- [ ] All 1-hour foods replace each other.

## Phase 5: unique crafts

Each batch gets its own checks when it's built: the effect works, its numbers match what was decided, it takes the right slot, and it doesn't stack with that slot's other crafts.
