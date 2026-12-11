[![Twitter URL](https://img.shields.io/twitter/url/https/twitter.com/deanthecoder.svg?style=social&label=Follow%20%40deanthecoder)](https://twitter.com/deanthecoder) [![GitHub Repo stars](https://img.shields.io/github/stars/deanthecoder/GoldenAxe?style=social&label=Star)](https://github.com/deanthecoder/GoldenAxe/stargazers)

> **Android port for the Retroid Pocket 6.** This fork adds an Android build of [Dean Edis's Golden Axe](https://github.com/deanthecoder/GoldenAxe) (v0.10). The game is his; everything below the next heading is his README. The port only adds the `GoldenAxe.Android` folder and leaves his code untouched.
>
> ![The Android port running on a Retroid Pocket 6](img/retroid-pocket-6.gif)
>
> **Install:** download `GoldenAxe.apk` from [Releases](https://github.com/0day1day/golden_axe/releases/latest) and sideload it. Needs Android 11 or later on an ARM64 device with a gamepad.
>
> | Action | Retroid Pocket 6 |
> | --- | --- |
> | Move | D-pad or left stick (double-tap left or right to run) |
> | Attack, choose a hero, advance dialogue | A |
> | Jump | B |
> | Cast magic | Y |
> | Dismount | L1 + B |
> | Pause or resume | Start |
> | Return from hero selection to the title | Select |
>
> **Build:** `GoldenAxe.Android/build.sh [ssh-host]` builds `dist/GoldenAxe.apk` in Docker on an x86-64 machine; or run the `docker build` line at the top of `GoldenAxe.Android/Dockerfile` yourself. Clone with `--recursive`.
>
> Pull requests are welcome. Same MIT license as the original; Golden Axe's artwork, music and sound effects belong to Sega.

# Golden Axe

**Ride a dragon, steal back your potions and take on Death Adder.** Play the 1989 arcade campaign as Ax Battler, Tyris Flare or Gilius Thunderhead in a native C# recreation for Windows and macOS. The original pixel art, music and sound effects are here, with post-processing effects not possible in the original.

As a kid I loved this game, literally spending hours watching people play at the arcade whilst I rationed out my limited money so I could play it myself. Even watching the auto-play was exciting.

My aim was to keep the graphics and behaviour authentic, but with extra touches to complement the game. There's no 'upscaled' sprites, but there are many visual tweaks and improvements made throughout.

![Tyris rides a red dragon and fires at an enemy in the forest](img/dragon-ride.webp)

## What I added

- **Firelight and lightning.** The ground glows red beneath Tyris’s dragon and slowly cools after the flame passes. Gilius’s lightning cages light up each enemy they catch.
- **Moving shadows.** Fighters cast long shadows across the scenery. Circle the campfire and your shadow swings around with you, darkest at your feet.
- **Transparency and softer sprite edges.** You can see the scenery through a sword swipe. A little of the background shows through the black outlines of the fighters, while the detail inside each sprite stays crisp.
- **Particle effects.** Blue sparks drift up from potions, and smoke curls up behind dragon fire. Skeletons break through the earth in a plume of dust that drifts with the wind. When Death Adder’s axe lands, the blood spatters and stays on the stone.
- **Smoother palette transitions.** Green creeps into the trees as you cross the first forest. Later, the sky over the eagle’s back fades from blue to peach.
- **Full-campaign autoplay.** Leave the title running and watch the hero break out of a crowd, pick a moment to spend potions and take on Death Adder.
- **A little company at camp.** While the thieves make off with your potions, a frog goes hopping past the sleeping party.
- **A gentler camera** follows the action over ledges and bridges.
- **A glint on the water** catches the swell beneath Turtle Village.

## In motion

![Tyris calls down a dragon that breathes fire across the battlefield](img/tyris-dragon.webp)

![Projected fighter shadows on the arcade scenery](img/shadows.gif)

![Highlights travelling across the water beneath Turtle Village](img/turtle-surf.gif)

## Meanwhile, at camp…

I found this little chap’s hopping animation in the original Golden Axe ROM. As far as I can tell, the arcade game never used it. I thought camp would be more fun with a frog, so here he is.

![A frog hops behind the sleeping dwarf as thieves arrive at camp](img/golden-axe-camp-frog.gif)

## Play Golden Axe

Download the installer for Windows x64, the disk image for Apple Silicon or Intel Mac, or the archive for Linux x64. On Linux, extract the archive and run `./GoldenAxe` inside the extracted folder. [Download Golden Axe](https://github.com/deanthecoder/GoldenAxe/releases/latest)

Press a key or the left face button on a connected gamepad to start. At the skull, move left or right to rotate the heroes, then press Attack to choose.

| Action | Keyboard | Gamepad |
| --- | --- | --- |
| Move | Arrow keys | D-pad or left stick |
| Run | Double-tap Left or Right | Double-tap left or right on the D-pad or stick |
| Attack, choose a hero, advance dialogue or skip the map | Ctrl | Left face button (Xbox X / PlayStation □) |
| Jump | Space | Top face button (Y / △) |
| Cast magic | Tab | Right face button (B / ○) |
| Dismount | Shift + Space | Left shoulder + Jump |
| Pause or resume | P | Start / Options |
| Return from hero selection to the title | Esc | Back / View / Create |

Leave the title screen idle for 15 seconds to watch a hero play. Press Attack during autoplay to return to the title. Launch with `--mute` for quiet play.

## A couple of my other projects

I first built Golden Axe as a playable screensaver for [G33kShell](https://github.com/deanthecoder/G33kShell).

I also rebuilt Wolfenstein 3D in C# as [Wolfenshine](https://github.com/deanthecoder/Wolfenshine), with many post-processing effects.

[![The same Wolfenshine corridor split diagonally between enhanced lighting and the original-style renderer](img/wolfenshine-comparison.png)](https://github.com/deanthecoder/Wolfenshine)

## Credits

Thank you to **atomic14** for documenting the System 16B arcade data. The campaign targets the US set 6 release. Golden Axe, its artwork, music and sound effects belong to Sega. The code license below applies to the source.

[atomic14’s Golden Axe project](https://github.com/atomic14/golden-axe)

I built this recreation with some help from OpenAI Codex.

## License

Licensed under the MIT License. See [LICENSE](LICENSE) for details.
