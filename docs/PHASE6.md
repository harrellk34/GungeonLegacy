# Phase 6 balance review

> Historical baseline. Phase 7 lowered Prismatic Luck growth to 1.55. The current total is 13,010 shards for Prismatic Luck and 126,600 for all 207 ranks at 1x. Ballistics is unchanged.

All values use 1x settings. For each rank already owned r, the next price is 5 times the ceiling of (base times growth^r divided by 5). First and last are individual purchases. Total sums each rounded price. Effects compare the first purchase with the cap before native rounding, other items and mode restrictions. See [settings](SETTINGS.md) for scaling and [eligibility](PHASE2.md) for exceptions.

| Upgrade | Ranks | First | Last | Total | First to maximum | Practical limit or interaction |
|---|---:|---:|---:|---:|---|---|
| Ballistics | 40 | 45 | 3,145 | 30,165 | 1.05x to 3x damage | Last step adds just 1.69% relative damage |
| Rapid fire | 20 | 60 | 1,010 | 6,965 | 1.05x to 2x rate | Doubles continuous ammo demand at cap |
| Quick hands | 20 | 55 | 785 | 5,680 | 0.9524x to 0.50x reload time | A 2 s reload saves 0.095 s initially and 0.026 s on the last step |
| Vitality | 5 | 250 | 2,625 | 5,595 | +1 to +5 hearts or +2 to +10 starting Robot armor | Robot repair ceiling rises from 8 to 16 |
| Footwork | 20 | 65 | 785 | 5,960 | 1.03x to 1.60x speed | Same distance takes 37.5% less time at cap |
| Precision | 10 | 55 | 410 | 1,845 | 0.96x to 0.60x spread | Zero spread gains nothing |
| Boss hunter | 10 | 130 | 970 | 4,340 | 1.05x to 1.50x boss damage | Multiplies Ballistics to 4.5x before caps |
| Echo rounds | 5 | 500 | 3,710 | 8,650 | +10 to +50 percentage points | 10 to 50 expected successes per 100 eligible rolls from zero |
| Limit breaker | 1 | 5,000 | 5,000 | 5,000 | Projectile cap bypass | Zero benefit below the cap, no flat damage |
| Scavenger | 20 | 55 | 665 | 5,055 | 1.10x to 3x enemy money | One team factor before rounding |
| Deep pockets | 20 | 45 | 460 | 3,690 | 1.10x to 3x magazine | Nominal 10 becomes 11 to 30, small clips can lose gains to rounding |
| Bottomless reserves | 1 | 4,500 | 4,500 | 4,500 | Refill eligible guns to 100% | Reloads remain, infinite guns gain nothing |
| Field medic | 5 | 350 | 2,925 | 6,605 | Every 12 to 4 clears | 1, 1, 1, 2, 3 triggers in 12 clears from zero, up to 1.5 hearts or 3 armor at cap |
| Locksmith | 2 | 650 | 1,625 | 2,275 | +1 to +2 shared keys per eligible floor | 5 to 10 over five floors |
| Haggler | 10 | 100 | 925 | 3,875 | 0.97x to 0.70x ordinary prices | Combined with Scavenger gives up to 4.29x enemy-funded purchasing power before rounding |
| Treasure hunter | 10 | 180 | 1,550 | 6,630 | 4% to 40% chance of +1 tier | 0.4 to 4 expected upgrades per ten eligible D-A draws before overrides |
| Prismatic luck | 5 | 900 | 7,520 | 16,980 | 1% to 5% conversion | At least one in ten independent eligible rolls rises from 9.56% to 40.13% |
| Prepared for war | 3 | 900 | 3,970 | 6,760 | 1 to 3 cumulative items | AK-47, then homing from Crutch, then +3 Coolness from Ballot |

## Pacing and decisions for owner review

The 207 ranks cost 130,570 shards. A model floor with 40 ordinary kills, 10 clears and one single-actor boss pays 115 on floor one. Five such floors pay 675 (200 kills + 150 clear shards + 325 boss shards). That implies 194 five-floor runs for everything at 1x, 774 at 0.25x or 97 at 2x, carrying fractions between runs. These are scenarios, not observed run averages. A first-floor wallet can buy Ballistics and Rapid fire for 105, giving an ideal 1.1025x burst rate. Maxing both gives 6x before reloads and caps, or 9x against bosses with Boss hunter. Echo outcomes are separate.

No tuning applied. Evaluate these independently against the same baseline.

- Trial Ballistics growth of 1.105 instead of 1.115. This would lower the total from 30,165 to 22,910. It consumes 23.1% of the entire wallet today. Compare time to finish and late boss kill times with Limit breaker before reducing the grind.
- Trial Prismatic luck growth of 1.55 instead of 1.70. This would reduce the total from 16,980 to 13,010. Its current last point costs more than all ten Treasure hunter ranks. Before Rat completion, two eligible Keep placements give only a 9.75% chance of any conversion at cap. Measure eligible placements and actual conversions separately.
- Keep Prepared for war at 900 / 1,890 / 3,970 pending matched early-floor runs. Compare clear time, hits taken and reward frequency at each step. Check whether the guaranteed gun and homing crowd out early purchases. Leave other curves unchanged pending play data.

## Save compatibility

Schema 1 keeps the same upgrade IDs. A fresh eligible run grants player one pickup 15, then also 240, then also 115 by rank. The journal calls 115 Ballot even though its prefab is ZShirt. Random-gun characters may substitute the gun. Unfinished deliveries use pendingStarter bits 1, 2, 4 for the ordered slots and 8 for Robot armor. New pending masks include starterCatalog=2. An unmarked pending mask keeps the older 15/134/131 mapping until completion or a new run. Missing masks on older saves schedule nothing. Completed receipts never trigger replacement gear on Continue.

The optional shardRemainder holds 0 through 9,999,999 units. Missing means zero. Only whole shards can be spent. A zero-whole payout still marks progress dirty. Normal save timing and the existing crash window apply. Invalid fractions or unknown catalogs block loading. Back up before downgrading since older builds can drop optional fields and misinterpret unfinished new slots.
