# Store listing: AIS-Type

Texts for Microsoft Partner Center and Google Play Console (English).

- Microsoft Store: product AIS-Type, Store ID 9NSXMH14JPR0.
- Google Play: package `com.sahinozd.aistype`.

Keep Microsoft and Azure product names out of all store texts (name, descriptions, search terms):
the game uses them only inside, as part of its story.

## Product Name

AIS-Type

The same name on both stores. On Google Play too, the app name is just **AIS-Type**, without the "Cloud Rescue" subtitle.

## Short Description

Microsoft Store:

Escape the server room and rescue the cloud in a full-color retro horizontal shooter.

Google Play (80 characters at most; this one is 78):

Escape the server room and rescue the cloud in a retro side-scrolling shooter.

## Description

AIS-Type: Cloud Rescue is a full-color retro horizontal shooter about an integration developer escaping a fictional legacy server room and rescuing an integration platform in the cloud.

Fly ten missions between lit metal terrain and through narrow pipes, blast sixteen kinds of enemy craft and collect upgrades for your guns, drones, lasers, homing rockets and shield. Charge up a plasma shot that pierces everything in its path, and launch your front pod ahead of the ship. Each mission ends in a large animated boss fight, and the finale pits your weakened ship against Open Terrormetry, a giant mothership built from twelve moving parts. Every resource you rescue joins your growing platform.

Play with the keyboard on Windows, in a resizable window or fullscreen (F11), or with touch controls on Android phones and tablets: slide your thumb to steer while your guns fire on their own.

The game works fully offline, has no ads and no in-app purchases, and saves your progress so you can continue a run from the title screen.

This is a fan-made game. It does not use real cloud services, does not need an account and does not create or change any cloud resources.

## Features (Microsoft Store, one per line)

Classic side-scrolling shoot 'em up action in full color
Ten missions, each ending in an animated boss fight, plus a giant multi-part final boss
Upgrades for guns, drones, lasers, rockets and shield, saved between missions
Charged plasma shots and a launchable front pod
Keyboard controls, windowed or fullscreen
Fully offline: no ads, no accounts, no tracking

## Search Terms (Microsoft Store, up to 7)

shooter, shmup, retro, arcade, spaceship, side-scroller, boss fights

## What's New (Microsoft Store "What's new", Google Play release notes, 500 characters at most)

First release on Google Play and the Microsoft Store. Ten missions with animated boss fights, a giant final boss, upgrades saved between missions, keyboard controls on Windows and touch controls on Android.

## Graphics

Microsoft Store:

- Screenshots: `screenshot-01.png` to `screenshot-06.png` in this folder (1920x1080), taken from the
  v1.1 gameplay video: laser fire, terrain run, boss warning, boss fight, boss defeated and resource
  rescue.

Google Play (files in [GooglePlay](GooglePlay)):

- App icon (512x512): `GooglePlay/icon-512.png`, `../AppIconMaster.png` doubled with nearest-neighbor
  scaling so the pixel art stays sharp.
- Feature graphic (1024x500, 24-bit PNG without alpha, as Play requires): `GooglePlay/feature-graphic.png`,
  cropped from the boss fight in `screenshot-04.png`.
- Google Play Games on PC logo (600x400, transparent PNG): `GooglePlay/pc-logo-600x400.png`. Play
  centres it over the feature graphic to make the game card. Made with
  `dotnet run --project src/AIS-Type -- --make-play-logo`: the title in the game's pixel font, with a dark
  outline so it stays readable over the boss fight.
- Tablet and Chromebook screenshots: the same six screenshots (16:9, 1920x1080, within Play's
  1080-7680 px rule for large screens).
- Phone screenshots: `screenshot-01.png` to `screenshot-06.png` in this folder. They are 16:9, which
  Play accepts. Play refuses other ratios, such as 5:3 or 16:10.

## Category

- Microsoft Store: Games > Action & adventure
- Google Play: Games > Arcade

## Content Rating Notes (Google Play questionnaire)

Category Game. Violence: yes, fantasy only: spaceships and machines shot down, no people, no blood.
Fear, sexual content, language, drugs, gambling: no. Users interact or share content: no. Shares
location: no. Digital purchases: no.

## Data Safety (Google Play)

Collects or shares any user data: no. The app has no ads and doesn't use the advertising ID. It
requests no Android permissions.

## Privacy Policy

https://github.com/sahinozd/AIS-Type/blob/main/PRIVACY.md

## Copyright

© 2026 Sahin Ozdemir

## Additional License Terms

Ship and boss sprites are licensed under CC BY-SA 3.0; see https://github.com/sahinozd/AIS-Type/blob/main/THIRD_PARTY_NOTICES.md

## Restricted Capability Note (Microsoft Store, runFullTrust)

AIS-Type is a .NET and MonoGame desktop game packaged as MSIX. runFullTrust is required to run the game
executable.
