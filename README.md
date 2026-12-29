# One Good Breath

![One Good Breath. A glass ball on a blowpipe in front of a dark window](press/card.jpg)

**The moon fell down. You blow glass. Start small.**

**[Play it in your browser](https://nearbycoder.github.io/one-good-breath/play/)** · **[Website](https://nearbycoder.github.io/one-good-breath/)**

Hold to blow. Keep turning so it does not sag. Let go when it sings. One breath makes one piece, and that is the whole game: everything you buy changes what the breath does.

You start with a marble on a bench. The village has been dark since the moon came down on a Tuesday, so whatever you make gets hung up, and the place gets lighter. Then it is lanterns, bells, fishing floats, a lens for the lighthouse and a dome for the observatory. The last one is bigger.

Nothing fails. If it droops, somebody collects those. If it bursts, that is a style too, and it has a name.

- Three to four hours to a proper ending, then other villages write in
- Seven shapes, six skins, seven colours, all of which change how the glass behaves
- The upgrade screen is the tool wall of the workshop, with prices in chalk
- Mouse, keyboard, controller or one finger. Settings for hands that would rather not hold, or not let go
- No account, no adverts, nothing to buy

## Download

| | |
| --- | --- |
| [Windows](https://github.com/nearbycoder/one-good-breath/releases/download/v1.0.0/one-good-breath-1.0.0-windows.zip) | Windows 10 or 11, 64-bit |
| [Mac](https://github.com/nearbycoder/one-good-breath/releases/download/v1.0.0/one-good-breath-1.0.0-mac.zip) | Apple silicon, M1 or newer |
| [Linux](https://github.com/nearbycoder/one-good-breath/releases/download/v1.0.0/one-good-breath-1.0.0-linux.zip) | 64-bit x86 |
| [Android](https://github.com/nearbycoder/one-good-breath/releases/download/v1.0.0/one-good-breath-1.0.0-android.apk) | Phones and tablets, 64-bit |

None of these has a paid certificate, so Windows and Mac warn you the first time. The README in each zip says what to click. `SHA256SUMS.txt` is next to them on the [release page](https://github.com/nearbycoder/one-good-breath/releases/latest). On an iPhone or iPad, use the browser version.

## Controls

| | Mouse | Keyboard | Controller | Touch |
| --- | --- | --- | --- | --- |
| Blow | Hold the button | Hold Space | Hold A or the right trigger | Hold a finger down |
| Turn | Move sideways | A and D, or the arrows | Left stick | Slide the finger |
| Let go | Let go | Let go | Let go | Lift off |

The game turns the pipe slowly by itself, so holding still is a perfectly good way to play.

## Building it

You need Unity 7000.0.0b2 with the modules for the platforms you want. The scripts are written for Linux.

```sh
tools/check.sh                    # compiles all the C# in seconds, without the editor
tests/bot/run.sh                  # the rules: unit tests, then three players from new game to credits
tools/dev.sh                      # a quick Linux build
tools/play.sh "new; wait 2; hold 1.8; shot first"   # plays it without a screen and takes a picture
tools/release.sh 1.0.0            # every platform, packed into dist/
```

The models, surfaces and sounds are in the repository already built. To build them again:

```sh
models/build.sh shop              # or tools, village, harbour, heights, people. Needs bloodshot
audio/build.sh                    # music and effects. Needs clang and ffmpeg
site/build_media.sh               # pictures, films and file sizes for the website
node site/sizes.mjs dist          # only the file sizes
node site/test.mjs                # opens the website at four sizes and looks for trouble. Needs Chrome
```

| Folder | What is in it |
| --- | --- |
| `unity/Assets/OGB/Rules` | The game without pictures: plain C#, no Unity in it, tested by a bot |
| `unity/Assets/OGB/Game` | Everything you see and hear |
| `unity/Assets/OGB/Shaders` | One shader for the world, one for the glass |
| `models/` | Every model and texture, as `.blood` code |
| `audio/` | The synthesiser and the score |
| `site/` | The website |
| `docs/` | The [design](docs/DESIGN.md), the [decisions](docs/DECISIONS.md) and the [graphics](docs/GRAPHICS.md), with each technique on and off |

## Licence

MIT, see [LICENSE](LICENSE). Where everything came from is in [CREDITS.md](CREDITS.md).
