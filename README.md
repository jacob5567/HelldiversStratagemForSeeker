# HelldiversStratagemForSeeker

A client-side Risk of Rain 2 mod for the Seekers of the Storm DLC. It shows Seeker's **Meditate** input as a stratagem panel in the top left of the HUD, in the style of Helldivers 2.

![The stratagem panel while meditating, two arrows entered](https://raw.githubusercontent.com/jacob5567/HelldiversStratagemForSeeker/main/docs/screenshots/meditating.jpg)

While you play Seeker with Meditate as your Special:

- **Stratagem panel:** a "STRATAGEMS" tab with one Meditate row, under the money counter. The row shows a lotus stratagem icon and Meditate's name, and a badge on the icon with your Tranquility count (the chakra gates opened, 1 to 7).
- **Ready and cooldown:** outside meditation the row reads "Ready", or counts down the cooldown ("Cooldown T-00:12"). While Meditate recharges the icon is greyed out and its colour fills back in from the top, and the name is dimmed.
- **Arrow input:** while you meditate, the row shows the five arrows to press. Each one you enter turns yellow. A wrong key flashes the next arrow red; as in the base game, it doesn't reset the sequence but takes a second off the timer. A bar along the bottom of the row drains over Meditate's 5-second limit.
- **Success:** all five arrows turn yellow and the row flashes, then the cooldown starts.
- **Ally cards moved clear:** the game's ally cards start just under the money counter, where the panel goes, so while the panel shows they start below it instead. With [SevenUI](https://thunderstore.io/package/sevenstack/SevenUI/)'s flat panels and tight margins, which already move them lower, they're left where SevenUI puts them.
- **The game's own arrows hidden:** while meditating, the arrows and timer the game draws around the crosshair are made invisible, since the panel replaces them. A setting brings them back.

![A wrong key flashing the next arrow and the timer bar red](https://raw.githubusercontent.com/jacob5567/HelldiversStratagemForSeeker/main/docs/screenshots/wrong-key.jpg)
![The icon greyed and half refilled while Meditate recharges](https://raw.githubusercontent.com/jacob5567/HelldiversStratagemForSeeker/main/docs/screenshots/cooldown.jpg)

![A Gunner Drone's card moved below the panel, with the game's own HUD layout](https://raw.githubusercontent.com/jacob5567/HelldiversStratagemForSeeker/main/docs/screenshots/ally-cards.jpg)

While you spectate a Seeker teammate, the panel shows their Meditate, as the game's own overlay does.

The mod never changes gameplay and never sends anything over the network. It works when you join a host who doesn't have it installed.

## Configuration

Edit `BepInEx/config/sevenstack.HelldiversStratagemForSeeker.cfg`, or use the in-game settings menu if [Risk Of Options](https://thunderstore.io/package/Rune580/Risk_Of_Options/) is installed.

| Setting | Default | Description |
|---|---|---|
| `Enabled` | true | Show the stratagem panel while playing Seeker with Meditate. |
| `HeaderText` | STRATAGEMS | The label on the panel's header tab. |
| `OffsetX` | 0 | Moves the panel right of its place under the money counter, in HUD pixels (negative moves it left). |
| `OffsetY` | 0 | Moves the panel down from its place under the money counter, in HUD pixels (negative moves it up). |
| `Scale` | 1 | The panel's size, from 0.5 to 2 times its normal size. |
| `ShowTimerBar` | true | While meditating, show a bar along the bottom of the row that drains over Meditate's time limit. |
| `HideVanillaOverlay` | true | While meditating, hide the game's own arrows and timer around the crosshair. |
| `DebugLogging` / `DumpKey` | false / F8 | Log extra detail, and with it on, press the key to log what the mod knows about Meditate. |
| `DebugAlwaysShow` | false | Show the panel on any survivor, with a sample sequence, for checking its layout. |

## Notes

- With Palm Blast as your Special, or while Essence of Heresy replaces it, the panel stays hidden.
- While spectating, a teammate's arrows reach your game over the network, so they can show a moment late. A wrong key isn't sent to other players, so the red flash only shows for your own Seeker.
- The panel's text is in Chakra Petch, an open-license font close to Helldivers 2's. Languages the game draws in Noto Sans, such as Russian, Chinese, Japanese and Korean, keep the game's font (or, with [RiskUI](https://thunderstore.io/package/Bubbet/RiskUI/) installed and enabled, RiskUI's).

## Building

Requires the .NET 8 SDK and a local Risk of Rain 2 install.

```sh
dotnet build -c Release   # also copies the DLL into the r2modman Default profile
./build.sh                # builds and writes dist/HelldiversStratagemForSeeker-<version>.zip for Thunderstore
```

Paths default to the Steam and r2modman locations on Linux. Override `RoR2Dir` and `ProfileDir` in a `Directory.Build.props.user` file (see `Directory.Build.props`).

`tools/make_icon.py` draws `thunderstore/icon.png`, and `tools/make_stratagem_icons.py` draws the panel's stratagem icon, `textures/MeditateStratagem.png`.

In-game tests are in `tests/`, run with [ModTestRunner](https://github.com/jacob5567/ModTestRunner): `./build-tests.sh ../HelldiversStratagemForSeeker`, then `./run-tests.sh --mod HelldiversStratagemForSeeker`. The `screenshots` suite photographs each look of the panel, and `tools/compare_screenshots.py` lays them beside Helldivers 2 screenshots kept in `tests/reference/` (not in the repo).

The version lives in `thunderstore/manifest.json`. To release, bump it, run `./build.sh`, and publish a GitHub release tagged `v<version>` with the zip attached. The publish workflow then uploads that zip to Thunderstore.

## License

[GPL-3.0](https://github.com/jacob5567/HelldiversStratagemForSeeker/blob/main/LICENSE). The Chakra Petch font is by The Chakra Petch Project Authors, under the SIL Open Font License 1.1 ([fonts/OFL.txt](https://github.com/jacob5567/HelldiversStratagemForSeeker/blob/main/fonts/OFL.txt)).
