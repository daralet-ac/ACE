# Trophy test plan

Status on 2026-12-23. "Server" checks ran on a real local server with fake players, using the staged code, the updated world data and dat 30130. "Client" checks need someone logged in.

## Done on the server

| Area | What was checked | Result |
|---|---|---|
| Crafter locations | Each capital has one Leather Crafter, Ivory Crafter, Stone Collector and Trophy Collector, and no Trophy Smith | Passed |
| Drops | All 679 creatures that drop generic trophies, 60 rolls each: 19,754 trophies, 1,994 different names. Tier, quality range, value, prefix, name and icon | Passed (1) |
| Real kills | 57 creatures killed in the world, 35 trophies found in their corpses | Passed |
| Stacks | Different creatures or tiers don't merge, the same ones do, and a split keeps the name, icon and value | Passed |
| Full pack, answering No | The trophy is kept and no gear is given | Passed |
| Trades | 378 trades by giving the item and answering Yes, with all of the new gear: every trade at 4213 Leather, 3925 Ivory and 3921 Stone, and every fifth at 4215 and 3926. Right item, requirement or level, prefix, value, property rating, backpack slots or potion count, one trophy taken, and the gear can't be upgraded | Passed |
| Gear rolls | 150 rolls of every trophy item: exactly one special property, stats that vary and beat the item's base, and no upgrade flag | Passed |
| Older trophies | A trophy with no saved tier loads with a plain name and a tier from its quality | Passed |
| Save and load | A trophy keeps its creature name, icon and tier | Passed |
| Collector prices | 100 x quality squared, for qualities 1 to 10 | Passed |
| Essences | The same essence whichever creature or tier the trophy came from | Passed |
| Golem hearts | 79 pairs of NPC and retail heart still accept the new hearts, and the carving recipes match the retail ones | Passed |
| Trophy Pouch contract | Now sends players to a Leather Crafter, and no other contract changed | Passed |

(1) 45 names were flagged by the check itself: Salty Bones and similar creatures drop a "Salty Bone", which is intended.

## To do in the client

1. Copy dat 30130 to the client and log in.
2. Kill a few creatures of the same type and tier (Water and Mud Golems, for example) and compare the trophy icons and names.
3. Examine a trophy: the Trophy Type, Tier and Quality lines should read clearly.
4. Trade one trophy at each crafter: read the Yes/No prompt, then examine and wear the gear.
5. Check that the gear's icons and models look right, weapons in hand included. The robe, shield and greataxe matter most, as their looks were picked from icons.
6. Trade for a Banderling Backpack with no free pack slot, then with one. Fill the pack past 24 items.
7. Sell a stack to the Trophy Collector and check the price in the vendor window.
8. Deposit, withdraw and sort trophies in the bank.
9. Make an essence with a solvent and use it.
10. Take the Trophy Pouch contract and check that its text says Leather Crafter.
11. Check the market's Trophy Type filter.

## Found while testing

- No creature that drops trophies is above level 51 yet, so tier 6 and 7 trophies (250 and 270 gear) can't be found, and nothing Peerless drops. Archetype creatures will go up to level 100, so tier 7 will only come from level 100 creatures. Many higher-level retail creatures won't be used as they are.
- K'nath Chrysalis (1001671, 2009055) and Shallows Fiend Fang (2009096) still say a trophy smith would want them, but no NPC takes them.
