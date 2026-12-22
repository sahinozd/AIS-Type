# AIS-Type: Cloud Rescue

[![Ko-fi](https://img.shields.io/badge/Support%20me%20on-Ko--fi-FF5E5B?logo=ko-fi&logoColor=white)](https://ko-fi.com/sahinozd)

An offline, full-color retro horizontal shooter about an integration developer escaping a fictional BizTalk server room and rescuing an Azure integration platform. Built with MonoGame for Windows. No Azure account is needed and the game does not create or modify real Azure resources.

---

## Table of Contents

1. [Run](#run)
2. [Controls](#controls)
3. [Documentation](#documentation)
4. [Repository layout](#repository-layout)
5. [Artwork credits](#artwork-credits)
6. [Developer checks](#developer-checks)
7. [Support](#-support)

---

## Run

The easiest way to play is to download `AIS-Type-win-x64.zip` from the [latest release](https://github.com/sahinozd/AIS-Type/releases/latest), unzip it and start `AIS-Type.exe`. The release is self-contained, so no .NET installation is needed.

To run from source instead, install the .NET 10 SDK and run in the repository root:

```powershell
dotnet run --project .\src\AIS-Type
```

You can also open `AIS-Type.slnx` in Visual Studio or VS Code.

The first build restores MonoGame from NuGet. The game opens in a resizable window. F11 toggles fullscreen.

Each release also includes `AIS-Type-win-x64.msix`, the package for the Microsoft Store. `Tools/BuildMsix.ps1` builds it from a published folder, using the Store identity in `Artwork/Store/Identity.props`; the Store signs it on submission. The Store listing texts are in `Artwork/Store/listing.md` and the privacy policy is in [PRIVACY.md](PRIVACY.md).

### Android

The same game also runs on Android phones and tablets (Android 7.0 or newer), full screen in landscape with touch controls. Each release also includes `AIS-Type-android.apk`: download it on the phone and open it. Android asks once whether to allow installs from your browser or file manager.

To build it yourself, install the .NET Android workload once with `dotnet workload install android`, then build the APK:

```powershell
dotnet build .\src\AIS-Type.Android -c Release
```

The signed APK is written to `src\AIS-Type.Android\bin\Release\net10.0-android\com.sahinozd.aistype-Signed.apk`. To install it on a phone with USB debugging enabled, run `adb install -r` with that path. You can also deploy straight to a connected phone or an emulator with `dotnet build .\src\AIS-Type.Android -t:Run`.

The release workflow signs the APK with a keystore kept in three repository secrets: `ANDROID_KEYSTORE_BASE64` (the keystore file, base64-encoded), `ANDROID_KEYSTORE_PASSWORD` and `ANDROID_KEY_ALIAS`. Every release must be signed with the same key, or Android refuses to install it over the previous one. Without these secrets the workflow still builds an APK, but signs it with a throwaway debug key.

## Controls

- Arrow keys or WASD: move
- Hold Space or J: fire your full combined arsenal; each rocket pickup you collect (two at most) adds a homing rocket that launches automatically whenever the rockets are reloaded
- Hold K, Left Shift or C to charge while you keep steering (your guns keep firing, so you never need to hold the fire key as well), then release for a powerful shot: a full charge is a ball twice the height of your ship
- F or H: launch the front pod forward (after collecting the third drone); press again to call it back quickly
- Enter: start or continue
- P or Escape: pause and resume
- R or Enter: retry the current mission after defeat, keeping the weapons you had
- F11: toggle fullscreen; M: mute or unmute music and sound effects

On a touch screen:

- Put a thumb anywhere on the left side of the screen and slide it to steer; your guns fire on their own
- Hold CHARGE (bottom right) to charge, then release it for the charged shot
- POD launches the front pod; the pause button sits just below the score bar
- On the title screen, tap NEW GAME or CONTINUE; elsewhere, tap to skip scenes
- Back during a mission returns to the title screen, where Continue picks the run up at the start of that mission (from the second mission on); on the title screen Back closes the game

Fly through ten missions, rescue the captured Azure integration resources from their bosses and finally destroy Open Terrormetry. Pickups upgrade your guns, drones, front pod, hull and shield, and a retry keeps the weapons you had.

## Documentation

- [Gameplay](docs/gameplay.md): pickups and weapons, enemies, terrain and walls, bosses and the finale
- [Look and sound](docs/look-and-sound.md): the 32-bit pixel-art style, the scenery and the synthesized soundtrack
- [The integration theme](docs/integration-theme.md): the Azure Integration Services behind the story, with Microsoft Learn references

## Repository layout

```text
AIS-Type.slnx            solution
src/AIS-Type/            the game project (Windows)
  Game/                  entry point, game loop, screens, touch controls, levels and save game
  Simulation/            fixed-step gameplay: ship, enemies, terrain, bosses
  Rendering/             pixel-art drawing, post-processing, sprites and icons
  Audio/                 synthesized music and sound effects
  Testing/               the --self-test checks
  Content/               sprites, backgrounds and Azure icons
src/AIS-Type.Android/    Android app: compiles the same game sources and packages Content/ as assets
docs/                    gameplay, look and sound, and theme documentation
.github/                 CI and release workflow, issue and PR templates
```

## Artwork credits

The boss ship sprites are from [Boss Ships by RSL Labs](https://opengameart.org/content/boss-ships), created using artwork by [Skorpio](https://opengameart.org/content/part2artcom-with-skorpios-2nd-kit) and Wubitog of [part2art](http://arrall.com/part2art/). Player and enemy ships are from [Space Ship Construction Kit by Skorpio](https://opengameart.org/content/space-ship-construction-kit), using `4B.png`, `1.png`, `2.png`, `3.png`, `4.png`, `5.png`, `6.png`, `7.png`, `8.png`, `9.png`, `10.png`, `11.png` and `13.png` from the example ships. Both sets are licensed under [Creative Commons Attribution-ShareAlike 3.0](https://creativecommons.org/licenses/by-sa/3.0/). Their original PNG files are included unchanged, renamed to a consistent scheme such as `boss-aries.png` and `ship-enemy-07.png`; the game rotates, slices and scales them for animation. Space backgrounds are [Space Backgrounds by Rawdanitsu](https://opengameart.org/content/space-backgrounds-3), released under [CC0](https://creativecommons.org/publicdomain/zero/1.0/). The Azure service icons shown for rescued resources are property of Microsoft Corporation and identify the corresponding Azure services. Other visuals are generated by the game. The final boss, Open Terrormetry, is built from `Alien-Mothership2.psd` in the same kit's alien ships: its layers were exported to PNG, the turrets were separated from the hull, its colors and shading were restyled to match the Boss Ships pack, and the hull is cut into a twelve-part skeleton that the game animates. These derived images are shared under the same CC BY-SA 3.0 license. See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) for all third-party packages and licenses.

## Developer checks

```powershell
dotnet run --project .\src\AIS-Type -- --self-test
dotnet run --project .\src\AIS-Type -- --smoke-test
```

The self-test exercises the simulation without opening a window. The smoke test opens a window, renders several screens, and exits automatically. To jump straight to the final boss, Open Terrormetry, run `dotnet run --project .\src\AIS-Type -- --finale`. To watch the finale's destruction scene and the closing movie without playing, use `--ending` instead. To watch every boss fight in turn, about twelve seconds each with your hull kept full, use `--bosses`. None of these options touch your saved progress.

The Android launcher icons and launch screen are drawn from the same design as the Windows icon. After changing the icon design, regenerate them from the repository root with `dotnet run --project .\src\AIS-Type -- --make-android-assets`.

---

## ☕ Support

If you enjoy this game, consider [buying me a coffee](https://ko-fi.com/sahinozd). It helps keep the project maintained.
