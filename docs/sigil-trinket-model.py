#!/usr/bin/env python3
"""
Sigil Trinket value model: what each effect is worth to a wearer, averaged over a long fight.

Run:  python3 docs/sigil-trinket-model.py

A trigger's cycle is its cooldown plus the average wait for the next trigger: the time between opportunities / the
chance that one is taken. Buffs count for their duration out of each cycle. Damage is relative to the same character
without the trinket. "Typical" is the middle of the loot range, "best" its top roll before tinkers and level ups.

Assumptions: 1.5 s per weapon hit, 2.5 s per spell, a monster hit every 1.25 s (combat-balance-model.py), crits for 2x,
10 s buffs (12 s for Crushing). Spell durations live in the client dat, which
isn't in this repo, so "10 s" is taken from the item text.
"""

HIT, CAST, MONSTER_HIT, MONSTER_SPELL = 1.5, 2.5, 1.25, 3.0


def cycle(cooldown, chance, opportunity_seconds):
    return cooldown + opportunity_seconds / chance


def share(duration, cyc):
    return min(1.0, duration / cyc)


def crit_boost(crit, bonus, uptime):
    """a critical damage rating bonus: crits are worth 2x, and the rating multiplies them"""
    return uptime * crit * 2 * bonus / (1 + crit)


def rows(cooldown, chance, crit):
    """the effects before paces"""
    cd, p = cooldown, chance
    crush_p = 1 - (1 - p) / 2.5
    base = 1 + crit

    def one_hit(extra_hits, every, chance=p, cooldown=cd, action=HIT):
        """extra damage worth `extra_hits` average non-critical hits, once per cycle"""
        return extra_hits / (cycle(cooldown, chance, every) / action * base)

    yield "Might", "damage", one_hit(1.0, HIT / (1 - crit))
    yield "Aggression", "threat", HIT / cycle(cd, p, HIT)
    yield "Assailment", "damage", crit_boost(crit, 0.5, share(10, cycle(cd, p, HIT / crit)))
    yield "Swift Killer (27% speed)", "damage", share(10, cycle(cd, p, HIT)) * (1 / 0.79 - 1)
    yield "Swift Killer VII (37% speed)", "damage", share(10, cycle(cd, p, HIT)) * (1 / 0.73 - 1)
    yield "Treachery (always behind)", "damage", one_hit(2.0, HIT / crit)
    yield "Avoidance", "threat", -HIT / cycle(cd, p, HIT)
    yield "Exposure (Expose every 15 s)", "damage", share(10, cycle(cd, p, 15)) * 0.05 / base
    yield "Duplication", "damage", one_hit(base, CAST, p * 0.4, cd * 2, CAST)
    yield "Crushing", "damage", crit_boost(crit, 0.5, share(12, cycle(cd, crush_p, CAST / crit)))
    yield "Intensity (one spell)", "damage", one_hit(base * p, CAST, action=CAST)
    yield "Shielding (24 rating)", "damage taken", -share(10, cycle(cd, p, CAST)) * (1 - 100 / 124)
    yield "Reduction (one spell)", "mana cost", -p * CAST / cycle(cd / 2, p, CAST)
    for evade in (0.18, 0.5):
        glancing = evade / 3
        taken = 1 - evade / 3 - glancing * 0.5
        yield f"Evasion ({evade:.0%} evade chance)", "physical taken", (
            -0.5 / (cycle(cd / 2, p, MONSTER_HIT / glancing) / MONSTER_HIT * taken)
        )
    yield "Absorption (vs casters)", "magic taken", -0.5 * MONSTER_SPELL / cycle(cd / 2, p, MONSTER_SPELL)


# cooldown and chance at the worst, typical and best loot roll
FAST = ((10, 0.75), (7.5, 0.875), (5, 1.0))
STANDARD = ((20, 0.5), (15, 0.625), (10, 0.75))
LONG = ((40, 0.75), (30, 0.875), (20, 1.0))


def paced(roll, crit):
    """the effects as built, at a loot roll (0 worst, 1 typical, 2 best)"""
    base = 1 + crit
    fast, standard, long = FAST[roll], STANDARD[roll], LONG[roll]
    power = (0.25, 0.5, 0.75)[roll]  # intensity, reduction

    yield "Aggression / Avoidance", "Fast", "threat", HIT / cycle(*fast, HIT)
    yield "Treachery (always behind)", "Fast", "damage", 2 / (cycle(*fast, HIT / crit) / HIT * base)
    yield "Exposure (Expose every 15 s)", "Fast", "damage", fast[1] * 0.10 / base
    yield "Evasion", "Fast", "physical taken", -0.5 / (cycle(*fast, MONSTER_HIT) / MONSTER_HIT * 0.91)
    yield "Absorption (vs casters)", "Fast", "magic taken", -0.5 * MONSTER_SPELL / cycle(*fast, MONSTER_SPELL)
    yield "Reduction", "Fast", "mana cost", -power * CAST / cycle(*fast, CAST)
    yield "Might", "Standard", "damage", 1 / (cycle(*standard, HIT / (1 - crit)) / HIT * base)
    yield "Assailment", "Standard", "damage", crit_boost(crit, 0.5, share(10, cycle(*standard, HIT / crit)))
    yield "Crushing", "Standard", "damage", crit_boost(crit, 0.5, share(12, cycle(*standard, CAST / crit)))
    yield "Swift Killer I", "Standard", "damage", share(10, cycle(*standard, HIT)) * (1 / 0.90 - 1)
    yield "Swift Killer VII", "Standard", "damage", share(10, cycle(*standard, HIT)) * (1 / 0.87 - 1)
    yield "Intensity", "Standard", "damage", power * CAST / cycle(*standard, CAST)
    yield "Shielding (24 rating)", "Standard", "damage taken", -share(10, cycle(*standard, CAST)) * (1 - 100 / 124)
    yield "Duplication", "Long", "damage", CAST / cycle(*long, CAST)


def new_effects(crit):
    """the new effects, at a typical roll"""
    base = 1 + crit
    fast, long = FAST[1], LONG[1]
    # a same-level monster (skill 350 v 300) fully evades 27% of attacks and turns 27% into glancing blows
    evade = 0.82 / 3
    average = 1 - evade - evade / 2
    every = cycle(*fast, HIT / evade) / HIT
    yield "Precision, Fast", "damage", 0.5 / (every * average)
    yield "Pursuit, Fast", "damage", (1 - average) / (every * average)
    yield "Reaping, Fast, 2+ enemies", "damage", 0.5 * HIT / cycle(*fast, HIT)
    yield "Longshot, Fast, +50% on a shot", "damage", 0.5 * HIT / cycle(*fast, HIT)
    yield "Flurry, Long, two extra strikes", "damage", 2 * HIT / cycle(*long, HIT)
    for block in (0.05, 0.15):
        blocked = cycle(*fast, MONSTER_HIT / block)
        yield f"Rallying, Fast, {block:.0%} block or parry", "taken, fellowship", -share(10, blocked) * (1 - 100 / 124)
        yield f"Bastion, Fast, next 2 hits, {block:.0%} block", "taken", -2 * MONSTER_HIT / blocked


def main():
    cases = (("typical, 10% crit", 15, 0.5, 0.1), ("best, 10% crit", 10, 0.75, 0.1), ("best, 30% crit", 10, 0.75, 0.3))
    tables = [list(rows(cd, p, crit)) for _, cd, p, crit in cases]
    print("| Effect | Changes | " + " | ".join(c[0] for c in cases) + " |")
    print("|---|---|" + "---:|" * len(cases))
    for i, (name, what, _) in enumerate(tables[0]):
        print(f"| {name} | {what} | " + " | ".join(f"{t[i][2]:+.1%}" for t in tables) + " |")

    print("\n| As built | Pace | Changes | Worst, 10% crit | Typical, 10% | Best, 10% | Typical, 30% | Typical, 50% |")
    print("|---|---|---|---:|---:|---:|---:|---:|")
    columns = [paced(0, 0.1), paced(1, 0.1), paced(2, 0.1), paced(1, 0.3), paced(1, 0.5)]
    for row in zip(*columns):
        print(f"| {' | '.join(row[0][:3])} | " + " | ".join(f"{cell[3]:+.1%}" for cell in row) + " |")

    print("\n| New | Changes | Typical, 10% crit |\n|---|---|---:|")
    for name, what, value in new_effects(0.1):
        print(f"| {name} | {what} | {value:+.1%} |")

    print("\nFighting time per full trinket (500 uses, 1000 on Fast, 250 on Long), triggering on hits:")
    for name, pace, uses in (("Fast", FAST, 1000), ("Standard", STANDARD, 500), ("Long", LONG, 250)):
        print(f"  {name}: every {cycle(*pace[1], HIT):.1f} s, {uses * cycle(*pace[1], HIT) / 3600:.1f} h")

    print("\nThe same effect at different paces (one crit-sized bonus hit per trigger, 100% of eligible hits):")
    for label, cd, p in (("3 s, 60%", 3, 0.6), ("6 s, 90%", 6, 0.9), ("15 s, 50%", 15, 0.5), ("40 s, 90%", 40, 0.9)):
        print(f"  {label}: every {cycle(cd, p, HIT):.1f} s on hits, every {cycle(cd, p, HIT / 0.1):.1f} s on 10% crits")

    print("\nDouble-roll fix, longer wait between triggers (15 s cooldown):")
    for label, every in (("on hits", HIT), ("on 10% crits", HIT / 0.1)):
        for p in (0.25, 0.5, 0.75):
            print(f"  {label}, {p:.0%}: {cycle(15, 1 - (1 - p) ** 2, every):.1f} s -> {cycle(15, p, every):.1f} s")


main()
