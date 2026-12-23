# Sigil Trinkets: paces, effects and audit

Status (2026-12-22): the bug fixes, the three paces and the retuned effects are built. The 17 new effects and their boxed versions are built too. Nothing here has been tested in game. Numbers come from [sigil-trinket-model.py](sigil-trinket-model.py), which states its assumptions. Related: [gearcrafting.md](gearcrafting.md), [combat-balance-pass.md](combat-balance-pass.md).

## What a trinket has to do

A character has one trinket from level 10, two from 50 and three from 100. So for 40 levels one trinket is the whole choice, and it has to be worth wearing alone, with starting stats: 10% critical chance, little evasion, few blocks.

Target: about **8-10%** of the wearer's damage, damage taken or equivalent for anyone, and **15-20%** for a build made around it.

## Audit (after the fixes, before the paces)

"Typical" is the middle of the loot range, "best" its top roll, before tinkers and level ups.

| Effect | Changes | Typical, 10% crit | Best, 10% crit | Best, 30% crit | Verdict |
|---|---|---:|---:|---:|---|
| Swift Killer I / VII | damage | +15% / +21% | +22% / +31% | same | **Too strong**, and generic |
| Might | damage | +7% | +11% | +9% | Good; the benchmark |
| Treachery, always behind | damage | +6% | +9% | +14% | Good, slow at low critical chance |
| Intensity | damage or healing | +6% | +14% | +14% | Good |
| Duplication | damage | +6% | +9% | +9% | Good |
| Shielding | damage taken | -10% | -15% | -15% | Strong, and generic |
| Absorption | magic damage taken | -11% | -17% | -17% | Good against casters, nothing otherwise |
| Reduction | mana cost | -10% | -23% | -23% | Fair |
| Aggression / Avoidance | threat | ±8% | ±13% | ±13% | **Weak**: one attack's threat, which decays within seconds |
| Assailment | damage | +2% | +3% | +14% | Weak at 10%, **strong** once critical chance is stacked: +16% typical, +24% best at 50% |
| Crushing | damage | +2% | +3% | +14% | **Weak** until critical chance is high |
| Evasion, 18% / 50% evade chance | physical damage taken | -1% / -4% | -2% / -6% | same | **Very weak** |
| Exposure | damage | +1% | +2% | +1% | **Very weak** |

Not modelled:
- **Detonation**: scales with the number of enemies; little on one target.
- **Vulnerability**: +21-26% damage of the monster's weakest element for everyone, or nothing if nobody deals it. The website gives debuffs 10 s + 2 s per spell level (the real durations are in the client dat). A typical trinket then keeps it up 63% of the time with level 1 spells and all the time from level 5, before resists. That makes it the strongest trinket in a group. A monster's ward doesn't shorten debuffs, only a player's does.
- **Protection, Artifice, Growth**: their strength depends on how long the spells last, 10 s + 1 s per spell level by the website.

### Why the weak ones are weak

1. **Two rolls in a row.** Assailment, Crushing and Treachery wait for a critical hit, then roll the trigger chance. At 10% crit and 50% chance that's one hit in 20.
   Stacking critical chance fixes this for Assailment: players rate it very strong (they had it with two trigger rolls per attack).
2. **Small effects at the pace of big ones.** Doubling one attack's threat every 18 s can't be felt.

## Paces

| Pace | Cooldown | Chance | Uses | For |
|---|---|---|---:|---|
| **Fast** | 5-10 s | 75-100% | 1000 | small effects, and effects already waiting for something rare (a critical hit from behind, a block, a resist) |
| **Standard** | 10-20 s | 50-75% | 500 | most effects |
| **Long** | 20-40 s | 75-100% | 250 | one big moment |

Each pace's shortest cooldown is the previous one's longest, and the best cooldown roll is always half the worst. Tinkers and level ups take a good Fast or Long trinket to a 100% chance.

A trinket says its pace when examined. The ranges are in `SigilTrinketPace`; each effect's pace is in `SigilTrinketConfig`. Loot rolls, Stabilization, level ups and Gearcrafting all read them from there.

- **Hematite** takes 4% off the cooldown (it was 0.5 s, down to 5 s). That's 0.6 s at 15 s. The floor is half the pace's best roll: 2.5, 5 or 10 s.
- **Level ups** take 0.7-2% off the cooldown (it was 0.1-0.3 s), to the same floor. Trigger chance stops at 100%.
- **Siphon** gives back half the reserved share on a Fast trinket and double on a Long one, so each pace gives back about as much over time.
- **Uses**: at a typical roll a full trinket lasts 2.2 (Long) to 2.6 hours (Fast) of steady fighting. A level up adds 50 uses, 100 on a Fast trinket and 25 on a Long one. All three recharge in the same time.
- **Loot** picks evenly between all the effects of a trinket type. It used to pick a skill list first, so a list with one effect in it was as likely as a list with four.
- **Existing trinkets** move to their pace once, when they load (`TrinketTinkering.MigratePace`). The cooldown scales with the range, a chance roll stays as good as it was, and tinkers and level ups are kept. The pace is stored on the trinket (`PropertyInt.SigilTrinketPace`, 558), so moving an effect to another pace later converts its trinkets the same way.
- **Goggles** take their effect's current color when they load (`TrinketTinkering.MigrateGogglesColor`): Exposure went from red to yellow, Avoidance from black to green and Treachery from green to red.

Crushing trinkets had good and bad chance rolls swapped, and the migration swaps them back. A Crushing trinket made on a server that had the 2026-12-22 fix but not the paces would be swapped the wrong way.

## Effects as built

| Effect | Pace | Changed | Typical, 10% crit | Typical, 50% crit | Best, 10% crit |
|---|---|---|---:|---:|---:|
| Aggression / Avoidance | Fast | | ±16% threat | same | ±23% |
| Treachery, always behind | Fast | | +11% | +18% | +14% |
| Exposure | Fast | 10% critical chance for 15 s (was 5% for 10 s) | +8% | +6% | +9% |
| Evasion | Fast | any hit goes one step better: full hit to glancing, glancing to evade (was glancing only) | -8% physical | same | -11% |
| Absorption, against casters | Fast | | -14% magic | same | -19% |
| Reduction | Fast | | -12% mana | same | -25% |
| Might | Standard | | +8% | +5% | +11% |
| Assailment | Standard | | +2% | +17% | +3% |
| Crushing | Standard | chance was 70-90% | +2% | +17% | +3% |
| Swift Killer I / VII | Standard | half the speed, but it adds to the weapon's own Swift Killer | +6% / +9% | same | +9% / +13% |
| Intensity | Standard | | +7% | same | +14% |
| Shielding | Standard | | -10% damage taken | same | -15% |
| Duplication | Long | chance was 10-30% | +8% | same | +11% |
| Detonation, Protection, Vulnerability, Artifice, Growth | Standard | | not modelled | | |

- **Swift Killer** used the same spell category as a Swift Killer spell on the weapon, and only the higher level of the two counts. So on a weapon with an equal or better one, the trinket did nothing, and at half strength it could have replaced a faster one. It has its own category now (`SigilTrinketSwiftKiller`).
- **Duplication** stays at one copy. A second copy would make it +15%.
- **Assailment and Crushing** stay Standard. Fast would take Assailment to about +30% at 50% critical chance.

## New effects

17 effects, in `Player_SigilTrinketEffects.cs`. Every skill has exactly four choices, counting the shared ones.

| Skill | Has | New |
|---|---|---|
| War | Duplication, Shielding, Detonation, Crushing | |
| Life | Duplication, Shielding, Protection, Vulnerability | |
| Shield | Might, Aggression | Rallying, Bastion |
| Two-Handed | Might, Aggression | Rallying, Reaping |
| Dual Wield | Assailment, Swift Killer | Pursuit, Flurry |
| Missile | Assailment, Swift Killer | Pursuit, Longshot |
| Physical Defense | Evasion | Bracing, Grit, Reflexes |
| Magic Defense | Absorption | Negation, Attunement, Retribution |
| Perception | Exposure | Precision, Scrutiny, Guidance |
| Deception | Avoidance, Treachery | Misdirection, Shadows |

| Effect | Pace | What it does | Estimate |
|---|---|---|---|
| Rallying | Fast | a block, or a parry with a two-hander, gives you and fellows within 30 m the Sigil Shield for 10 s | -5% taken at 5% block or parry, -11% at 15%, for everyone |
| Bastion | Fast | after a block, the next 2 hits within 10 s are blocked too | -7% taken at 5% block, -15% at 15% |
| Reaping | Fast | an attack above 50% power also hits one more enemy in reach for half damage | +8%, nothing on a lone enemy |
| Pursuit | Fast | when your attack is evaded, the next can't be, and you get the stamina back | +8% |
| Flurry | Long | a hit above 50% power adds two off-hand strikes | +9% |
| Longshot | Fast | a shot from 5 m or more deals more damage by distance, up to +50% at 30 m | +8% at full range |
| Bracing | Long | a hit for more than 20% of your health is cut by 75% | |
| Grit | Fast | being attacked restores 10% of your stamina, hit or not | |
| Reflexes | Fast | a full evade gives Swift Killer at half strength for 10 s; it adds to the trinket's and the weapon's | |
| Negation | Fast | a harmful debuff is cancelled | |
| Attunement | Standard | elemental damage, from weapons too, gives you protection from that element for 10 s, on top of any other protection | |
| Retribution | Fast | fully resisting a spell gives the Sigil Damage Boost for 10 s | |
| Precision | Fast | your glancing blow becomes a full hit | +9% |
| Scrutiny | Fast | Expose Weakness spreads to two enemies within 10 m of the target; monsters only | |
| Guidance | Fast | Expose Weakness gives you and fellows within 30 m 5% critical chance for 15 s; it adds to Exposure's | |
| Misdirection | Fast | a monster that hits you loses half its threat towards you, if it has someone else to attack | |
| Shadows | Long | when a creature would detect you, you stay hidden, and nothing can detect you for 5 s | utility |

- **Rallying**: the second draft dropped it for triggering too rarely. That was wrong: a high chance and a buff for the whole fellowship make up for it.
- **Shadows**: hooks the failed check in `Player.TestStealth`. The 5 seconds are the protection Smokescreen's vanish already gives.
- **Duplication and Shielding** are shared by Life and War since 2026-12-23. War-only ones become the shared one when they load, and so does what an unopened box gives. Shielding also triggers on Void spells.
- **Duplication on Life spells** copies those that heal, harm or drain on the spot, fellowship ones included, and Martyr's (`SigilTrinket.CanDuplicate`). A copy of Martyr's costs no health, and hits as hard as the original. It doesn't copy Infuse, whose copy would cost the caster's vitals again, nor enchantments (Vitality Mend), whose copy would only refresh the first.
- **Artifice, Growth, Intensity and Reduction** are retired since 2026-12-23: they don't drop and the vendor doesn't sell them. Players hardly used Artifice and Growth, and Intensity and Reduction are the only effects with a stat of their own. The ones players have keep working, and unopened boxes still give them (`SigilStatConfig.Retired`).
- **Left out**: Sundering, Retaliation, Laceration, Ambush, Execution, Rupture, Harmony and the rest of the first list, for later.

Rules they share:

- An effect checks that it would do something before it rolls, so a trigger never spends a use for nothing.
- Bastion's own blocks don't trigger Bastion again. They do trigger Rallying.
- A cleave hit never triggers or uses up Pursuit, Precision or Longshot.
- A buff's level follows the wearer's weapon, also on fellows. Lingering makes it longer; it does nothing for Bastion and Shadows.
- Every effect that drops has five boxed trinkets on the vendor (1010212).

## Fixed 2026-12-22

- Compass and Puzzle Box effects rolled their trigger twice per attack.
- Treachery was checked again after the damage was dealt, spending a charge for nothing.
- Treachery only counted hits from behind, not every sneak attack: specialized Deception has a wider arc and can sneak attack from the front.
- The wearer's ward shortened Swift Killer's buff, as if its lower weapon time were a debuff.
- Crushing's best chance rolls gave its worst chances.
- Shielding did nothing on Void spells, but spent the charge and cooldown.
- Exposure gave critical damage in place of the 5% critical chance in its text.
- Assailment, Swift Killer and Exposure ignored the weapon's tier.
- Buffs for the wearer were aimed at the enemy, so they failed on one that's immune to non-projectile magic.
- Swift Killer's buff takes its duration from the item text (10 s, more with Lingering), not from the spell.
- A spell on a character twice, once from a trinket in its own category (Swift Killer), could get the same layer both times. That's one key in the shard database, so saving the character could fail, and the wrong one could be removed. Layers are now unique per spell.
- The boxed Goggles of Avoidance on the vendor gave Goggles of Treachery. Treachery has boxes of its own now.
- Level ups never improved Intensity's intensity or a Compass's health reservation.

## To check in game

- How long the Life scarabs' spells last.
- Swift Killer from a trinket next to a cast one: both show, each runs out on its own, and the character logs out and in.
- Flurry: the two strikes land with the off-hand weapon's damage, with no animation of their own.
- Shadows: walk past a creature that would detect you. Then the same with Smokescreen.
- Bastion and Rallying against several monsters at once, and in a fellowship.
- Misdirection: the monster turns to the other target.
