# Trophy turn-ins: pyreals and items

Snapshot of world-db, 2026-12-23. The full list, with every NPC and item, is in [trophy-turn-ins.csv](trophy-turn-ins.csv).

Covers NPCs that world-db places in the world and that take a monster trophy. Collectors' and crafters' other pyreal turn-ins (letters, keys, towels) are included, because they sit on the same NPCs. Trade notes count as pyreals. Left out: skill tesseras, title tokens, banners, stone ring rubble, fish, and other plain quest objects.

"Placed" means world-db has a spawn for the NPC. It doesn't prove players can reach the spot.

## Summary

- **96 items** pay pyreals or trade notes, at **20 NPCs**.
- The Trophy Collector (3920) is a vendor that buys anything of type Useless, so it isn't in these tables.

| NPC | WCID: location | Pyreal turn-ins | Item turn-ins | Has a file in world-db `src` |
|---|---|---|---|---|
| Collectors | 3917: 2N 72W, 30N 52W, 30N 29E; 3918: 46N 45E; 24573: Candeth Keep (88S 67W); 24215: 62S 50W | 30 | 25 | none |
| Ivory Crafters | 3925: 70N 17E; 3926: 60S 88W, 74S 85E (all three since removed; now only in the capitals); 24575: interior 0x18a, Candeth Keep (88S 67W) | 15 | 22 | only 3925 |
| Leather Crafters | 4213: 74S 85E; 4214: 60S 88W; 4215: 2N 72W; 24576: interior 0x18a, Candeth Keep (88S 67W) | 2 | 43 | only 4213 |
| Black Hill Trophy Smith | 24216: 62S 50W | 7 | 18 | none |
| Trophy Smith | 3932: 26N 49E, Hebian-to (39S 83E) | 25 | 10 | all |
| Behdo Yii | 10842: 41N 83W | 8 | 0 | none |
| Lilly of Glenden Wood | 2607: 32N 27E | 3 | 0 | none |
| Captain K'rank | 28515: 78S 28E | 3 | 2 | none |
| Tumerok Collector | 3922: 2N 72W | 1 | 0 | none |
| Olthoi Hunter | 3930: Arwic (34N 57E) | 1 | 48 | all |
| Miaodao, the Nun | 2001055: 42S 81E | 1 | 0 | all |
| Statue of Greedy Wishes | 22491: 47S 26W | 3 | 0 | none |

Notes:

- Taken before world-db branch `feature/capital-crafters`, which makes these tables out of date for the crafters and the Trophy Smith:
  - Cragstone, Hebian-to and Zaikhal each get a Leather Crafter, an Ivory Crafter and a Stone Collector (3921, not in this list).
  - Crafters 4213, 4215, 3925, 3926 and 3921 no longer pay pyreals or trade notes. Their item rewards stay.
  - The Trophy Smith (3932) is no longer placed. Its Mattekar shirts and Trophy Pack are at the Leather Crafters, and its 24 boss trophies are at seven Town Elders for the same pyreals and XP.
- New item rewards are planned in [trophy-crafter-rewards.md](trophy-crafter-rewards.md).
- NPCs in one row share nearly the same list. "(3925 only)" and similar mark the exceptions.
- Leather Crafter 4213 and Ivory Crafter 3925 no longer buy the Beast Hide and Animal Bone crafting parts (world-db branch `feature/capital-crafters`). The tables already leave those rows out.
- Where several items are listed with "/", the NPC may give all of them, or one depending on a roll or quest check.
- NPCs with a quest check return the item if you don't qualify. The CSV marks turn-ins that only ever return it.

NPCs without a file only exist in `base.sql`, so changing them means adding an override file.

## Pyreal turn-ins

### Collectors

Everything they pay pyreals for.

| Item | WCID | Reward |
|---|---|---|
| Blue Phyntos Wasp Wing | 3699 | 500 pyreals + XP |
| Bronze Armoredillo Spine | 3688 | 1,750 pyreals + XP |
| Brown Rat Tail | 3682 | 250 pyreals + XP |
| Caulnalain Key | 8019 | 6,000 pyreals + XP |
| Drudge Charm | 3669 | 200 pyreals + XP |
| Fenmalain Key | 8020 | 3,000 pyreals + XP |
| Gloom Drudge Charm | 24837 | Trade Note (10,000) + XP (3917, 3918, 24573 only) |
| Gold Phyntos Wasp Wing | 3700 | 1,000 pyreals + XP |
| Green Phyntos Wasp Wing | 3701 | 400 pyreals + XP |
| Grey Rat Tail | 3683 | 200 pyreals + XP |
| Jungle Phyntos Wasp Wing | 8426 | 3,000 pyreals + XP |
| Large Lugian Sinew | 7043 | 5,000 pyreals + XP |
| Lucky Gold Letter | 8701 | 1,500 pyreals + XP |
| Mire Phyntos Wasp Wing | 3702 | 600 pyreals + XP |
| Muddy Towel | 10759 | 1,000 pyreals + XP |
| Murk Drudge Charm | 24838 | Trade Note (10,000) + XP (3917, 3918, 24573 only) |
| Mystic Drudge Charm | 24839 | Trade Note (10,000) + XP (3917, 3918, 24573 only) |
| Ravener Guts | 7040 | 6,000 pyreals + XP |
| Red Phyntos Wasp Wing | 3703 | 300 pyreals + XP |
| Russet Rat Tail | 4134 | 175 pyreals + XP |
| Sage Drudge Charm | 24841 | Trade Note (10,000) + XP (3917, 3918, 24573 only) |
| Scarlet Red Letter | 8702 | 1,000 pyreals + XP |
| Sclavus Tongue | 7046 | 4,000 pyreals + XP |
| Seal | 5873 | 7,500 pyreals + XP |
| Shendolain Key | 8021 | Trade Note (10,000) + XP |
| Small Lugian Sinew | 7042 | 2,500 pyreals + XP |
| Tan Rat Tail | 4133 | 150 pyreals + XP |
| Wet Towel | 10760 | 1,250 pyreals + XP |
| White Phyntos Wasp Wing | 7603 | 5,000 pyreals + XP |
| White Rat Tail | 3685 | 100 pyreals + XP |

### Ivory Crafters

| Item | WCID | Reward |
|---|---|---|
| Bloodthirsty Monouga Idol | 24843 | Trade Note (50,000) + XP |
| Dark Revenant Thighbone | 7045 | Trade Note (50,000) + XP |
| Fire Auroch Horn | 7039 | 1,500 pyreals + XP |
| Great Mattekar Horn | 7044 | 2,000 pyreals + XP |
| Grievver Tibia | 19476 | 7,000 pyreals + XP |
| Insidious Monouga Idol | 24844 | Trade Note (50,000) + Tremendous Monouga Pack Doll + XP |
| Lich Skull | 4121 | 3,000 pyreals + XP |
| Merciless Monouga Idol | 24845 | Trade Note (50,000) + XP |
| Niffis Pearl | 10705 | 3,000 pyreals + XP |
| Primeval Skeleton Shin Bone | 24851 | Trade Note (50,000) + Dastardly Dirk |
| Sharp Tusker Slave Tusk | 19478 | Trade Note (5,000) + XP |
| Skull of High Acolyte | 7817 | 5,000 pyreals + XP |
| Skull of a Skeletal Hero | 24852 | Trade Note (50,000) + Skeletal Helm |
| Undead Femur bone | 19477 | 5,000 pyreals + XP |
| Undead Thighbone | 7041 | 3,000 pyreals + XP |

### Leather Crafters

| Item | WCID | Reward |
|---|---|---|
| Muddy Towel | 10759 | 1,000 pyreals + XP |
| Wet Towel | 10760 | 1,250 pyreals + XP |

### Black Hill Trophy Smith

| Item | WCID | Reward |
|---|---|---|
| Auroch Horn | 266 | 1,000 pyreals + XP |
| Copper Heart | 3670 | 2,000 pyreals + XP |
| Glacial Golem Heart | 23201 | 2,500 pyreals + XP |
| Mud Golem Heart | 11351 | 600 pyreals + XP |
| Obsidian Heart | 9324 | 5,000 pyreals + XP |
| Vapor Golem Heart | 11353 | Trade Note (50,000) + XP |
| Water Golem Heart | 11354 | 900 pyreals + XP |

### Trophy Smith

These are all boss trophies. The amounts are small next to quality trophies, which sell for 100 to 10,000.

| Item | WCID | Reward |
|---|---|---|
| Anchorite's Necklace | 2000076 | 200 pyreals + XP |
| Banderling Collector Scalp | 2010036 | 10,000 pyreals + Trophy Pack + XP |
| Baron Klaag's Scalp | 2018036 | 10,000 pyreals + XP |
| Black Paw's Tail | 2000081 | 200 pyreals + XP |
| Brglrk's Magic Rock | 2001050 | 500 pyreals + XP |
| Diaphanous Wing | 2002128 | 500 pyreals + XP |
| Flickering Wisp Heart | 2000089 | 200 pyreals + XP |
| Grievver Matriarch's Spinneret | 2004089 | 5,000 pyreals + XP |
| Kletean's Head | 2003076 | 500 pyreals + XP |
| Lucky Drudge Charm | 2001082 | 500 pyreals + XP |
| Mosswart Egg | 2003106 | 500 pyreals + XP |
| Mudling | 2001065 | 500 pyreals + XP |
| One-Tooth's Scalp | 2000079 | 200 pyreals + XP |
| Rift Mask | 2000104 | 200 pyreals + XP |
| Sacrificial Dagger | 2003080 | 500 pyreals + XP |
| Sea Daughter's Tears | 2002107 | 500 pyreals + XP |
| Sliver of Enmity | 2004124 | 1,000 pyreals |
| Splinter of Miaodao's Staff | 2004097 | 5,000 pyreals + XP |
| Stonejaw's Hide | 2016001 | 5,000 pyreals + XP |
| Ulek's Missive | 2003098 | 500 pyreals + XP |
| Verdant Essence | 2004134 | 5,000 pyreals + XP |
| Vial of Undead Blood | 2001052 | 500 pyreals + XP |
| Well-Seasoned Monougat | 2004147 | 5,000 pyreals + XP |
| Widow's Tears | 2000094 | 200 pyreals + XP |
| Zefir's Stone | 2004113 | 5,000 pyreals + XP |

### Behdo Yii

Always gives the items as well, so removing the note leaves a working reward.

| Item | WCID | Reward |
|---|---|---|
| Eviscerator Pincer | 10843 | Trade Note (100,000) + Eviscerator Token / Gem of Stillness / Sublime Necklace of Acid and Piercing Protection / Treated Healing Kit + XP |
| Gardener Pincer | 10844 | Trade Note (50,000) + A Ring of Acid Protection / Gardener Token / Treated Healing Kit + XP |
| Harvester Pincer | 10845 | Trade Note (10,000) + Harvester Token / Ring of Piercing Protection / Treated Healing Kit + XP |
| Legionary Pincer | 10846 | Trade Note (75,000) + Gem of Purity / Glittering Necklace of Acid and Piercing Protection / Legionary Token / Treated Healing Kit + XP |
| Mutilator Pincer | 27589 | 2x Trade Note (100,000) + Gem of Stillness / Mutilator Token / Sublime Bracelet of Acid Protection / Treated Healing Kit + XP |
| Soldier Pincer | 10847 | Trade Note (50,000) + A Bracelet of Piercing Protection / Soldier Token / Treated Healing Kit + XP |
| Warrior Pincer | 27590 | Trade Note (100,000) + Gem of Stillness / Sublime Ring of Piercing Protection / Treated Healing Kit / Warrior Token + XP |
| Worker Pincer | 27591 | Trade Note (50,000) + Glittering Bracelet of Acid Protection / Treated Healing Kit / Worker Token + XP |

### Lilly of Glenden Wood

| Item | WCID | Reward |
|---|---|---|
| Olthoi Ichor | 10864 | Trade Note (5,000) + XP |
| Vial of Organic Acid | 9098 | Trade Note (10,000) + XP |
| Virindi Essence | 9125 | Trade Note (10,000) + XP |

### Captain K'rank

Rewards for finishing a crate of trophies.

| Item | WCID | Reward |
|---|---|---|
| Armoredillo Hide Collection Bag | 28523 | Trade Note (250,000) + Armoredillo Hide Collection Bag / Health Tonic / Hearty Lugian Loaf / Mana Tonic / Stamina Tonic / Stout Lugian Ale / Thick Lugian Stew + XP |
| Golem Heart Crate | 28518 | Trade Note (250,000) + Golem Heart Crate / Health Tonic / Hearty Lugian Loaf / Mana Tonic / Stamina Tonic / Stout Lugian Ale / Thick Lugian Stew + XP |
| Sclavus Cataloguing Crate | 28519 | Trade Note (250,000) + Health Tonic / Hearty Lugian Loaf / Mana Tonic / Sclavus Cataloguing Crate / Stamina Tonic / Stout Lugian Ale / Thick Lugian Stew + XP |

### Tumerok Collector

| Item | WCID | Reward |
|---|---|---|
| Gold Tumerok Insignia | 3695 | 1,000 pyreals + XP |

### Olthoi Hunter

| Item | WCID | Reward |
|---|---|---|
| Olthoi Ichor | 10864 | Trade Note (5,000) + XP |

### Miaodao, the Nun

| Item | WCID | Reward |
|---|---|---|
| Extracted Phyntos Venom | 2001059 | 1,000 pyreals + XP |

### Statue of Greedy Wishes

One random trade note, from 100 to 100,000.

| Item | WCID | Reward |
|---|---|---|
| Fabled Tusker Paw | 22456 | Trade Note (1,000) or Trade Note (10,000) or Trade Note (100) or Trade Note (100,000) or Trade Note (5,000) or Trade Note (50,000) + Fabled Tusker Paw |
| Fabled Tusker Paw | 22457 | Trade Note (1,000) or Trade Note (10,000) or Trade Note (100) or Trade Note (100,000) or Trade Note (5,000) or Trade Note (50,000) + Fabled Tusker Paw |
| Fabled Tusker Paw | 22455 | Trade Note (1,000) or Trade Note (10,000) or Trade Note (100) or Trade Note (100,000) or Trade Note (5,000) or Trade Note (50,000) |

## Item turn-ins

### Collectors

| Item | WCID | Reward |
|---|---|---|
| Aggressor Token | 25535 | Banderling Aggressor Backpack (3917, 3918, 24573 only) |
| Antagonist Token | 25536 | Banderling Antagonist Backpack (3917, 3918, 24573 only) |
| Banderling Aggressor Scalp | 24831 | Aggressor Token + XP (3917, 3918, 24573 only) |
| Banderling Antagonist Scalp | 24832 | Antagonist Token + XP (3917, 3918, 24573 only) |
| Banderling Predator Scalp | 24833 | Predator Token + XP (3917, 3918, 24573 only) |
| Banderling Savage Arm | 24829 | Bludgeoning Sword + XP (3917, 3918, 24573 only) |
| Banderling Scalp | 3693 | 10x Health Potion + XP |
| Banderling Slayer Scalp | 24834 | Slayer Token + XP (3917, 3918, 24573 only) |
| Basalt Blade | 12011 | Obsidian Axe + XP |
| Basalt Blade | 23538 | Obsidian Axe + XP |
| Black Rat Tail | 3681 | 10x Stamina Draught + XP |
| Bloodletter Drudge Charm | 24835 | Bloodletter Charm Necklace (3917, 3918, 24573 only) |
| Cabalist Drudge Charm | 24836 | Cabalist Charm Necklace (3917, 3918, 24573 only) |
| Essence of a Phantasm | 24853 | Potion of Destiny's Wind (3917, 3918, 24573 only) |
| Grey Spine | 3689 | 10x Mana Potion + XP |
| Hoary Armoredillo Spine | 22950 | 20x Health Potion + XP |
| Island Armoredillo Spine | 8424 | 20x Health Potion + XP |
| Peerless Drudge Charm | 24840 | Peerless Drudge Charm Necklace (3917, 3918, 24573 only) |
| Plate Armoredillo Spine | 22951 | 20x Health Potion + XP |
| Predator Token | 25537 | Banderling Predator Backpack (3917, 3918, 24573 only) |
| Red Rat Tail | 3684 | 10x Stamina Draught + XP |
| Sandy Armoredillo Spine | 3690 | 10x Health Potion + XP |
| Shore Armoredillo Spine | 3691 | 10x Mana Potion + XP |
| Swamp Stone | 3694 | 20x Health Potion + XP |
| Telumiat Hollow Minion Essence | 24842 | Potion of Endless Vigor + XP (3917, 3918, 24573 only) |

### Ivory Crafters

| Item | WCID | Reward |
|---|---|---|
| Ash Gromnie Tooth | 3674 | Ash Tooth Dagger + XP |
| Ash Tooth Dagger | 3708 | Introduction to Devana (3926, 24575 only) |
| Auroch Horn | 266 | Auroch Horn Spear + XP |
| Azure Gromnie Tooth | 28205 | 10x Azure Tooth Atlatl Dart + XP |
| Banderling Bone Ring | 24830 | Banderling Bone Ring |
| Brass Gromnie Tooth | 28206 | Brass Knuckles + XP |
| Brass Knuckles | 28215 | Introduction to Devana (3925 only) |
| Carenzi Fangs | 25897 | Needletooth |
| Copper Gromnie Tooth | 28207 | Copper Cutlass + XP |
| Ebon Gromnie Tooth | 28208 | Ebon Tooth Katar + XP |
| Ivory Gromnie Tooth | 3675 | 10x Ivory Tooth Dart + XP |
| Jade Gromnie Tooth | 3676 | 10x Jade Tooth Quarrel + XP |
| Mite Leg Bone | 25899 | Mace of Dissonance |
| Nefane Shell | 25903 | Nefane Shield |
| Niffis Shell | 10703 | Niffis Shell Helm + XP |
| Rust Gromnie Tooth | 28209 | 10x Ruddy Tooth Spiketail + XP |
| Sable Gromnie Tooth | 28210 | Sable Tooth Dirk + XP |
| Skeleton's Skull | 3687 | 10x Health Potion + XP |
| Skull of a Dark Master | 24854 | Skull Cap |
| Small Niffis Shell | 10704 | Niffis Shell + XP |
| Swamp Gromnie Tooth | 3677 | 10x Swamp Tooth Arrow + XP |
| Ursuin Fang | 9261 | Fang Mace + XP |

### Leather Crafters

| Item | WCID | Reward |
|---|---|---|
| Armoredillo Hide | 4233 | Armoredillo Hide Breastplate + XP |
| Dire Mattekar Paw | 9412 | Mattekar Arm Guard + XP |
| Doomshark Hide | 25901 | Doomshark Hide Coat |
| Dread Mattekar Paw | 9413 | Mattekar Claw + XP |
| Durable Gromnie Hide | 28202 | Gromnie Hide Leggings + XP |
| Gauloth Shreth Hide | 24849 | Gauloth Leggings |
| Hardy Gromnie Hide | 28201 | Gromnie Hide Amuli Leggings + XP |
| Ivory Gromnie Hide | 4236 | Gromnie Hide Helmet + XP |
| Kireth Gown with Band | 8371 | Kireth Gown with Band (4213, 24576 only) |
| Large Armoredillo Hide | 4234 | Armoredillo Hide Coat + XP |
| Large Sclavus Hide | 9259 | Sclavus Skin Helmet + XP |
| Large Shreth Hide | 8657 | Shreth Hide Pants + XP |
| Large Ursuin Hide | 9262 | Ursuin Hide Coat + XP |
| Large Ursuin Hide | 8664 | Ursuin Hide Coat + XP |
| Mattekar Hide | 4241 | Mattekar Hide Coat + XP |
| Niffis Shell | 10703 | Niffis Shell Helm + XP |
| Plaguefang's Hide | 25902 | Plaguefang's Robe |
| Plate Armoredillo Hide | 24828 | Armoredillo Hide Cuirass |
| Reaper Reedshark Hide | 24847 | Hearty Reedshark Robe |
| Reedshark Hide | 4239 | Reedshark Hide Leggings + XP |
| Rendeath Shreth Hide | 24850 | Rendeath Coat |
| Resilient Gromnie Hide | 28200 | Heavy Gromnie Hide Coat + XP |
| Ruddy Gromnie Hide | 28203 | Gromnie Hide Boots + XP |
| Rugged Gromnie Hide | 28199 | Heavy Gromnie Hide Leggings + XP |
| Sclavus Hide | 9258 | Snake Skin Coat + XP |
| Scourge's Hide | 25900 | Scourge's Hide Leggings |
| Shreth Hide | 8656 | Shreth Hide Shoes + XP |
| Slasher Reedshark Hide | 24848 | Sturdy Reedshark Robe |
| Small Armoredillo Hide | 4232 | Armoredillo Hide Bracers + XP |
| Small Mattekar Hide | 4240 | Mattekar Hide Sleeves + XP |
| Small Niffis Shell | 10704 | Niffis Shell + XP |
| Small Reedshark Hide | 4238 | Reedshark Hide Greaves + XP |
| Small Sclavus Hide | 9260 | Snake Skin Boots + XP |
| Small Shreth Hide | 8658 | Shreth Hide Gauntlets + XP |
| Small Ursuin Hide | 9263 | Ursuin Boots + XP |
| Small Ursuin Hide | 8674 | Ursuin Hide Girth + XP |
| Snarl's Hide | 25898 | Snarl's Jerkin |
| Sturdy Armoredillo Hide | 8471 | Fine Armoredillo Hide Shirt + XP |
| Sturdy Gromnie Hide | 28204 | Gromnie Hide Amuli Coat + XP |
| Thick Gromnie Hide | 4237 | Gromnie Hide Coat + XP |
| Thin Gromnie Hide | 4235 | Gromnie Hide Gauntlets + XP |
| Ursuin Fang | 9261 | Fang Mace + XP |
| Ursuin Scalp | 8665 | Ursuin Hide Helmet + XP |

### Black Hill Trophy Smith

| Item | WCID | Reward |
|---|---|---|
| Basalt Blade | 12011 | Obsidian Axe + XP |
| Basalt Blade | 23538 | Obsidian Axe + XP |
| Black Boulder | 7399 | Black Fire Atlan Stone + XP |
| Black Rock | 3686 | 10x Health Elixir + XP |
| Black Stone | 3692 | 10x Mana Elixir + XP |
| Bronze Armoredillo Spine | 3688 | Spine Axe + XP |
| Diamond Heart | 7338 | 3x Diamond Scarab + XP |
| Granite Heart | 3671 | 10x Health Elixir + XP |
| Grey Spine | 3689 | Spine Axe + XP |
| Hoary Armoredillo Spine | 22950 | 20x Health Potion + XP |
| Iron Heart | 3672 | Golem Mace + XP |
| Island Armoredillo Spine | 8424 | Fine Spine Axe + XP |
| Plate Armoredillo Spine | 22951 | 20x Health Potion + XP |
| Platinum Golem Heart | 23202 | Platinum Scarab + XP |
| Pyreal Golem Heart | 23203 | Pyreal Scarab + XP |
| Sandy Armoredillo Spine | 3690 | Spine Axe + XP |
| Shore Armoredillo Spine | 3691 | Spine Axe + XP |
| Wood Heart | 3673 | Golem Jo + XP |

### Trophy Smith

| Item | WCID | Reward |
|---|---|---|
| Crude Mattekar Hide | 1055313 | Crude Mattekar Hide Shirt |
| Damaged Mattekar Hide | 1055310 | Damaged Mattekar Hide Shirt |
| Excellent Mattekar Hide | 1055317 | Excellent Mattekar Hide Shirt |
| Good Mattekar Hide | 1055315 | Good Mattekar Hide Shirt |
| Great Mattekar Hide | 1055316 | Great Mattekar Hide Shirt |
| Inferior Mattekar Hide | 1055311 | Inferior Mattekar Hide Shirt |
| Ordinary Mattekar Hide | 1055314 | Ordinary Mattekar Hide Shirt |
| Peerless Mattekar Hide | 1055319 | Peerless Mattekar Hide Shirt |
| Poor Mattekar Hide | 1055312 | Poor Mattekar Hide Shirt |
| Superb Mattekar Hide | 1055318 | Superb Mattekar Hide Shirt |

### Olthoi Hunter

| Item | WCID | Reward |
|---|---|---|
| Adolescent Brood Matron Tail | 24642 | Fine Olthoi Bracers |
| Adolescent Brood Matron Tarsus | 24644 | Fine Olthoi Sollerets |
| Adolescent Brood Matron Tibia | 24646 | Fine Olthoi Greaves |
| Adolescent Brood Queen Carapace | 24648 | Fine Olthoi Breastplate |
| Adolescent Brood Queen Claw | 24650 | Fine Olthoi Pauldrons |
| Adolescent Brood Queen Crest | 24652 | Fine Olthoi Gauntlets |
| Adolescent Brood Queen Femur | 24654 | Fine Olthoi Tassets |
| Adolescent Brood Queen Head | 24656 | Fine Olthoi Brood Queen Helm |
| Adolescent Brood Queen Metathorax | 24658 | Fine Olthoi Girth |
| Brood Matron Carapace | 24354 | Asheron's Supreme Raiment |
| Brood Matron Claw | 24355 | Asheron's Lesser Raiment |
| Brood Matron Crest | 24356 | Asheron's Greater Raiment |
| Brood Matron Elder Tail | 24919 | Greater Olthoi Bracers |
| Brood Matron Elder Tarsus | 24921 | Greater Olthoi Sollerets |
| Brood Matron Elder Tibia | 24923 | Greater Olthoi Greaves |
| Brood Matron Nymph Tail | 24920 | Lesser Olthoi Bracers |
| Brood Matron Nymph Tarsus | 24922 | Lesser Olthoi Sollerets |
| Brood Matron Nymph Tibia | 24924 | Lesser Olthoi Greaves |
| Brood Matron Pincer | 24357 | Asheron's Raiment |
| Brood Queen Elder Carapace | 24925 | Greater Olthoi Breastplate |
| Brood Queen Elder Claw | 24927 | Greater Olthoi Pauldrons |
| Brood Queen Elder Crest | 24929 | Greater Olthoi Gauntlets |
| Brood Queen Elder Femur | 24931 | Greater Olthoi Tassets |
| Brood Queen Elder Head | 24933 | Greater Olthoi Brood Queen Helm |
| Brood Queen Elder Metathorax | 24935 | Greater Olthoi Girth |
| Brood Queen Nymph Carapace | 24926 | Lesser Olthoi Breastplate |
| Brood Queen Nymph Claw | 24928 | Lesser Olthoi Pauldrons |
| Brood Queen Nymph Crest | 24930 | Lesser Olthoi Gauntlets |
| Brood Queen Nymph Femur | 24932 | Lesser Olthoi Tassets |
| Brood Queen Nymph Head | 24934 | Lesser Olthoi Brood Queen Helm |
| Brood Queen Nymph Metathorax | 24936 | Lesser Olthoi Girth |
| Eviscerator Head | 22059 | Olthoi Helm + XP |
| Mutilator Head | 24846 | Mutilator Helm + XP |
| Olthoi Abdomen Fragment | 25551 | Fine Olthoi Shield / Good Olthoi Shield / Greater Olthoi Shield / Lesser Olthoi Shield |
| Olthoi Carapace | 3678 | Olthoi Cuirass + XP |
| Olthoi Claw | 3679 | Olthoi Sword + XP |
| Olthoi Head | 3680 | Olthoi Helm + XP |
| Olthoi Helm | 8394 | Olthoi Helm |
| Olthoi Helm | 22013 | An item with no name in world-db |
| Young Brood Matron Tail | 24643 | Good Olthoi Bracers |
| Young Brood Matron Tarsus | 24645 | Good Olthoi Sollerets |
| Young Brood Matron Tibia | 24647 | Good Olthoi Greaves |
| Young Brood Queen Carapace | 24649 | Good Olthoi Breastplate |
| Young Brood Queen Claw | 24651 | Good Olthoi Pauldrons |
| Young Brood Queen Crest | 24653 | Good Olthoi Gauntlets |
| Young Brood Queen Femur | 24655 | Good Olthoi Tassets |
| Young Brood Queen Head | 24657 | Good Olthoi Brood Queen Helm |
| Young Brood Queen Metathorax | 24659 | Good Olthoi Girth |

### Everyone else

| NPC | WCID | Location | Item | Reward |
|---|---|---|---|---|
| Academy Foreman | 13088 | interior 0x363, interior 0x364, interior 0x365 ... | Carpenter Wasp Wing | XP |
| Agent of the Arcanum | 12050 | interior 0x18a, 21S 34W, 38S 33W ... | Diamond Powder | Writ of Refuge |
| Agent of the Arcanum | 12050 | interior 0x18a, 21S 34W, 38S 33W ... | Thick Gromnie Hide | Gromnie Hide Shirt |
| Akyafi ibn Sumwar | 5365 | 22S 2W | Mad Star Marionette's Head | XP |
| Anid Al-Fadee | 9227 | 14S 5E | A Large Mnemosyne | Gem of Stillness |
| Anid Al-Fadee | 9227 | 14S 5E | A Small Mnemosyne | Gem of Purity |
| Anid Al-Fadee | 9227 | 14S 5E | A Tiny Mnemosyne | Gem of Cleansing |
| Aun Arenura the Crafter | 29858 | 39N 75W | Littoral Siraluun Claw | Littoral Siraluun Hoeroa + XP |
| Aun Arenura the Crafter | 29858 | 39N 75W | Marsh Siraluun Claw | Marsh Siraluun Waaika + XP |
| Aun Arenura the Crafter | 29858 | 39N 75W | Small Bundle of Littoral Siraluun Feathers | Littoral Siraluun Headdress + XP |
| Aun Arenura the Crafter | 29858 | 39N 75W | Small Bundle of Marsh Siraluun Feathers | Marsh Siraluun Headdress + XP |
| Aun Arenura the Crafter | 29858 | 39N 75W | Small Bundle of Strand Siraluun Feathers | Strand Siraluun Headdress + XP |
| Aun Arenura the Crafter | 29858 | 39N 75W | Small Bundle of Tidal Siraluun Feathers | Tidal Siraluun Headdress + XP |
| Aun Arenura the Crafter | 29858 | 39N 75W | Strand Siraluun Claw | Strand Siraluun Taiaha + XP |
| Aun Arenura the Crafter | 29858 | 39N 75W | Tidal Siraluun Claw | Tidal Siraluun Tewhate + XP |
| Aun Faranua | 28472 | 44N 78W | Morgluuk's Flesh | Portal Gem / Reward Key + XP |
| Aun Faranua | 28472 | 44N 78W | Morgluuk's Head | Morgluuk's Trophy Head / Portal Gem / Reward Key + XP |
| Aun Mareura the Collector | 11348 | 44N 78W | Badlands Siraluun Claw | Badlands Siraluun Okane + XP |
| Aun Mareura the Collector | 11348 | 44N 78W | Kithless Siraluun Claw | Kithless Siraluun Stave + XP |
| Aun Mareura the Collector | 11348 | 44N 78W | Olthoi Claw | Treated Healing Kit + XP |
| Aun Mareura the Collector | 11348 | 44N 78W | Rabid Carenzi Pelt | Gold Pea / Great Mana Charge + XP |
| Aun Mareura the Collector | 11348 | 44N 78W | Timber Siraluun Claw | Timber Siraluun Matihao + XP |
| Aun Mareura the Collector | 11348 | 44N 78W | Untamed Siraluun Claw | Untamed Sirluun Pikestaff + XP |
| Aun Mareura the Collector | 11348 | 44N 78W | Vapor Golem Heart | Gem of Stillness / 2x Great Mana Charge / Pyreal Pea / Treated Healing Kit + XP |
| Aun Whethura the Crafter | 11349 | 44N 78W | Badlands Siraluun Claw | Embroidered Bag |
| Aun Whethura the Crafter | 11349 | 44N 78W | Carenzi Burrower Pelt | Embroidered Bag |
| Aun Whethura the Crafter | 11349 | 44N 78W | Carenzi Pouchling Pelt | Embroidered Bag |
| Aun Whethura the Crafter | 11349 | 44N 78W | Carenzi Sentry Pelt | Embroidered Bag |
| Aun Whethura the Crafter | 11349 | 44N 78W | Carenzi Stalker Pelt | Embroidered Bag |
| Aun Whethura the Crafter | 11349 | 44N 78W | Drudge Charm | Embroidered Bag |
| Aun Whethura the Crafter | 11349 | 44N 78W | Elaniwood Golem Heart | Embroidered Bag |
| Aun Whethura the Crafter | 11349 | 44N 78W | Kithless Siraluun Claw | Embroidered Bag |
| Aun Whethura the Crafter | 11349 | 44N 78W | Littoral Siraluun Claw | Embroidered Bag |
| Aun Whethura the Crafter | 11349 | 44N 78W | Marsh Siraluun Claw | Embroidered Bag |
| Aun Whethura the Crafter | 11349 | 44N 78W | Mud Golem Heart | Embroidered Bag |
| Aun Whethura the Crafter | 11349 | 44N 78W | Olthoi Claw | Embroidered Bag |
| Aun Whethura the Crafter | 11349 | 44N 78W | Rabid Carenzi Pelt | Embroidered Bag |
| Aun Whethura the Crafter | 11349 | 44N 78W | Sand Golem Heart | Embroidered Bag |
| Aun Whethura the Crafter | 11349 | 44N 78W | Small Bundle of Badlands Siraluun Feathers | Badlands Siraluun Headdress / Embroidered Bag + XP |
| Aun Whethura the Crafter | 11349 | 44N 78W | Small Bundle of Kithless Siraluun Feathers | Embroidered Bag / Kithless Siraluun Headdress + XP |
| Aun Whethura the Crafter | 11349 | 44N 78W | Small Bundle of Littoral Siraluun Feathers | Embroidered Bag |
| Aun Whethura the Crafter | 11349 | 44N 78W | Small Bundle of Marsh Siraluun Feathers | Embroidered Bag |
| Aun Whethura the Crafter | 11349 | 44N 78W | Small Bundle of Strand Siraluun Feathers | Embroidered Bag |
| Aun Whethura the Crafter | 11349 | 44N 78W | Small Bundle of Tidal Siraluun Feathers | Embroidered Bag |
| Aun Whethura the Crafter | 11349 | 44N 78W | Small Bundle of Timber Siraluun Feathers | Embroidered Bag / Timber Siraluun Headdress + XP |
| Aun Whethura the Crafter | 11349 | 44N 78W | Small Bundle of Untamed Siraluun Feathers | Embroidered Bag / Untamed Siraluun Headdress + XP |
| Aun Whethura the Crafter | 11349 | 44N 78W | Strand Siraluun Claw | Embroidered Bag |
| Aun Whethura the Crafter | 11349 | 44N 78W | Tidal Siraluun Claw | Embroidered Bag |
| Aun Whethura the Crafter | 11349 | 44N 78W | Timber Siraluun Claw | Embroidered Bag |
| Aun Whethura the Crafter | 11349 | 44N 78W | Untamed Siraluun Claw | Embroidered Bag |
| Aun Whethura the Crafter | 11349 | 44N 78W | Vapor Golem Heart | Embroidered Bag |
| Aun Whethura the Crafter | 11349 | 44N 78W | Water Golem Heart | Embroidered Bag |
| Aurutis | 9467 | 78S 28E | Blade of the Heart | Spear of the Heart |
| Aurutis | 9467 | 78S 28E | Cloth of the Arm | Sleeves of the Arm |
| Aurutis | 9467 | 78S 28E | Sceptre of the Mind | Staff of the Mind |
| Brighteyes, the Tailor | 22642 | 2N 95E | Painbringer's Head | Staff of the Painbringer |
| Diyas al-Yat | 8266 | 14N 0E | Broken Virindi Inquisitor Mask | Virindi Inquisitor's Mask |
| Diyas al-Yat | 8266 | 14N 0E | Broken Virindi Mask | Virindi Mask |
| Diyas al-Yat | 8266 | 14N 0E | Broken Virindi Observer Mask | Virindi Inquisitor's Mask |
| Gabal Feteh | 9226 | 14S 5E | A Large Mnemosyne | 100x Soulrender Arrowhead |
| Gabal Feteh | 9226 | 14S 5E | A Small Mnemosyne | 100x Fleshripper Arrowhead |
| Gabal Feteh | 9226 | 14S 5E | A Tiny Mnemosyne | 100x Bloodletter Arrowhead |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Armoredillo Hide | Armoredillo Hide Breastplate |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Dire Mattekar Paw | Mattekar Arm Guard |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Doomshark Hide | Doomshark Hide Coat |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Dread Mattekar Paw | Mattekar Claw |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Durable Gromnie Hide | Gromnie Hide Leggings + XP |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Gauloth Shreth Hide | Gauloth Leggings |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Glowing Wisp Heart | Darker Heart + XP |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Hardy Gromnie Hide | Gromnie Hide Amuli Leggings + XP |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Hoary Mattekar Hide | Hoary Mattekar Robe + XP |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Ivory Gromnie Hide | Gromnie Hide Helmet + XP |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Large Armoredillo Hide | Armoredillo Hide Coat |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Large Sclavus Hide | Sclavus Skin Helmet |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Large Shreth Hide | Shreth Hide Pants |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Large Ursuin Hide | Ursuin Hide Coat |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Large Ursuin Hide | Ursuin Hide Coat |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Large Ursuin Hide with head | Ursuin Rug + XP |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Mattekar Hide | Mattekar Hide Coat |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Niffis Shell | Niffis Shell Helm |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Plaguefang's Hide | Plaguefang's Robe |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Plate Armoredillo Hide | Armoredillo Hide Cuirass |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Pulsating Wisp Heart | Essence Flare + XP |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Reaper Reedshark Hide | Hearty Reedshark Robe |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Reedshark Hide | Reedshark Hide Leggings |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Rendeath Shreth Hide | Rendeath Coat |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Resilient Gromnie Hide | Heavy Gromnie Hide Coat + XP |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Ruddy Gromnie Hide | Gromnie Hide Boots + XP |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Rugged Gromnie Hide | Heavy Gromnie Hide Leggings + XP |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Sclavus Hide | Snake Skin Coat |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Scourge's Hide | Scourge's Hide Leggings |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Shreth Hide | Shreth Hide Shoes |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Sickly Wisp Heart | Essence Flicker + XP |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Slasher Reedshark Hide | Sturdy Reedshark Robe |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Small Armoredillo Hide | Armoredillo Hide Bracers |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Small Mattekar Hide | Mattekar Hide Sleeves |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Small Niffis Shell | Niffis Shell |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Small Reedshark Hide | Reedshark Hide Greaves |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Small Sclavus Hide | Snake Skin Boots |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Small Shreth Hide | Shreth Hide Gauntlets |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Small Ursuin Hide | Ursuin Hide Girth |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Small Ursuin Hide | Ursuin Boots |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Snarl's Hide | Snarl's Jerkin |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Sturdy Armoredillo Hide | Fine Armoredillo Hide Shirt |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Sturdy Gromnie Hide | Gromnie Hide Amuli Coat + XP |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Thick Gromnie Hide | Gromnie Hide Coat + XP |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Thin Gromnie Hide | Gromnie Hide Gauntlets + XP |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Tundra Mattekar Hide | Robe of the Tundra |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Ursuin Fang | Fang Mace |
| Gillian the Poacher | 8654 | Bandit Castle (66N 50E) | Ursuin Scalp | Ursuin Hide Helmet |
| Hahnain | 9308 | interior 0x29d | A Small Mnemosyne | XP |
| Hea Ihipura the Crafter | 11344 | 47N 90W | Strand Siraluun Claw | Siraluun Matihao |
| Hea Riketura the Collector | 11343 | 47N 90W | Carenzi Stalker Pelt | High Mana Charge / 2x Peerless Healing Kit / 2x Silver Pea + XP |
| Hea Riketura the Collector | 11343 | 47N 90W | Elaniwood Golem Heart | High Mana Charge / 2x Peerless Healing Kit / 2x Silver Pea + XP |
| Hea Riketura the Collector | 11343 | 47N 90W | Timber Siraluun Claw | High Mana Charge / 2x Peerless Healing Kit / 2x Silver Pea + XP |
| Kayna bint Iswas | 6770 | 2S 37E | Skeleton's Skull | The Silifi of the Crimson Stars |
| Kleeoh | 22461 | 2S 86E | Warding Ring | Vial of Black Blood / Warding Ring |
| Leopold | 8155 | 59S 88W | Broken Virindi Inquisitor Mask | Virindi Inquisitor's Mask |
| Leopold | 8155 | 59S 88W | Broken Virindi Mask | Virindi Mask |
| Leopold | 8155 | 59S 88W | Broken Virindi Observer Mask | Virindi Inquisitor's Mask |
| Leopold | 8155 | 59S 88W | Broken Virindi Profatrix Mask | Virindi Profatrix Mask |
| Li Fong | 28477 | Hebian-to (39S 83E) | Morgluuk's Flesh | Portal Gem / Reward Key + XP |
| Li Fong | 28477 | Hebian-to (39S 83E) | Morgluuk's Head | Morgluuk's Trophy Head / Portal Gem / Reward Key + XP |
| Ling Xiao the Collector | 11347 | 41N 83W | Carenzi Sentry Pelt | Excellent Healing Kit / 2x Iron Pea + XP |
| Ling Xiao the Collector | 11347 | 41N 83W | Drudge Charm | Tiny Mana Charge + XP |
| Ling Xiao the Collector | 11347 | 41N 83W | Tidal Siraluun Claw | Excellent Healing Kit / 2x Iron Pea + XP |
| Ling Xiao the Collector | 11347 | 41N 83W | Water Golem Heart | Excellent Healing Kit / 2x Iron Pea + XP |
| Loom | 19128 | Neydisa Castle (70N 18E) | Infected Assailer Fur | Woven Assailer Fur |
| Lord Kresovus | 9406 | 78S 28E | A Patch of Balor's Fur | XP |
| Master Ulkas | 9407 | 78S 28E | Lugian Pauldron | Helm of the Crag |
| Merlonna Farel the Collector | 11345 | 39N 75W | Carenzi Pouchling Pelt | Good Healing Kit / Lead Pea + XP |
| Merlonna Farel the Collector | 11345 | 39N 75W | Drudge Charm | Good Healing Kit + XP |
| Merlonna Farel the Collector | 11345 | 39N 75W | Marsh Siraluun Claw | Good Healing Kit / Lead Pea + XP |
| Merlonna Farel the Collector | 11345 | 39N 75W | Mud Golem Heart | Good Healing Kit / Lead Pea + XP |
| Nanoc, Basher of Bugs | 24242 | 46S 26W | Olthoi Crest | Olthoi Acid Katar |
| Narg | 24243 | 46S 26W | Olthoi Crest | Acid Olthoi Axe |
| Pincer Danta | 24244 | 46S 26W | Olthoi Femur | Olthoi Atlatl |
| Pincer Danta | 24244 | 46S 26W | Olthoi Stab Claw | Olthoi Atlatl |
| Renselm | 9307 | interior 0x29d | A Large Mnemosyne | XP |
| Saelar | 9309 | interior 0x29d | A Tiny Mnemosyne | XP |
| Sarqah bint Ak | 5154 | 28S 14E | Drudge Charm | Lazily Scrawled Note + XP |
| Shalon ibn Mayar the Collector | 11346 | 43N 66W | Carenzi Burrower Pelt | 2x Copper Pea / Excellent Healing Kit / Gem of Cleansing / Moderate Mana Charge + XP |
| Shalon ibn Mayar the Collector | 11346 | 43N 66W | Drudge Charm | Good Healing Kit + XP |
| Shalon ibn Mayar the Collector | 11346 | 43N 66W | Littoral Siraluun Claw | 2x Copper Pea / Excellent Healing Kit / Gem of Cleansing / Moderate Mana Charge + XP |
| Shalon ibn Mayar the Collector | 11346 | 43N 66W | Sand Golem Heart | 2x Copper Pea / Excellent Healing Kit / Gem of Cleansing / Moderate Mana Charge + XP |
| Tackle Master | 23336 | Yaraq (22S 2W), 43N 34E, 29N 44E ... | Wood Heart | Fishing Pole |
| Teela | 24247 | 46S 26W | Olthoi Long Claw | Olthoi Spear |
| Ya-Bint-Al-Hawa | 9228 | 14S 5E | A Large Mnemosyne | Treated Healing Kit |
| Ya-Bint-Al-Hawa | 9228 | 14S 5E | A Small Mnemosyne | Peerless Healing Kit / Treated Healing Kit |
| Ya-Bint-Al-Hawa | 9228 | 14S 5E | A Tiny Mnemosyne | Peerless Healing Kit |
| Yi Yo-Jin | 5898 | Mountain Retreat (60N 4W) | Dread Mattekar Paw | Mattekar Claw |
| Yi Yo-Jin | 5898 | Mountain Retreat (60N 4W) | Hoary Mattekar Hide | Hoary Mattekar Robe |
| Yi Yo-Jin | 5898 | Mountain Retreat (60N 4W) | Tundra Mattekar Hide | Robe of the Tundra |
| Yi Yo-Jin | 5898 | Mountain Retreat (60N 4W) | Tundra Mattekar Hide | Robe of the Tundra |

The 29 wishing statues at 47S 26W (besides Greedy Wishes) also trade Fabled Tusker Paws for items. See the CSV.
