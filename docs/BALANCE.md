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
| First upgrade | under 30 s | 14.0 s to 24.0 s | 15.0 s to 30.0 s | 40.0 s to 48.0 s |
| Second dial | 2 min | 46.0 s to 0:01:16 | 0:01:13 to 0:01:25 | 0:02:08 to 0:02:40 |
| First person | 8 min | 0:03:51 to 0:06:05 | 0:03:53 to 0:08:14 | 0:08:32 to 0:09:12 |
| The Square opens | 15 min | 0:13:17 to 0:15:09 | 0:20:38 to 0:25:29 | 0:40:08 to 0:45:45 |
| The Harbour opens |  | 0:43:18 to 0:47:33 | 1:14:03 to 1:15:22 | 2:09:06 to 2:43:22 |
| The Observatory opens |  | 1:33:18 to 1:43:58 | 2:28:05 to 2:37:55 | 4:02:17 to 4:43:55 |
| The Crater opens |  | 2:26:21 to 2:35:59 | 3:36:41 to 4:22:08 | 6:16:54 to 6:52:11 |
| Re-melt 1 | 35 to 50 min | 0:41:13 to 0:45:43 | 1:09:04 to 1:10:31 | 1:56:01 to 2:21:14 |
| Re-melt 2 |  | 1:16:53 to 1:27:06 | 2:05:22 to 2:16:42 | 3:30:24 to 4:05:48 |
| Re-melt 3 |  | 1:51:35 to 2:03:37 | 2:53:26 to 3:12:39 | 4:34:06 to 5:22:55 |
| Re-melt 4 |  | 2:36:23 to 2:47:29 | 3:46:27 to 4:36:41 | 6:54:58 to 7:43:40 |
| Credits | 3.2 to 4 h, under 6 h, under 10 h | 3:14:09 to 3:30:10 | 4:56:34 to 5:48:43 | 8:48:59 to 9:51:57 |
| Longest wait for something to buy or do | 4 min | 0:03:03 to 0:03:40 | 0:03:47 to 0:04:03 | 0:05:30 to 0:07:32 |
| The same, not counting trips coming back |  | 0:06:33 to 0:08:55 | 0:07:07 to 0:12:13 | 0:18:17 to 0:26:28 |

The last row is the weak spot: late in the Observatory and the Crater there can be a stretch where nothing on the wall is affordable and only trips, orders, styles and the light move.

Back to the old income after each re-melt, as a share of the time the run before it took (goal: under a third):

| | Careful | Sloppy | Nearly idle |
| --- | --- | --- | --- |
| Re-melt 1 | 2%, 2%, 2% | 2%, 3%, 2% | 5%, 1%, 0% |
| Re-melt 2 | 4%, 5%, 3% | 4%, 3%, 8% | 4%, 4%, 4% |
| Re-melt 3 | 6%, 9%, 6% | 16%, 8%, 8% | 17%, 6%, 2% |
| Re-melt 4 | 8%, 8%, 5% | 6%, 13%, 22% | 5%, 7%, 5% |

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
| 24.0 s | Furnace 1 | 3.5 | 0.4 |
| 38.0 s | Bigger Gather beads | 28 | 1.7 |
| 46.0 s | Cherrywood Block | 4.9 | 2.4 |
| 0:01:07 | Lungs 1 | 17 | 4.9 |
| 0:01:53 | Furnace 2 | 14 | 5.6 |
| 0:02:53 | Candy Cane | 32 | 7.2 |
| 0:03:27 | Good Coal 1 | 36 | 8.8 |
| 0:04:11 | Gaffer's Chair 1 | 8 | 10 |
| 0:04:51 | Wick | 25 | 11 |
| 0:05:44 | Bigger Gather baubles | 48 | 9.7 |
| 0:06:28 | Amber | 277 | 34 |
| 0:06:58 | Cheeks | 29 | 44 |
| 0:07:46 | Welsh Flannel Mitts 1 | 7.5 | 44 |
| 0:08:38 | Furnace 3 | 7.2 | 52 |
| 0:09:26 | Whistle Tip 1 | 247 | 72 |
| 0:10:10 | Jacks | 224 | 83 |
| 0:11:02 | Bigger Gather bottles | 5.4 | 75 |
| 0:11:40 | Juno | 23 | 165 |
| 0:12:30 | Door Bell 1 | 226 | 179 |
| 0:13:46 | **The Bench is lit** (276 pieces) | 27.8k | 306 |
| 0:13:46 | **The Square opens** | 24.1k | 303 |
| 0:14:16 | Cork Paddle | 2,345 | 513 |
| 0:15:20 | Copybook | 722 | 955 |
| 0:16:18 | Optic Mould | 55.1k | 1,141 |
| 0:16:34 | Furnace 4 | 2,912 | 1,204 |
| 0:17:46 | Lungs 2 | 3,185 | 1,379 |
| 0:18:49 | Cart 1 | 98.8k | 1,518 |
| 0:19:07 | Bigger Gather bells | 647 | 1,412 |
| 0:19:59 | Gaffer's Chair 2 | 15.2k | 4,497 |
| 0:21:24 | Sea | 23.7k | 5,156 |
| 0:22:39 | Annealing Oven 1 | 12.0k | 7,040 |
| 0:23:20 | Frit 1 | 185k | 6,875 |
| 0:24:20 | Tweezers | 15.2k | 10.1k |
| 0:25:35 | Good Coal 2 | 61.0k | 13.9k |
| 0:26:41 | Hal and Mal | 6,306 | 16.1k |
| 0:28:22 | Murrine Tray | 37.7k | 16.3k |
| 0:29:40 | Lessons 1 | 32.2k | 18.3k |
| 0:31:25 | Welsh Flannel Mitts 2 | 7,984 | 20.1k |
| 0:32:38 | Work Song 1 | 126k | 26.2k |
| 0:33:54 | Glory Hole | 31.2k | 30.6k |
| 0:35:18 | The Vicar | 26.6k | 28.6k |
| 0:36:36 | The Long Drop | 51.4k | 35.4k |
| 0:37:20 | Cobalt | 4,871 | 50.2k |
| 0:37:56 | Style Book 1 | 81.9k | 72.0k |
| 0:41:12 | **The Square is lit** (1,727 pieces) | 9.08M | 46.2k |
| 0:41:13 | **Re-melt 1**, everything ×3.70, 9 hearts | 0 | 0 |
| 0:43:18 | **The Harbour opens** | 797k | 178k |
| 0:44:11 | Furnace 5 | 839k | 758k |
| 0:45:37 | Silver Leaf | 2.58M | 1.31M |
| 0:46:39 | Bigger Gather lenses | 686k | 1.99M |
| 0:47:37 | Lungs 3 | 10.6M | 5.65M |
| 0:49:22 | Ines | 16.6M | 5.92M |
| 0:50:42 | Ruby | 9.41M | 8.23M |
| 0:52:00 | Whistle Tip 2 | 39.8M | 9.58M |
| 0:53:13 | Lamplighter's Pole | 1.12M | 8.27M |
| 0:55:11 | Lessons 2 | 7.90M | 7.49M |
| 0:57:08 | Skylight | 26.6M | 7.22M |
| 0:59:10 | Annealing Oven 2 | 9.60M | 7.47M |
| 1:01:17 | Gaffer's Chair 3 | 18.9M | 7.33M |
| 1:03:28 | Cart 2 | 11.9M | 8.46M |
| 1:05:02 | Vaseline | 4.53M | 10.6M |
| 1:06:01 | Furnace 6 | 207M | 9.79M |
| 1:07:33 | Frit 2 | 9.98M | 12.6M |
| 1:09:36 | Work Song 2 | 41.2M | 13.6M |
| 1:12:09 | Overtone | 26.0M | 17.1M |
| 1:16:53 | **Re-melt 2**, everything ×1.89, 20 hearts | 0 | 0 |
| 1:22:06 | Trailing Thread | 2.09B | 29.0M |
| 1:26:23 | Good Coal 3 | 84.3M | 18.5M |
| 1:30:55 | Door Bell 2 | 36.4M | 28.7M |
| 1:31:12 | **The Harbour is lit** (6,858 pieces) | 444M | 27.1M |
| 1:33:18 | **The Observatory opens** | 33.4M | 30.1M |
| 1:35:29 | Twin Ring | 291M | 230M |
| 1:37:36 | Bigger Gather domes | 588M | 370M |
| 1:38:34 | Crackle Bucket | 2.62B | 1.37B |
| 1:40:45 | Dr. Osei | 2.24B | 1.21B |
| 1:43:01 | Welsh Flannel Mitts 3 | 2.87B | 1.32B |
| 1:44:30 | Lungs 4 | 332M | 2.26B |
| 1:46:06 | Chorus | 666M | 2.20B |
| 1:48:00 | Annealing Oven 3 | 3.59B | 1.59B |
| 1:50:51 | Lessons 3 | 8.06B | 1.06B |
| 1:51:35 | **Re-melt 3**, everything ×1.60, 34 hearts | 0 | 0 |
| 1:54:06 | Mixing Plate | 9.33B | 3.14B |
| 1:55:20 | Moon | 18.5B | 4.25B |
| 1:58:34 | Work Song 3 | 82.1B | 7.40B |
| 2:01:59 | Style Book 2 | 72.8B | 6.69B |
| 2:04:57 | Furnace 7 | 120B | 12.7B |
| 2:07:41 | Frit 3 | 83.7B | 12.3B |
| 2:09:55 | Whistle Tip 3 | 53.4B | 14.6B |
| 2:12:18 | Lungs 5 | 18.8B | 12.7B |
| 2:14:16 | Cart 3 | 129B | 29.3B |
| 2:16:10 | Lessons 4 | 35.7B | 26.7B |
| 2:20:27 | Welsh Flannel Mitts 4 | 66.7B | 18.3B |
| 2:25:09 | Good Coal 4 | 192B | 14.9B |
| 2:26:20 | **The Observatory is lit** (13,957 pieces) | 2.98T | 21.3B |
| 2:26:21 | **The Crater opens** | 1.38T | 20.8B |
| 2:27:29 | Airship Bellows | 697B | 96.3B |
| 2:29:00 | Furnace 8 | 21.0T | 321B |
| 2:30:34 | Lessons 5 | 2.57T | 525B |
| 2:32:26 | Annealing Oven 4 | 10.3T | 661B |
| 2:34:52 | Cart 4 | 1.23T | 695B |
| 2:36:23 | **Re-melt 4**, everything ×1.48, 52 hearts | 0 | 0 |
| 2:39:59 | Bigger Gather moons | 1.14T | 1.30T |
| 2:41:53 | Frit 4 | 23.7T | 4.32T |
| 2:45:53 | Lungs 6 | 411B | 6.90T |
| 2:50:23 | Work Song 4 | 20.0T | 7.15T |
| 2:53:34 | Annealing Oven 5 | 25.3T | 8.68T |
| 2:56:54 | Frit 5 | 15.9T | 6.11T |
| 3:00:56 | Lessons 6 | 109T | 18.3T |
| 3:05:58 | Style Book 3 | 4.36T | 11.6T |
| 3:12:45 | **The Crater is lit** (21,101 pieces) | 10.2aa | 18.9T |
| 3:12:46 | **The last breath** | 10.2aa | 18.2T |
| 3:14:09 | **Credits** | 10.2aa | 2.32T |

## Sloppy: the whole evening

Seed 7. First times only: things bought back after a re-melt are left out.

| Time | What | Glints left | Per second |
| --- | --- | --- | --- |
| 15.0 s | Furnace 1 | 0.3 | 0.4 |
| 45.0 s | Bigger Gather beads | 34 | 1.6 |
| 0:01:13 | Cherrywood Block | 81 | 2.6 |
| 0:01:28 | Lungs 1 | 56 | 4.9 |
| 0:01:58 | Furnace 2 | 2.1 | 6.3 |
| 0:03:48 | Candy Cane | 33 | 3.2 |
| 0:04:48 | Good Coal 1 | 69 | 5.2 |
| 0:06:44 | Gaffer's Chair 1 | 30 | 3.7 |
| 0:08:14 | Wick | 38 | 4.3 |
| 0:09:44 | Bigger Gather baubles | 27 | 5.4 |
| 0:11:03 | Amber | 36 | 17 |
| 0:13:32 | Cheeks | 33 | 12 |
| 0:15:43 | Welsh Flannel Mitts 1 | 0 | 16 |
| 0:18:20 | Furnace 3 | 129 | 18 |
| 0:20:42 | Whistle Tip 1 | 19 | 19 |
| 0:23:03 | Jacks | 103 | 29 |
| 0:23:59 | **The Bench is lit** (374 pieces) | 2,942 | 42 |
| 0:24:37 | **The Square opens** | 110 | 28 |
| 0:25:07 | Juno | 1,909 | 182 |
| 0:25:43 | Door Bell 1 | 2,933 | 239 |
| 0:27:18 | Cork Paddle | 2,944 | 369 |
| 0:30:24 | Copybook | 5,132 | 372 |
| 0:33:10 | Furnace 4 | 382 | 391 |
| 0:37:09 | Optic Mould | 3,371 | 446 |
| 0:40:20 | Lungs 2 | 2,318 | 439 |
| 0:44:04 | Cart 1 | 13.3k | 649 |
| 0:46:29 | Bigger Gather bells | 2,326 | 788 |
| 0:48:20 | Gaffer's Chair 2 | 25.4k | 2,628 |
| 0:50:48 | Sea | 20.2k | 2,144 |
| 0:53:12 | Annealing Oven 1 | 56.6k | 3,380 |
| 0:55:57 | Frit 1 | 39.9k | 3,500 |
| 0:58:03 | Tweezers | 77.8k | 7,711 |
| 0:59:19 | Good Coal 2 | 72.3k | 11.0k |
| 1:01:49 | Hal and Mal | 89.0k | 5,895 |
| 1:03:28 | Murrine Tray | 244k | 17.5k |
| 1:04:51 | Lessons 1 | 192k | 18.3k |
| 1:06:38 | Welsh Flannel Mitts 2 | 323k | 21.0k |
| 1:08:15 | Work Song 1 | 425k | 21.1k |
| 1:10:01 | Glory Hole | 202k | 20.4k |
| 1:10:23 | **The Square is lit** (1,907 pieces) | 872k | 25.1k |
| 1:10:31 | **Re-melt 1**, everything ×3.40, 8 hearts | 0 | 0 |
| 1:14:03 | **The Harbour opens** | 325k | 63.1k |
| 1:14:36 | The Long Drop | 6.00M | 179k |
| 1:14:36 | Cobalt | 3.30M | 179k |
| 1:14:36 | The Vicar | 695k | 179k |
| 1:14:51 | Style Book 1 | 2.64M | 225k |
| 1:18:29 | Furnace 5 | 5.63M | 374k |
| 1:25:08 | Silver Leaf | 15.7M | 245k |
| 1:30:47 | Bigger Gather lenses | 13.8M | 640k |
| 1:33:11 | Lungs 3 | 13.8M | 2.53M |
| 1:36:12 | Ines | 15.5M | 4.56M |
| 1:37:49 | Ruby | 6.64M | 6.50M |
| 1:42:03 | Whistle Tip 2 | 37.9M | 2.52M |
| 1:45:46 | Lamplighter's Pole | 27.3M | 4.09M |
| 1:48:54 | Lessons 2 | 52.6M | 1.23M |
| 1:52:08 | Skylight | 5.21M | 3.31M |
| 1:56:05 | Annealing Oven 2 | 18.6M | 4.16M |
| 1:59:14 | Gaffer's Chair 3 | 40.4M | 5.42M |
| 2:01:30 | Vaseline | 23.5M | 7.56M |
| 2:03:39 | Cart 2 | 123M | 6.71M |
| 2:06:21 | Furnace 6 | 56.0M | 6.05M |
| 2:08:23 | **Re-melt 2**, everything ×1.97, 19 hearts | 0 | 0 |
| 2:13:55 | Frit 2 | 361M | 6.37M |
| 2:16:46 | Work Song 2 | 258M | 17.8M |
| 2:17:46 | Overtone | 194M | 36.7M |
| 2:22:41 | Trailing Thread | 921M | 42.7M |
| 2:27:32 | Good Coal 3 | 353M | 19.2M |
| 2:27:57 | **The Harbour is lit** (7,310 pieces) | 2.31B | 45.3M |
| 2:28:34 | **The Observatory opens** | 431M | 45.7M |
| 2:29:04 | Door Bell 2 | 749M | 191M |
| 2:30:36 | Twin Ring | 23.4B | 328M |
| 2:31:52 | Bigger Gather domes | 490M | 217M |
| 2:37:14 | Crackle Bucket | 8.43B | 329M |
| 2:40:33 | Dr. Osei | 17.8B | 947M |
| 2:44:20 | Welsh Flannel Mitts 3 | 10.8B | 1.16B |
| 2:49:42 | Lungs 4 | 12.6B | 597M |
| 2:54:42 | Chorus | 6.27B | 696M |
| 2:56:54 | **Re-melt 3**, everything ×1.49, 30 hearts | 0 | 0 |
| 3:05:56 | Annealing Oven 3 | 31.0B | 1.39B |
| 3:07:23 | Lessons 3 | 10.7B | 2.42B |
| 3:09:38 | Mixing Plate | 64.4B | 2.48B |
| 3:11:12 | Moon | 123B | 4.94B |
| 3:16:44 | Work Song 3 | 125B | 9.71B |
| 3:23:16 | Style Book 2 | 30.2B | 4.94B |
| 3:28:30 | Furnace 7 | 56.6B | 12.6B |
| 3:34:56 | Frit 3 | 60.5B | 7.98B |
| 3:41:35 | Whistle Tip 3 | 231B | 8.35B |
| 3:46:02 | Lungs 5 | 97.2B | 14.1B |
| 3:48:28 | **The Observatory is lit** (16,694 pieces) | 2.84T | 6.57B |
| 3:48:33 | **The Crater opens** | 1.26T | 6.31B |
| 3:50:05 | Cart 3 | 2.17T | 25.2B |
| 3:51:06 | Lessons 4 | 1.05T | 52.9B |
| 3:52:49 | Welsh Flannel Mitts 4 | 396B | 46.6B |
| 3:56:15 | Good Coal 4 | 589B | 25.9B |
| 3:59:08 | Airship Bellows | 1.87T | 110B |
| 4:01:18 | Furnace 8 | 4.86T | 295B |
| 4:06:17 | **Re-melt 4**, everything ×1.63, 51 hearts | 0 | 0 |
| 4:11:47 | Lessons 5 | 22.9T | 921B |
| 4:12:31 | Annealing Oven 4 | 60.8T | 1.48T |
| 4:13:16 | Cart 4 | 9.14T | 1.54T |
| 4:18:52 | Bigger Gather moons | 6.16T | 421B |
| 4:21:07 | Frit 4 | 26.1T | 6.57T |
| 4:30:39 | Lungs 6 | 98.5T | 6.83T |
| 4:37:44 | Work Song 4 | 24.7T | 2.49T |
| 4:45:00 | Annealing Oven 5 | 90.5T | 7.43T |
| 4:52:08 | Frit 5 | 52.3T | 3.29T |
| 5:02:37 | Lessons 6 | 117T | 10.6T |
| 5:08:26 | **The Crater is lit** (26,340 pieces) | 4.66aa | 10.9T |
| 5:08:26 | **The last breath** | 4.66aa | 10.8T |
| 5:09:49 | **Credits** | 4.66aa | 1.38T |

## Nearly idle: the whole evening

Seed 7. First times only: things bought back after a re-melt are left out.

| Time | What | Glints left | Per second |
| --- | --- | --- | --- |
| 48.0 s | Furnace 1 | 6.4 | 0.4 |
| 0:01:44 | Bigger Gather beads | 3.3 | 0.5 |
| 0:02:40 | Cherrywood Block | 2.1 | 1.1 |
| 0:03:12 | Lungs 1 | 14 | 3.2 |
| 0:04:40 | Furnace 2 | 2.3 | 3.4 |
| 0:06:48 | Good Coal 1 | 11 | 2.9 |
| 0:07:44 | Candy Cane | 15 | 5.2 |
| 0:09:04 | Wick | 1.1 | 5.5 |
| 0:10:24 | Gaffer's Chair 1 | 26 | 5.6 |
| 0:14:28 | Bigger Gather baubles | 33 | 0.5 |
| 0:21:47 | Amber | 336 | 1.9 |
| 0:26:43 | Cheeks | 29 | 6.7 |
| 0:35:14 | Welsh Flannel Mitts 1 | 49 | 8.3 |
| 0:42:47 | **The Bench is lit** (416 pieces) | 2,917 | 3.3 |
| 0:45:45 | **The Square opens** | 134 | 10 |
| 0:48:23 | Whistle Tip 1 | 2,802 | 40 |
| 0:48:23 | Furnace 3 | 2.7 | 40 |
| 0:48:47 | Jacks | 1,883 | 132 |
| 0:49:03 | Juno | 427 | 218 |
| 0:52:41 | Door Bell 1 | 39.6k | 266 |
| 0:52:49 | Cork Paddle | 5,281 | 435 |
| 0:56:43 | Copybook | 44 | 207 |
| 1:01:25 | Furnace 4 | 3,143 | 348 |
| 1:06:18 | Optic Mould | 4,709 | 573 |
| 1:11:30 | Lungs 2 | 1,918 | 577 |
| 1:17:43 | Cart 1 | 3,943 | 339 |
| 1:22:35 | Bigger Gather bells | 5,483 | 322 |
| 1:26:46 | Gaffer's Chair 2 | 47.7k | 651 |
| 1:31:48 | Sea | 5,895 | 1,766 |
| 1:36:21 | Annealing Oven 1 | 35.6k | 3,084 |
| 1:41:28 | Tweezers | 61.0k | 2,397 |
| 1:46:49 | Frit 1 | 4,655 | 1,930 |
| 1:50:48 | Good Coal 2 | 21.2k | 6,268 |
| 1:55:24 | Hal and Mal | 83.8k | 5,879 |
| 1:59:04 | Murrine Tray | 21.3k | 6,512 |
| 2:03:06 | Lessons 1 | 1.21M | 8,825 |
| 2:03:46 | Welsh Flannel Mitts 2 | 94.1k | 15.9k |
| 2:06:26 | **The Square is lit** (1,811 pieces) | 1.35M | 6,343 |
| 2:06:50 | **Re-melt 1**, everything ×2.50, 5 hearts | 0 | 0 |
| 2:30:31 | **The Harbour opens** | 38.8k | 16.2k |
| 2:30:47 | Glory Hole | 777k | 76.0k |
| 2:30:55 | Work Song 1 | 64.8k | 89.2k |
| 2:31:11 | The Long Drop | 323k | 120k |
| 2:33:59 | Cobalt | 15.9M | 106k |
| 2:33:59 | The Vicar | 13.3M | 106k |
| 2:33:59 | Style Book 1 | 10.3M | 106k |
| 2:38:33 | Furnace 5 | 2.59M | 110k |
| 2:46:38 | Silver Leaf | 789k | 240k |
| 2:52:50 | Bigger Gather lenses | 4.22M | 238k |
| 3:01:17 | Lungs 3 | 103M | 731k |
| 3:09:06 | Ruby | 54.3M | 1.02M |
| 3:18:20 | Ines | 10.4M | 1.80M |
| 3:22:42 | Whistle Tip 2 | 14.3M | 2.83M |
| 3:32:49 | Skylight | 146M | 1.29M |
| 3:38:31 | Lamplighter's Pole | 6.18M | 2.39M |
| 3:45:07 | Lessons 2 | 118M | 1.43M |
| 3:58:11 | Annealing Oven 2 | 29.5M | 606k |
| 3:58:19 | **Re-melt 2**, everything ×2.44, 17 hearts | 0 | 0 |
| 4:06:42 | Gaffer's Chair 3 | 20.5M | 3.96M |
| 4:15:32 | Vaseline | 397M | 3.13M |
| 4:16:12 | Cart 2 | 56.0M | 11.6M |
| 4:19:50 | Furnace 6 | 358M | 4.83M |
| 4:24:02 | Frit 2 | 1.09B | 6.57M |
| 4:24:50 | Work Song 2 | 61.1M | 12.2M |
| 4:31:50 | **The Harbour is lit** (7,503 pieces) | 2.93B | 8.08M |
| 4:33:11 | **The Observatory opens** | 74.1M | 11.2M |
| 4:36:57 | Overtone | 5.62B | 31.0M |
| 4:37:21 | Trailing Thread | 307M | 54.4M |
| 4:41:52 | Good Coal 3 | 6.64B | 36.1M |
| 4:42:16 | Door Bell 2 | 321M | 59.3M |
| 4:54:50 | Twin Ring | 99.2M | 55.4M |
| 4:57:34 | Bigger Gather domes | 1.00B | 142M |
| 5:02:01 | Crackle Bucket | 184B | 715M |
| 5:02:01 | Dr. Osei | 44.4B | 715M |
| 5:06:02 | Chorus | 48.0B | 668M |
| 5:10:59 | Welsh Flannel Mitts 3 | 143B | 692M |
| 5:11:39 | Lungs 4 | 4.80B | 960M |
| 5:15:39 | **Re-melt 3**, everything ×1.69, 31 hearts | 0 | 0 |
| 5:31:36 | Mixing Plate | 141B | 1.06B |
| 5:32:16 | Annealing Oven 3 | 31.4B | 2.31B |
| 5:36:37 | Lessons 3 | 439B | 2.41B |
| 5:36:53 | Moon | 19.2B | 2.68B |
| 5:45:13 | Work Song 3 | 434B | 2.99B |
| 5:54:51 | Style Book 2 | 22.9B | 3.54B |
| 6:12:59 | Furnace 7 | 6.45B | 2.64B |
| 6:32:28 | Frit 3 | 28.5B | 3.24B |
| 6:40:31 | Whistle Tip 3 | 28.4B | 7.87B |
| 6:49:38 | **The Observatory is lit** (16,077 pieces) | 3.87T | 1.86B |
| 6:52:11 | **The Crater opens** | 2.51T | 1.55B |
| 6:55:31 | Lungs 5 | 221B | 5.11B |
| 7:03:30 | Cart 3 | 50.1B | 6.73B |
| 7:11:21 | Lessons 4 | 67.8B | 7.82B |
| 7:29:38 | Welsh Flannel Mitts 4 | 811B | 6.75B |
| 7:42:52 | Good Coal 4 | 1.03T | 6.76B |
| 7:43:40 | **Re-melt 4**, everything ×1.50, 48 hearts | 0 | 0 |
| 8:07:01 | Airship Bellows | 1.28T | 26.8B |
| 8:16:14 | Furnace 8 | 339B | 64.1B |
| 8:36:28 | Lessons 5 | 13.7T | 142B |
| 8:48:17 | Annealing Oven 4 | 14.7T | 248B |
| 8:52:40 | Cart 4 | 5.33T | 419B |
| 9:01:31 | Bigger Gather moons | 7.22T | 297B |
| 9:05:41 | Frit 4 | 2.14T | 2.98T |
| 9:14:09 | Lungs 6 | 87.0T | 7.13T |
| 9:21:58 | Work Song 4 | 162T | 3.25T |
| 9:33:07 | Annealing Oven 5 | 717T | 4.18T |
| 9:42:52 | Frit 5 | 547T | 4.32T |
| 9:49:34 | **The Crater is lit** (28,803 pieces) | 3.37aa | 6.40T |
| 9:50:35 | **The last breath** | 4.04aa | 10.6T |
| 9:51:57 | **Credits** | 4.04aa | 1.34T |
