# Zero-based tiers: test plan

What this covers: the backend tier numbers moving from 1-8 to 0-7, and `PropertyInt.Tier` moving from 10007 to 560, in the server, world-db and the shard. Branch `feature/zero-based-tiers` in daralet-ACE and daralet-world-db. The rule being tested: **nothing changes for players**. Backend numbers now equal the player-facing ones.

Each check has an ID, the steps, and what should happen. Record Pass, Fail (with what happened) or Blocked in the results table at the end.

## Setup

1. Back up `ace_world`, `ace_shard` and `ace_auth`.
2. Load the branch's world-db into `ace_world`.
3. Server built from the branch. The first start runs `2026-12-23-00-Zero-Based-Tiers.sql` on the shard.
4. A developer character with free main-pack space.

What each tier gives (these are the same rolls as before, one number lower than the old backend tier):

| Tier | 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 |
|---|---|---|---|---|---|---|---|---|
| Wield requirement (attribute) | 50 | 125 | 175 | 200 | 215 | 230 | 250 | 270 |
| Wield requirement (level) | 1 | 10 | 20 | 30 | 40 | 50 | 75 | 100 |

Item IDs: Long Sword 351, Longbow 306, Chainmail Hauberk 71, Buckler 44, Sigil Scarab 1050250, Upgrade Kit 1054004, Pearl of Spell Transference 1054000. Read stats with `/propertydump`, or `/save-now` and query `ace_shard`.

## A. Data (no client)

| ID | Check | Expected |
|---|---|---|
| A1 | `ace_world` against the converted world-db | Every table matches; no Tier left on 10007, 696 on 560. |
| A2 | `treasure_death` tiers | 0 to 5 (was 1 to 6). |
| A3 | First server start | `2026-12-23-00-Zero-Based-Tiers.sql … complete!`, the world opens, no errors in the log. |
| A4 | Tiers saved in the shard, before and after | The same items, each one lower, all on 560. |
| A5 | Market listings, before and after | Vendor and item tiers one lower; untiered listings 0 → -1. |
| A6 | Restart the server | The update isn't run again; nothing shifts a second time. |

## B. Commands and generated loot

| ID | Steps | Expected |
|---|---|---|
| B1 | `/lootgen 351 0` to `/lootgen 351 7` | Eight Long Swords with Tier 0-7 and wield requirement 50, 125, 175, 200, 215, 230, 250, 270. |
| B2 | `/lootgen 351 -1` and `/lootgen 351 8` | Both refused: "Loot Tier must be a number between 0 and 7". |
| B3 | `/lootgen` 306, 71, 44 and 1050250 at 0 and 7 | Tier 0 and 7; weapons and armor need 50 and 270, the Scarab level 1 and 100. |
| B4 | `/ciloot 0 5` and `/ciloot 7 5` | Tier 0 and tier 7 items; no errors in the log. |
| B5 | `/ciu` at 0 and 7, then 8 | Unstable items at tier 0 and 7; 8 is refused. |
| B6 | `/tiermobs 0`, `/tiermobs 5`, `/tiermobs 8` | 0 and 5 list monsters; 8 says "Please enter a tier between 0-7". |

## C. Items that existed before

| ID | Steps | Expected |
|---|---|---|
| C1 | `/propertydump` on an old Long Sword and Chainmail Hauberk of Trader's | Tier 5 on `Tier`, wield requirement still 230, damage, armor and name unchanged. |
| C2 | Equip one and take it off | Works; its stats don't change. |

## D. Vendors

| ID | Steps | Expected |
|---|---|---|
| D1 | Use the Tier 0 Gear Vendor (1000098) and the Tier 7 Gear Vendor (1000097) | Each opens and sells gear of the tier in its name (wield 50 and 270). |
| D2 | Use a town smith in Holtburg (tier 0) and one in Ayan Baqur (tier 6) | Both open; Holtburg sells only tier 0 gear, Ayan Baqur up to tier 6. |

## E. Market

| ID | Steps | Expected |
|---|---|---|
| E1 | List a tier 1 Long Sword and a gem with the Market Broker | The sword's listing is vendor tier 1, item tier 1; the gem's is vendor tier -1 with no item tier. |
| E2 | Use Crude Wares (tier 1) and Miscellaneous Wares (untiered) | The sword is only at Crude Wares, the gem only at Miscellaneous Wares. |
| E3 | List a tier 0 and a tier 7 Long Sword | Vendor tiers 0 and 7; the tier 7 one is at Peerless Wares, the tier 0 one at the tier 0 vendor. |
| E4 | Cancel the listings | Every item comes back with the same tier. |

## F. Creatures and drops

| ID | Steps | Expected |
|---|---|---|
| F1 | `/create` a Banderling Chief 2004010 (level 25) and an Olthoi Brood Matron 24451 (level 80), kill both, loot them | Drops are of the tier for the creature's level (25 gives tier 2, 80 gives tier 6); the kill gives no errors. |
| F2 | `/create` and open the Warrior Loot chest 1000806 (T0) | Drops tier 0 gear (wield 50). |
| F3 | `/create` the town event crate 1057561, "Warrior Loot Crate (Tier 1)", and open it | Gives tier 1 gear (wield 125). |

## G. Crafting that reads the tier

| ID | Steps | Expected |
|---|---|---|
| G1 | Upgrade Kits (49) on a quest necklace or ring with a level 100+ character | Prompt "match your current tier … 49 Upgrade Kits"; wield requirement 100; its ward is in the tier 7 range. |
| G2 | Pearl of Spell Transference on a tier 5 item with a spell, then on another tier 5 item | The pearl shows wield requirement 230 and takes the spell; refused on a tier 4 item. |

## Results

Run date, build and character: 2026-12-23, feature/zero-based-tiers with the converted world-db, +Trader (C1) and +Life Mage (the rest).

| ID | Result | What happened |
|---|---|---|
| A1 | Pass | 2026-12-23. All 56 tables match the converted world-db row for row (41,921 weenies); 0 rows on 10007, 696 on 560. Not carried over: 18 weenies world-db no longer has (Animal Parts traders 1010070-1010081, Judgement armor 1059000-1059006). None is placed in the world or held by a character. |
| A2 | Pass | 0 to 5. |
| A3 | Pass | "2026-12-23-00-Zero-Based-Tiers.sql … complete!", world open, no errors. |
| A4 | Pass | 426 items, all exactly one lower, 0 left on 10007. |
| A5 | Pass | 248 listings: 2 → 1 (33), 5 → 4 (2), 6 → 5 (149), untiered 0 → -1 (63), and one untiered item listed under vendor tier 8 → 7. |
| A6 | Pass | Second start: not run again, all 426 tiers and the listings unchanged. |
| B1 | Pass | Long Swords of tier 0-7 have wield requirements 50, 125, 175, 200, 215, 230, 250, 270. |
| B2 | Pass | 8 and -1 are refused: "Loot Tier must be a number between 0 and 7". |
| B3 | Pass | Tier 0 and 7: Longbow 50/270, Chainmail Hauberk 50/270, Buckler 50/270, Sigil Scarab level 1/100. |
| B4 | Pass | Five tier 0 items (wield 50) and five tier 7 items (wield 270, the ring level 100). |
| B5 | Pass | `/ciu melee 0` and `/ciu jewelry 7` create items; `/ciu melee 8` is refused. |
| B6 | Pass | Tier 5 lists 237 monsters, tier 0 lists 1395, 8 is refused. |
| C1 | Pass | +Trader's old Long Sword and Chainmail Hauberk went from Tier 6 to 5. Wield requirement, damage, armor, ward and workmanship match the backup. |
| C2 | Pass, on a new item | +Life Mage wore a new tier 7 ring (level 100). An item from before the conversion wasn't equipped. |
| D1 | Pass | The Tier 0 vendor sells tier 0 gear (wield 50), the Tier 7 vendor tier 7 gear (wield 270). The signs match; the "8" sign has no vendor under it. |
| D2 | Partly run | Holtburg sells tier 0 gear (wield 50). Dryreach, used instead of Ayan Baqur, sells tier 3 (wield 200). No tier 6 town could be checked: Ayan Baqur's vendors hang off an inactive generator, and Fort Tethana's cells aren't in the local cell dat. |
| E1 | Pass | Tier 1 sword: vendor 1, item 1, wield 125. A gem: vendor -1, no item tier. |
| E2 | Pass | Crude Wares shows only the tier 1 sword, Miscellaneous Wares only the gem. |
| E3 | Partly run | Both listings carry the right tier (0 and 7) and the tier 7 sword is at Peerless Wares. The tier 0 market vendor (1010222) isn't placed in the world, on main either, so nobody can buy tier 0 listings at the stand. |
| E4 | Pass | All four listings cancelled, items returned with the same tier. |
| F1 | Pass | Drops follow the creature's level, not the tier in its treasure profile: the Banderling Chief (level 25) dropped tier 2, the Olthoi Brood Matron (level 80) tier 6. Main uses the same level bands, numbered one higher. |
| F2 | Pass | 41 items; everything with a tier is tier 0. Tier 0 rings, bracelets and amulets have no wield requirement and count as untiered, as on main. |
| F3 | Pass | Gave Chainmail Tassets, tier 1, wield 125. |
| G1 | Pass | Green Mire Medallion: prompt asks for 49 kits and 49 are used, level 10 becomes 100, ward 16 becomes 1079 (tier 7 range 952-1264; tier 6 stops at 617). |
| G2 | Pass, on a tier 6 target | A spell from a tier 5 sword makes a tier 5 pearl. A tier 4 sword refuses it, a tier 6 sword takes it. The pearl's description wasn't read in the client. |
