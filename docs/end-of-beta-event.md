# Daralet End of Beta Event

While the world event `DaraletEndOfBetaEvent` is on, players earn account-wide points on three tracks. Each track unlocks rewards for the whole account at 10, 50 and 100 points. The code is in `apps/server/Managers/EndOfBetaEvent.cs`, and players check their progress with `/endofbeta`.

## Points

| Track | How | Points |
|---|---|---|
| Arena | Finish a 3v3 / 2v2 / 1v1 match (win, lose or draw) | 3 / 2 / 1 |
| Arena | Watch a match to its end as a spectator | 1 |
| Capstone | Finish a capstone run with 3+ / 2 / 1 accounts in the fellowship | 3 / 2 / 1 |
| Market | List an item for 5,000+ pyreals; the point is pending until it sells, or expires and is claimed back (seller) | 1, up to 50 |
| Market | Buy a listing of 5,000+ pyreals (buyer) | 1, up to 50 |

- Each account earns once per match or run, however many of its characters were in it. In the arena, an account that both fought and watched gets the fighter's points.
- Market listings:
  - The point is pending from listing, which has to happen while the event is on. It becomes a point when the listing sells, or expires and its item is claimed back at the Market Broker, even after the event ends.
  - Cancelling the listing takes the pending point away, as does buying it from your own account. A listing whose item can't be restored (missing, or already out of escrow) loses it too.
  - Each item (by its biota) earns a listing point once. Relisting an item that expired earns nothing.
  - Earned and pending listing points together can't pass 50. Only earned points count toward the tiers.
  - Listings made before the event earn nothing.
- Buying from your own account earns no purchase point.
- A capstone counts when CapstoneRunTracker records the run (the capstone leaderboard's runs): the boss kill, or the completion quest. A run in progress over a server restart isn't recorded, so it earns nothing.
- Points are only earned while the event is on, except a pending listing point that resolves later. Points and unlocks are kept when it ends.

## Quest flags

All are `ACCOUNT_` quests, so content and `/style` (an ItemStyles QuestFlag) can check them like any other quest.

- Points (NumTimesCompleted is the count): `ACCOUNT_EndOfBetaArenaPoints`, `ACCOUNT_EndOfBetaCapstonePoints`, `ACCOUNT_EndOfBetaMarketListingsPoints`, `ACCOUNT_EndOfBetaMarketPurchasesPoints`
- Listed items: `ACCOUNT_EndOfBetaListedItem<biota id>`, 1 while its point is pending, 2 once earned. Erased when a pending point is taken away.
- Login: `ACCOUNT_EndOfBetaEventLogin`, stamped the first time any of the account's characters is in the world while the event is on (characters already online get it when the event starts).
- Unlocks: `ACCOUNT_Beta<Arena|Capstone|Market><10|50|100>`, e.g. `ACCOUNT_BetaArena10`, `ACCOUNT_BetaCapstone50`, `ACCOUNT_BetaMarket100`. Every tier reached is stamped, and a tier missed earlier is caught up on the next point.

## Rewards

Each track has three tiers, at 10, 50 and 100 points, and logging in during the event is a tenth reward. The rewards are /style looks for cloaks: 10 alternate cloak styles in the dat (clothing tables 0x100407EB to 0x100D07EB), each locked to one of the 9 tier flags or ACCOUNT_EndOfBetaEventLogin by its `ItemStyles` entry on the cloak weenies (`ClothingBase|Name|QuestFlag|`, e.g. `0x10xxxxxx|Delver's Mantle|ACCOUNT_BetaCapstone100|`). Which style goes with which tier is set there, in the world database, not in code.

Content also gives the 10-point arena and capstone tiers a weapon /style recolour on the elemental weapons: `|Gladiator|ACCOUNT_BetaArena10|palette=1001` and `|Delver|ACCOUNT_BetaCapstone10|palette=1002`.

## Running it

The event needs a row in the world database's `event` table:

```sql
DELETE FROM `event` WHERE `name` = 'DaraletEndOfBetaEvent';

INSERT INTO `event` (`name`, `start_Time`, `end_Time`, `state`, `last_Modified`)
VALUES ('DaraletEndOfBetaEvent', -1, -1, 3 /* GameEventState.Off */, '2026-11-28 00:00:00');
```

Start and stop it with `/event start DaraletEndOfBetaEvent` and `/event stop DaraletEndOfBetaEvent` (or Discord `/event`). Or set `start_Time` and `end_Time` (unix seconds) to run it on a schedule.

The server reads the `event` table only when it starts, so the row has to be in the world database before the server boots (or restart it after adding the row). `/event start` and `/event stop` change the state in memory only: after a restart the event goes back to the row's `state`. To keep it on through restarts while it runs, set the row's `state` to 4 (`GameEventState.On`), or use `start_Time` / `end_Time`.

## Website page

The website has an End of Beta Event page (`#endofbeta`) with how to earn points, the rewards, and live standings. It is an opt-in page: hidden until you switch it on from the VPS with `daralet-site show-page endofbeta`, and off again with `daralet-site hide-page endofbeta` (see the website repo's `deploy/SITE-TOGGLES.md`).

Between sessions, leave the page shown and mark it paused so players can see when the next session starts: `daralet-site event endofbeta paused --next 2027-01-05 18:00 America/New_York`, then `daralet-site event endofbeta live` when you `/event start` it again. The game keeps event state in memory only, so the website can't read it from the server; switch both. When the event is over for good, `daralet-site event endofbeta concluded` moves it to the Past events list on Community & Events, where players can still open the page and its final standings.

Its standings come from the Market API's `GET /api/events/endofbeta?limit=25` (`apps/market-api/EndOfBetaRepository.cs`), which reads the points quests above from `account_quest_registry`:

- Each account is listed by its most recently played character. Staff accounts (access level above Advocate) are left out entirely, and an account whose listed character is on `@leaderboard exclude` is left off the rankings but still counted in the totals.
- The market board ranks listing and purchase points added together, as the market rewards do.
- It also returns how many accounts have taken part, how many have the login style, and how many have reached each tier per track.

If the point quest names or tiers in `EndOfBetaEvent.cs` change, change them in `EndOfBetaRepository.cs` too.
