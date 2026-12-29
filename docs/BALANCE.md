# Balance

Written by `tests/bot/run.sh balance`. The numbers come from three pretend players who play the real rules through `Step`, one thirtieth of a second at a time, from the first marble to the credits. Do not edit by hand.

- **Careful**: turns the pipe well, lets go within a tenth of the note, looks at the wall every 2 seconds, rests 8 seconds in every 100, chases orders, and tries odd combinations now and then.
- **Sloppy**: hardly turns, misses the note about half the time, looks at the wall every 15 seconds, rarely changes a dial.
- **Nearly idle**: plays for the first 12 minutes, then one minute in every four or five. Never turns the pipe.

## Milestones

Range over three seeds.

| | Goal | Careful | Sloppy | Nearly idle |
| --- | --- | --- | --- | --- |
| First sale | 3 s | 2.7 s to 3.5 s | 2.4 s to 4.0 s | 2.4 s to 3.8 s |
| First upgrade | under 30 s | 8.0 s to 10.0 s | 15.0 s | 8.0 s to 32.0 s |
| Second dial | 2 min | 40.0 s to 44.0 s | 0:01:11 to 0:01:15 | 0:01:12 to 0:01:52 |
| First person | 8 min | 0:02:05 to 0:02:45 | 0:04:39 to 0:07:31 | 0:04:48 to 0:08:00 |
| The Square opens | 15 min | 0:10:58 to 0:11:28 | 0:20:49 to 0:24:13 | 0:22:31 to 0:34:25 |
| The Harbour opens |  | 0:38:38 to 0:40:55 | 1:05:45 to 1:13:24 | 1:55:12 to 2:21:39 |
| The Observatory opens |  | 1:25:27 to 1:39:33 | 2:24:14 to 2:25:24 | 3:56:19 to 4:22:14 |
| The Crater opens |  | 2:23:31 to 2:30:30 | 3:41:10 to 3:49:12 | 6:12:06 to 6:52:16 |
| Re-melt 1 | 35 to 50 min | 0:36:25 to 0:38:23 | 0:59:58 to 1:04:39 | 1:37:02 to 2:00:33 |
| Re-melt 2 |  | 1:10:16 to 1:23:23 | 2:00:10 to 2:04:33 | 3:27:31 to 3:42:29 |
| Re-melt 3 |  | 1:48:48 to 1:59:29 | 2:50:20 to 2:54:37 | 4:40:52 to 5:15:08 |
| Re-melt 4 |  | 2:33:45 to 2:38:19 | 3:53:14 to 4:04:46 | 6:28:52 to 7:16:58 |
| Credits | 3.2 to 4 h, under 6 h, under 10 h | 3:10:07 to 3:17:45 | 4:50:29 to 5:26:22 | 8:26:29 to 9:16:12 |
| Longest wait for something to buy or do | 4 min | 0:03:01 to 0:03:18 | 0:03:31 to 0:03:51 | 0:05:14 to 0:05:25 |
| The same, not counting trips coming back |  | 0:08:01 to 0:09:13 | 0:07:04 to 0:13:04 | 0:14:05 to 0:20:08 |

The last row is the weak spot: late in the Observatory and the Crater there can be a stretch where nothing on the wall is affordable and only trips, orders, styles and the light move.

Back to the old income after each re-melt, as a share of the time the run before it took (goal: under a third):

| | Careful | Sloppy | Nearly idle |
| --- | --- | --- | --- |
| Re-melt 1 | 2%, 3%, 2% | 2%, 2%, 2% | 1%, 4%, 1% |
| Re-melt 2 | 2%, 3%, 4% | 6%, 5%, 4% | 5%, 4%, 6% |
| Re-melt 3 | 7%, 7%, 10% | 26%, 8%, 4% | 6%, 3%, 8% |
| Re-melt 4 | 10%, 9%, 6% | 16%, 29%, 5% | 41%, 4%, 13% |

## What the dials are worth

Per second at the pipe, same good hands, bottles, everything owned, against Free, Plain, Clear. Each dial on its own; they multiply.

**Shapes**: Free 1.0, Block 1.7, Jacks 1.6, Paddle 1.9, Optic 1.6, Long Drop 2.4, Twin 2.9.

**Skins**: Plain 1.0, Cane 1.4, Murrine 2.2, Silver Leaf 2.2, Thread 1.6, Crackle 1.9.

**Colours, with all the sand and frit**: Clear 1.0, Amber 3.4, Sea 4.4, Cobalt 4.2, Ruby 4.7, Vaseline 5.7, Moon 12.1.

**Letting go at (1 is the note)**: 0.50 0.3, 0.75 0.5, 0.90 0.9, 1.00 1.0, 1.20 1.0, 1.33 1.5, bursting 0.7.

## The rules behind it

- A piece is worth its kind's base × size^1.7 × evenness × thinness × daring × shape × skin × colour × furnace × hearts, then × (1 + 0.12 per link of the chain). The first of each named style pays ×5, an order ×3 (×5 with a clear heart).
- Light is the 0.27 power of value, so a ten times better piece gives not quite twice the light. Everybody finishes a place; good glass finishes it sooner. People's pieces give half as much light again.
- Every heart adds 30% of the starting value to everything, for good. Levels taken into a re-melt come back at a tenth of the price; `BuyBack()` takes them all down at once.
- Returning something gives back exactly what was paid, and the price stays where it was, so nothing can be milked.
- Prices live in `Rules/Prices.cs` and are bent to the plan in `tests/bot/Retime.cs` by `tests/bot/run.sh retime`.

## Careful: the whole evening

Seed 7. First times only: things bought back after a re-melt are left out.

| Time | What | Glints left | Per second |
| --- | --- | --- | --- |
| 10.0 s | Furnace 1 | 1.5 | 0.2 |
| 30.0 s | Bigger Gather beads | 4.2 | 0.7 |
| 42.0 s | Cherrywood Block | 6.9 | 2.1 |
| 50.0 s | Amber | 23 | 5.5 |
| 0:01:19 | Lungs 1 | 10 | 5.6 |
| 0:01:47 | Furnace 2 | 22 | 8 |
| 0:02:21 | Candy Cane | 81 | 11 |
| 0:02:25 | Gaffer's Chair 1 | 620 | 34 |
| 0:02:25 | Good Coal 1 | 260 | 34 |
| 0:02:45 | Wick | 30 | 25 |
| 0:03:23 | Bigger Gather baubles | 54 | 19 |
| 0:04:04 | Cheeks | 157 | 37 |
| 0:04:40 | Welsh Flannel Mitts 1 | 30 | 49 |
| 0:05:24 | Furnace 3 | 41 | 59 |
| 0:06:15 | Whistle Tip 1 | 139 | 64 |
| 0:07:13 | Jacks | 177 | 70 |
| 0:08:04 | Bigger Gather bottles | 19 | 76 |
| 0:08:44 | Juno | 592 | 170 |
| 0:09:27 | Door Bell 1 | 726 | 207 |
| 0:11:26 | **The Bench is lit** (246 pieces) | 30.1k | 248 |
| 0:11:28 | **The Square opens** | 26.4k | 236 |
| 0:11:40 | Cork Paddle | 1,171 | 577 |
| 0:12:34 | Copybook | 6,676 | 1,304 |
| 0:13:35 | Furnace 4 | 533 | 1,099 |
| 0:13:59 | Optic Mould | 78.6k | 1,800 |
| 0:14:05 | Lungs 2 | 1,382 | 2,032 |
| 0:15:04 | Cart 1 | 247 | 1,587 |
| 0:16:06 | Bigger Gather bells | 1,625 | 2,057 |
| 0:17:13 | Gaffer's Chair 2 | 6,072 | 3,546 |
| 0:18:35 | Sea | 20.7k | 4,868 |
| 0:19:52 | Annealing Oven 1 | 6,110 | 6,733 |
| 0:20:31 | Tweezers | 76.9k | 7,686 |
| 0:21:15 | Frit 1 | 15.9k | 11.4k |
| 0:22:32 | Good Coal 2 | 45.3k | 12.2k |
| 0:23:42 | Hal and Mal | 8,847 | 14.6k |
| 0:24:32 | Murrine Tray | 157k | 13.7k |
| 0:25:40 | Lessons 1 | 21.6k | 19.4k |
| 0:27:06 | Welsh Flannel Mitts 2 | 13.5k | 23.4k |
| 0:28:15 | Work Song 1 | 54.7k | 28.3k |
| 0:29:33 | Glory Hole | 20.1k | 31.4k |
| 0:30:33 | The Long Drop | 1.13M | 28.9k |
| 0:31:19 | Cobalt | 12.8k | 32.9k |
| 0:32:54 | The Vicar | 30.6k | 28.6k |
| 0:34:02 | Style Book 1 | 573k | 56.6k |
| 0:36:24 | **The Square is lit** (1,621 pieces) | 11.5M | 37.2k |
| 0:36:25 | **Re-melt 1**, everything ×3.40, 8 hearts | 0 | 0 |
| 0:38:38 | **The Harbour opens** | 83.9k | 132k |
| 0:39:14 | Furnace 5 | 27.8M | 1.62M |
| 0:40:54 | Silver Leaf | 269k | 991k |
| 0:41:50 | Bigger Gather lenses | 33.5M | 1.21M |
| 0:43:19 | Lungs 3 | 9.82M | 3.75M |
| 0:45:15 | Ines | 2.32M | 4.60M |
| 0:47:33 | Ruby | 6.80M | 6.67M |
| 0:49:25 | Whistle Tip 2 | 4.24M | 6.28M |
| 0:51:46 | Lamplighter's Pole | 26.6M | 6.22M |
| 0:53:29 | Lessons 2 | 9.87M | 7.01M |
| 0:55:30 | Skylight | 17.6M | 7.41M |
| 0:57:09 | Annealing Oven 2 | 11.5M | 8.42M |
| 0:58:04 | Gaffer's Chair 3 | 7.68M | 7.30M |
| 1:01:00 | Cart 2 | 6.34M | 6.38M |
| 1:02:36 | Vaseline | 5.39M | 5.90M |
| 1:05:02 | Furnace 6 | 23.6M | 7.90M |
| 1:06:33 | Frit 2 | 117M | 9.44M |
| 1:08:35 | Work Song 2 | 30.7M | 14.9M |
| 1:10:14 | Overtone | 2.66M | 14.1M |
| 1:16:02 | **Re-melt 2**, everything ×1.97, 19 hearts | 0 | 0 |
| 1:20:58 | Trailing Thread | 35.9M | 28.1M |
| 1:25:50 | Good Coal 3 | 60.7M | 31.7M |
| 1:29:52 | **The Harbour is lit** (7,056 pieces) | 8.25B | 32.2M |
| 1:29:54 | **The Observatory opens** | 4.58B | 31.7M |
| 1:30:18 | Door Bell 2 | 278M | 101M |
| 1:32:16 | Twin Ring | 224M | 209M |
| 1:33:57 | Bigger Gather domes | 596M | 323M |
| 1:35:44 | Crackle Bucket | 598M | 819M |
| 1:39:04 | Dr. Osei | 11.2B | 763M |
| 1:41:35 | Welsh Flannel Mitts 3 | 290M | 1.03B |
| 1:44:41 | Lungs 4 | 3.96B | 1.11B |
| 1:47:54 | Chorus | 1.09B | 1.13B |
| 1:49:59 | Annealing Oven 3 | 6.35B | 1.18B |
| 1:51:46 | **Re-melt 3**, everything ×1.67, 34 hearts | 0 | 0 |
| 1:54:41 | Lessons 3 | 18.4B | 2.03B |
| 1:56:10 | Mixing Plate | 136M | 2.13B |
| 1:57:28 | Moon | 37.2B | 4.06B |
| 2:00:13 | Work Song 3 | 19.2B | 6.44B |
| 2:03:32 | Style Book 2 | 32.0B | 9.82B |
| 2:05:25 | Furnace 7 | 93.4B | 13.2B |
| 2:08:07 | Frit 3 | 45.5B | 20.6B |
| 2:09:30 | Whistle Tip 3 | 7.68B | 30.4B |
| 2:11:49 | Lungs 5 | 67.0B | 15.8B |
| 2:14:08 | Cart 3 | 32.7B | 20.2B |
| 2:15:57 | Lessons 4 | 29.8B | 17.5B |
| 2:19:31 | Welsh Flannel Mitts 4 | 6.70B | 18.9B |
| 2:24:05 | Good Coal 4 | 32.9B | 21.1B |
| 2:26:08 | **The Observatory is lit** (14,058 pieces) | 5.70T | 30.5B |
| 2:26:09 | **The Crater opens** | 4.12T | 30.5B |
| 2:26:41 | Airship Bellows | 100B | 140B |
| 2:27:54 | Furnace 8 | 62.3B | 527B |
| 2:29:52 | Lessons 5 | 656B | 700B |
| 2:32:55 | Annealing Oven 4 | 412B | 606B |
| 2:34:48 | **Re-melt 4**, everything ×1.48, 52 hearts | 0 | 0 |
| 2:38:59 | Cart 4 | 24.6T | 948B |
| 2:40:27 | Bigger Gather moons | 9.32T | 1.36T |
| 2:41:43 | Frit 4 | 50.8T | 7.53T |
| 2:44:38 | Lungs 6 | 6.88T | 11.8T |
| 2:47:02 | Work Song 4 | 9.19T | 13.8T |
| 2:50:03 | Annealing Oven 5 | 29.5T | 16.7T |
| 2:51:04 | Frit 5 | 47.9T | 16.2T |
| 2:53:47 | Lessons 6 | 47.0T | 19.3T |
| 2:57:31 | Style Book 3 | 118T | 15.4T |
| 3:10:19 | **The Crater is lit** (20,794 pieces) | 26.6aa | 22.3T |
| 3:10:20 | **The last breath** | 26.6aa | 22.5T |
| 3:11:42 | **Credits** | 26.6aa | 2.86T |

## Sloppy: the whole evening

Seed 7. First times only: things bought back after a re-melt are left out.

| Time | What | Glints left | Per second |
| --- | --- | --- | --- |
| 15.0 s | Furnace 1 | 10 | 0.4 |
| 45.0 s | Bigger Gather beads | 54 | 1.6 |
| 0:01:13 | Cherrywood Block | 101 | 2.6 |
| 0:01:28 | Amber | 106 | 4.9 |
| 0:01:43 | Lungs 1 | 153 | 8.4 |
| 0:02:51 | Furnace 2 | 38 | 3.9 |
| 0:04:13 | Candy Cane | 42 | 4.4 |
| 0:05:14 | Good Coal 1 | 44 | 5.1 |
| 0:06:30 | Gaffer's Chair 1 | 39 | 6.2 |
| 0:07:31 | Wick | 72 | 7.2 |
| 0:08:35 | Bigger Gather baubles | 31 | 7.6 |
| 0:10:11 | Cheeks | 287 | 20 |
| 0:11:47 | Welsh Flannel Mitts 1 | 173 | 19 |
| 0:13:17 | Furnace 3 | 29 | 28 |
| 0:15:09 | Whistle Tip 1 | 682 | 37 |
| 0:16:34 | Jacks | 116 | 47 |
| 0:18:11 | Bigger Gather bottles | 85 | 35 |
| 0:19:43 | Juno | 478 | 94 |
| 0:20:42 | **The Bench is lit** (325 pieces) | 4,635 | 76 |
| 0:20:51 | **The Square opens** | 1,718 | 77 |
| 0:21:06 | Door Bell 1 | 173 | 214 |
| 0:22:53 | Cork Paddle | 2,484 | 355 |
| 0:26:20 | Copybook | 285 | 297 |
| 0:30:17 | Furnace 4 | 757 | 331 |
| 0:33:06 | Optic Mould | 6,197 | 846 |
| 0:35:30 | Lungs 2 | 11.3k | 827 |
| 0:37:01 | Cart 1 | 5,860 | 936 |
| 0:39:52 | Bigger Gather bells | 3,433 | 689 |
| 0:42:22 | Gaffer's Chair 2 | 30.4k | 1,923 |
| 0:43:38 | Sea | 28.8k | 2,700 |
| 0:45:35 | Annealing Oven 1 | 90.9k | 5,499 |
| 0:46:50 | Frit 1 | 96.5k | 8,264 |
| 0:48:30 | Tweezers | 61.8k | 7,929 |
| 0:50:34 | Good Coal 2 | 23.5k | 6,456 |
| 0:53:02 | Hal and Mal | 409k | 13.2k |
| 0:54:20 | Murrine Tray | 44.6k | 13.9k |
| 0:56:05 | Lessons 1 | 55.2k | 13.7k |
| 0:58:25 | Welsh Flannel Mitts 2 | 270k | 17.1k |
| 0:59:37 | Work Song 1 | 60.2k | 22.0k |
| 1:00:07 | Glory Hole | 200k | 24.4k |
| 1:02:21 | The Long Drop | 47.7k | 18.3k |
| 1:03:00 | **The Square is lit** (1,872 pieces) | 1.31M | 29.0k |
| 1:03:16 | **Re-melt 1**, everything ×2.50, 5 hearts | 0 | 0 |
| 1:06:10 | **The Harbour opens** | 35.1k | 85.5k |
| 1:06:25 | Cobalt | 1.78M | 157k |
| 1:06:40 | The Vicar | 3.27M | 196k |
| 1:06:40 | Style Book 1 | 267k | 196k |
| 1:09:16 | Furnace 5 | 1.68M | 332k |
| 1:14:34 | Silver Leaf | 5.03M | 380k |
| 1:20:05 | Bigger Gather lenses | 19.7M | 890k |
| 1:21:58 | Lungs 3 | 33.8M | 3.67M |
| 1:26:07 | Ruby | 12.1M | 2.01M |
| 1:29:59 | Ines | 24.5M | 2.68M |
| 1:34:03 | Whistle Tip 2 | 8.40M | 1.56M |
| 1:38:05 | Lamplighter's Pole | 64.8M | 3.52M |
| 1:42:18 | Lessons 2 | 69.1M | 2.72M |
| 1:44:51 | Skylight | 44.1M | 5.02M |
| 1:47:47 | Annealing Oven 2 | 18.2M | 4.21M |
| 1:51:17 | Gaffer's Chair 3 | 85.1M | 5.74M |
| 1:53:53 | Vaseline | 3.43M | 5.42M |
| 1:57:01 | Cart 2 | 146M | 3.08M |
| 1:59:49 | Furnace 6 | 40.0M | 7.02M |
| 2:01:47 | **Re-melt 2**, everything ×2.20, 15 hearts | 0 | 0 |
| 2:06:29 | Frit 2 | 279M | 21.6M |
| 2:08:48 | Work Song 2 | 120M | 10.7M |
| 2:13:38 | Overtone | 26.3M | 19.2M |
| 2:16:55 | Trailing Thread | 1.55B | 36.9M |
| 2:21:03 | Good Coal 3 | 556M | 31.1M |
| 2:24:58 | **The Harbour is lit** (7,592 pieces) | 8.20B | 40.0M |
| 2:25:04 | **The Observatory opens** | 4.93B | 43.3M |
| 2:25:34 | Door Bell 2 | 2.49B | 125M |
| 2:27:54 | Twin Ring | 973M | 163M |
| 2:29:57 | Bigger Gather domes | 543M | 162M |
| 2:33:14 | Crackle Bucket | 2.87B | 397M |
| 2:40:08 | Dr. Osei | 3.51B | 316M |
| 2:45:48 | Welsh Flannel Mitts 3 | 19.0B | 1.03B |
| 2:49:07 | Chorus | 10.3B | 1.38B |
| 2:50:37 | Lungs 4 | 2.93B | 1.72B |
| 2:53:27 | **Re-melt 3**, everything ×1.82, 30 hearts | 0 | 0 |
| 3:00:01 | Annealing Oven 3 | 19.2B | 902M |
| 3:03:32 | Lessons 3 | 5.46B | 1.04B |
| 3:06:13 | Mixing Plate | 8.89B | 937M |
| 3:09:18 | Moon | 33.7B | 2.03B |
| 3:16:16 | Work Song 3 | 96.7B | 5.71B |
| 3:25:43 | Style Book 2 | 24.6B | 5.83B |
| 3:35:27 | Furnace 7 | 217B | 12.7B |
| 3:37:46 | Whistle Tip 3 | 102B | 21.5B |
| 3:39:49 | Frit 3 | 122B | 22.9B |
| 3:41:42 | Lungs 5 | 1.73T | 22.1B |
| 3:43:26 | Cart 3 | 331B | 20.1B |
| 3:49:04 | **The Observatory is lit** (16,823 pieces) | 5.04T | 15.3B |
| 3:49:12 | **The Crater opens** | 3.56T | 15.2B |
| 3:49:42 | Lessons 4 | 1.77T | 68.0B |
| 3:50:27 | Welsh Flannel Mitts 4 | 2.46T | 101B |
| 3:51:20 | Good Coal 4 | 1.83T | 107B |
| 3:52:35 | Airship Bellows | 1.02T | 123B |
| 3:54:40 | Furnace 8 | 9.93T | 415B |
| 3:57:04 | Lessons 5 | 7.93T | 578B |
| 4:03:33 | Annealing Oven 4 | 5.47T | 369B |
| 4:04:46 | **Re-melt 4**, everything ×1.54, 48 hearts | 0 | 0 |
| 4:16:31 | Cart 4 | 5.14T | 439B |
| 4:26:49 | Bigger Gather moons | 2.56T | 685B |
| 4:32:15 | Frit 4 | 23.7T | 2.04T |
| 4:40:44 | Lungs 6 | 35.4T | 3.20T |
| 4:57:26 | Work Song 4 | 93.8T | 2.43T |
| 5:03:25 | Annealing Oven 5 | 12.1T | 9.37T |
| 5:18:50 | Frit 5 | 18.9T | 1.88T |
| 5:24:30 | Lessons 6 | 99.5T | 14.9T |
| 5:24:47 | **The Crater is lit** (26,832 pieces) | 365T | 15.0T |
| 5:25:00 | **The last breath** | 645T | 14.3T |
| 5:26:22 | **Credits** | 645T | 1.82T |

## Nearly idle: the whole evening

Seed 7. First times only: things bought back after a re-melt are left out.

| Time | What | Glints left | Per second |
| --- | --- | --- | --- |
| 32.0 s | Furnace 1 | 0.9 | 0.1 |
| 56.0 s | Bigger Gather beads | 3.4 | 0.6 |
| 0:01:52 | Cherrywood Block | 4.7 | 1 |
| 0:02:00 | Amber | 279 | 10 |
| 0:02:00 | Lungs 1 | 99 | 10 |
| 0:02:24 | Furnace 2 | 43 | 10 |
| 0:03:44 | Good Coal 1 | 18 | 4.9 |
| 0:05:12 | Candy Cane | 17 | 4.3 |
| 0:06:48 | Gaffer's Chair 1 | 11 | 5 |
| 0:08:00 | Wick | 40 | 5.8 |
| 0:09:20 | Bigger Gather baubles | 22 | 6.5 |
| 0:10:32 | Cheeks | 129 | 21 |
| 0:15:49 | Welsh Flannel Mitts 1 | 276 | 3.3 |
| 0:20:35 | Furnace 3 | 33 | 10 |
| 0:25:34 | Whistle Tip 1 | 1,055 | 4.2 |
| 0:30:18 | Jacks | 1,272 | 6.1 |
| 0:33:47 | **The Bench is lit** (353 pieces) | 3,796 | 4.8 |
| 0:34:25 | **The Square opens** | 197 | 3.5 |
| 0:34:41 | Juno | 1,388 | 183 |
| 0:35:05 | Door Bell 1 | 3,940 | 334 |
| 0:38:39 | Cork Paddle | 1,425 | 263 |
| 0:42:53 | Copybook | 7,858 | 158 |
| 0:47:17 | Furnace 4 | 4,631 | 288 |
| 0:52:42 | Optic Mould | 2,465 | 461 |
| 0:58:05 | Lungs 2 | 614 | 620 |
| 1:05:23 | Cart 1 | 30.3k | 178 |
| 1:09:51 | Bigger Gather bells | 90.6k | 772 |
| 1:10:47 | Gaffer's Chair 2 | 54.9k | 3,613 |
| 1:18:44 | Sea | 129k | 759 |
| 1:22:36 | Annealing Oven 1 | 129k | 1,705 |
| 1:27:13 | Tweezers | 60.4k | 1,797 |
| 1:31:49 | Frit 1 | 182k | 1,389 |
| 1:40:50 | Good Coal 2 | 291k | 2,182 |
| 1:44:38 | Hal and Mal | 44.1k | 10.5k |
| 1:48:33 | Murrine Tray | 30.5k | 10.2k |
| 1:52:09 | Lessons 1 | 226k | 4,853 |
| 1:55:39 | Welsh Flannel Mitts 2 | 88.0k | 6,324 |
| 1:58:39 | **The Square is lit** (1,794 pieces) | 1.01M | 3,886 |
| 2:00:33 | **Re-melt 1**, everything ×3.10, 7 hearts | 0 | 0 |
| 2:21:39 | **The Harbour opens** | 212k | 20.2k |
| 2:21:55 | Glory Hole | 109k | 63.7k |
| 2:25:46 | The Long Drop | 13.8M | 74.0k |
| 2:25:46 | Cobalt | 11.1M | 74.0k |
| 2:25:46 | Work Song 1 | 9.17M | 74.0k |
| 2:25:46 | The Vicar | 6.57M | 74.0k |
| 2:25:46 | Style Book 1 | 3.57M | 74.0k |
| 2:34:20 | Furnace 5 | 20.5M | 118k |
| 2:42:16 | Silver Leaf | 15.2M | 228k |
| 2:45:59 | Bigger Gather lenses | 14.8M | 472k |
| 2:55:34 | Lungs 3 | 123M | 578k |
| 3:03:46 | Ines | 2.44M | 1.33M |
| 3:08:02 | Ruby | 39.0M | 1.80M |
| 3:16:39 | Whistle Tip 2 | 83.8M | 801k |
| 3:22:14 | Lamplighter's Pole | 8.29M | 2.62M |
| 3:29:28 | Lessons 2 | 13.3M | 2.46M |
| 3:37:51 | Skylight | 251M | 2.22M |
| 3:42:29 | **Re-melt 2**, everything ×1.97, 17 hearts | 0 | 0 |
| 3:50:36 | Annealing Oven 2 | 25.3M | 2.17M |
| 3:55:09 | Gaffer's Chair 3 | 62.1M | 6.66M |
| 3:58:27 | Vaseline | 768M | 5.77M |
| 3:58:43 | Cart 2 | 5.86M | 8.51M |
| 4:04:05 | Furnace 6 | 11.8M | 1.77M |
| 4:12:43 | Frit 2 | 741M | 7.11M |
| 4:16:29 | **The Harbour is lit** (7,339 pieces) | 2.63B | 5.47M |
| 4:22:14 | **The Observatory opens** | 724M | 2.73M |
| 4:22:46 | Work Song 2 | 111M | 23.2M |
| 4:26:33 | Overtone | 3.57B | 31.4M |
| 4:30:06 | Trailing Thread | 5.48B | 28.9M |
| 4:30:14 | Good Coal 3 | 1.73B | 47.6M |
| 4:34:56 | Door Bell 2 | 245M | 15.4M |
| 4:48:10 | Twin Ring | 604M | 45.2M |
| 4:54:01 | Bigger Gather domes | 460M | 95.4M |
| 4:56:52 | Crackle Bucket | 16.4B | 411M |
| 5:02:29 | Dr. Osei | 2.13B | 419M |
| 5:09:59 | Welsh Flannel Mitts 3 | 16.2B | 366M |
| 5:15:08 | **Re-melt 3**, everything ×1.69, 31 hearts | 0 | 0 |
| 5:28:20 | Lungs 4 | 2.96B | 423M |
| 5:32:38 | Chorus | 18.7B | 700M |
| 5:37:35 | Annealing Oven 3 | 10.8B | 706M |
| 5:42:31 | Lessons 3 | 2.57B | 752M |
| 5:52:00 | Mixing Plate | 9.20B | 995M |
| 5:54:40 | Moon | 11.8B | 2.69B |
| 5:58:54 | Work Song 3 | 23.0B | 9.16B |
| 6:02:52 | Style Book 2 | 56.5B | 7.71B |
| 6:11:06 | Furnace 7 | 40.3B | 6.18B |
| 6:25:51 | Frit 3 | 40.6B | 4.85B |
| 6:33:08 | Whistle Tip 3 | 111B | 7.93B |
| 6:41:41 | Lungs 5 | 436B | 2.32B |
| 6:51:27 | **The Observatory is lit** (16,577 pieces) | 7.38T | 24.9B |
| 6:52:16 | **The Crater opens** | 6.88T | 23.4B |
| 6:52:16 | Cart 3 | 2.58T | 23.4B |
| 6:52:48 | Lessons 4 | 1.30T | 56.9B |
| 6:56:15 | Welsh Flannel Mitts 4 | 15.2T | 82.7B |
| 6:56:15 | Good Coal 4 | 7.24T | 82.7B |
| 6:57:03 | Airship Bellows | 818B | 101B |
| 7:08:25 | Furnace 8 | 46.7T | 391B |
| 7:12:54 | Lessons 5 | 58.0T | 355B |
| 7:16:35 | **Re-melt 4**, everything ×1.52, 49 hearts | 0 | 0 |
| 7:36:04 | Annealing Oven 4 | 2.22T | 186B |
| 7:48:50 | Cart 4 | 24.9T | 200B |
| 8:09:23 | Bigger Gather moons | 183T | 927B |
| 8:18:42 | Frit 4 | 44.9T | 794B |
| 8:34:37 | Lungs 6 | 48.8T | 2.95T |
| 8:54:46 | Work Song 4 | 21.1T | 696B |
| 9:02:25 | Annealing Oven 5 | 326T | 6.98T |
| 9:06:02 | Frit 5 | 62.6T | 14.0T |
| 9:14:44 | **The Crater is lit** (26,640 pieces) | 4.04aa | 3.37T |
| 9:14:49 | **The last breath** | 4.05aa | 3.16T |
| 9:16:12 | **Credits** | 4.05aa | 403B |
