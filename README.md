# AIS-Type: Cloud Rescue

[![Ko-fi](https://img.shields.io/badge/Support%20me%20on-Ko--fi-FF5E5B?logo=ko-fi&logoColor=white)](https://ko-fi.com/sahinozd)

An offline, full-color retro horizontal shooter about an integration developer escaping a fictional BizTalk server room and rescuing an Azure integration platform. Built with MonoGame for Windows. No Azure account is needed and the game does not create or modify real Azure resources.

---

## Table of Contents

1. [Run](#run)
2. [Controls](#controls)
3. [Artwork credits](#artwork-credits)
4. [The integration theme](#the-integration-theme)
5. [Developer checks](#developer-checks)
6. [Support](#-support)

---

## Run

The easiest way to play is to download `AIS-Type-win-x64.zip` from the [latest release](https://github.com/sahinozd/AIS-Type/releases/latest), unzip it and start `AIS-Type.exe`. The release is self-contained, so no .NET installation is needed.

To run from source instead, install the .NET 10 SDK and run in this folder:

```powershell
dotnet run --project .\AIS-Type.csproj
```

The first build restores MonoGame from NuGet. The game opens in a resizable window. F11 toggles fullscreen.

## Controls

- Arrow keys or WASD: move
- Hold Space or J: fire your full combined arsenal; once found, homing rockets launch automatically whenever they are reloaded
- Hold K to charge, then release for a powerful shot
- Hold L to launch rockets manually without firing the guns (after finding the rocket expansion)
- Enter: start or continue
- P or Escape: pause and resume
- R or Enter: retry the current mission after defeat
- F11: toggle fullscreen; M: mute or unmute music and sound effects

Destroy enemies to earn occasional rotating pickups, each shown as a gold-framed icon: a green medical cross repairs the hull, stacked bullets raise weapon power, a small force pod adds a firing drone (up to three), a fan of shots adds spread fire, a green battery increases maximum hull capacity, a red and blue laser wave adds a weapon expansion, and a blue energy ring recharges the shield. Your base armament is a bank of classic straight bullets: each power pickup adds another parallel barrel, up to a maximum of three, and drones attach to your ship like R-Type force pods and fire alongside you. Weapon expansions are found while playing and combine with that base instead of replacing it: the first adds the blue sinus laser, the second adds the red inverted-sinus laser completing the braid, and the third unlocks homing rockets that launch automatically with your guns, always as a pair of two at most. Drops only contain upgrades you can still use, and a fully maxed ship receives none. Shield recharges are rare: they only drop when your shield is below half, and at most once every 30 seconds. Every mission also fields its own signature enemy with a unique movement style and attack, from scissor volleys and shard bursts to mine droppers, laser lances and rapid bolt trains. Marked caches are rare, but shooting one gives a bonus and an upgrade. The shield absorbs damage before the hull. Upgrades and score carry between missions; the next mission also repairs some hull. A retry restores equipment, shield, hull and score from the beginning of that mission. Progress is saved automatically after each completed mission: the title screen offers Enter for a new game and C to continue the saved run from its next mission. Finishing the campaign clears the save.

An animated introduction establishes the BizTalk migration, the nine captured cloud resources and their captor, Open Telemetry; press Enter or Space to skip it. Homing rockets acquire the nearest visible enemy or boss. Each of the ten missions ends in a large boss encounter whose artwork itself is animated: the wings of each boss flap around hinge joints while its hull pulses and tilts, and its weapon mounts glow as a telegraph before every volley. A boss cannot be damaged until it opens fire itself, so survive its approach first. Every boss has a unique arsenal on top of the shared behaviors: straight laser lances, proximity-fused cluster mines, deployable rapid-fire turrets, shard rings, lane curtains and homing barrages, and all of it intensifies with your firepower: heavier armor, faster recovery and extra volleys against a fully equipped ship. Bosses hunt your altitude, lead their shots toward where you are flying, and switch to a punishing heavy pattern if you fly too close. Below half health they enrage. Mission 8 introduces the Pipeline Hydra, which floods three pipeline lanes with streaming data bolts and dispatches homing extraction drones. Touching any part of the boss damages your ship. A boss defeat in missions one to nine leads into animated extraction, escort and deployment scenes, where the official Azure service icons mark every rescued resource joining the growing EAI platform. The icons are cleaned up when the game loads: opaque white and baked checkerboard backgrounds are removed, empty margins are trimmed and smooth mipmaps are generated, so they sit crisply on the dark scenes at every size.

Ordinary enemies fire repeated aimed attacks, spread volleys or mines once they are on screen. The pressure adapts to your arsenal: the more power, drones, spread and weapon expansions you carry, the faster waves spawn, the tougher their ships get, and the more reinforced and relentless the mission boss becomes, while a freshly repaired bare hull faces the gentler base cadence. Waves also become denser as a mission progresses, and some enemies lead their shots toward your movement: change direction to evade them. Eleven wave formations mix ten hostile types, including orange divers that lock on and ram your ship, tinted purple fortresses that fire five-shot fans, and cyan snipers that hold range on the right while tracking your altitude and firing fast aimed bolts. From the mission midpoint, and from the start of later missions, an extra hunter joins every other wave. Enemy fire and collisions cost serious hull, and finishing a mission repairs only a little, so dodge instead of trading hits. Watch for glowing muzzles, manage the rocket reload and use the brief post-hit invulnerability to escape. Bosses have reinforced hulls and longer volleys, but still warn before attacking. The first mission flies through an animated BizTalk server room with scrolling racks, status displays and foreground structures.

Every mission is built from layered parallax scenery: an aurora-tinted sky with a horizon glow, a procedural planet, drifting nebulae and haze banks, falling light shafts, two silhouette layers of ridges or tech towers with blinking beacons, a distant lit city behind the main skyline, hanging ceiling tech, rooftop antennas, and fast foreground dust streaks. Enemy ships have flickering engine exhausts and flash white when your shots connect, and bosses flash on every hit. All scenes render to a supersampled 32-bit-color canvas at twice the logical resolution with smooth linear filtering, so edges, curves and rotated sprites stay clean instead of blocky. A bloom pass makes lasers, shots, engines and explosions glow, explosion sparks blend additively, a soft vignette frames the action under the HUD, and the screen shakes briefly on kills, hits and boss destruction.

Security gates block your path several times per mission: armored walls that scroll toward you with a narrow opening. Fly through the opening, blast a hole through a wall segment, or, when the opening is sealed by a pulsing lock, destroy the lock for bonus points before the wall reaches you. Crashing into a gate costs heavy hull damage.

The tenth mission is the Observability Nexus. Open Telemetry, the entity that silently traced every battle you fought, drains all your equipment on entry: you start the finale with a bare hull, one weapon and no drones, shield or spread. Gear caches appear far more often during the level and return your weapon, power, drone and spread upgrades one at a time, so fight for every one, but you will still face the end weakened. Open Telemetry is not a resource to rescue but the end boss to destroy: a colossal amber watcher with far more armor than any other boss, and because it traced them all, it replays every previous boss's attack pattern, cycle after cycle, with extra aimed fire woven into every volley. Destroying it plays a target-lock and shatter sequence in which every span, metric and log is purged, and earns the final trophy: ONE MILLION DOLLARS of Azure credits, raised pinky included. The closing movie then builds a complete Logic Apps stateful workflow action by action in the designer, from the HTTP trigger through conditions, review switch, escalation and order processing, and finally calls an API Management API named mission-completed, which stores a payload on Blob Storage and sends a Service Bus message that a Function picks up, answering HTTP 200 OK: game completed.

The soundtrack gives every mission its own war anthem: ten original tracker-style themes in tense minor and Phrygian keys, with a string section, driving bass, a restrained dark arpeggio, brass hits that lift the chorus, a harmony line, martial marching snare, crash cymbals and tom fills, plus a separate menacing boss theme. Sound effects are layered for extra punch, from bell pickups to a full brass victory fanfare with a closing chord. Music and sound effects are synthesized locally by the game and do not require downloaded audio files.

## Artwork credits

The boss ship sprites are from [Boss Ships by RSL Labs](https://opengameart.org/content/boss-ships), created using artwork by [Skorpio](https://opengameart.org/content/part2artcom-with-skorpios-2nd-kit) and Wubitog of [part2art](http://arrall.com/part2art/). Player and enemy ships are from [Space Ship Construction Kit by Skorpio](https://opengameart.org/content/space-ship-construction-kit), using `4B.png`, `1.png`, `3.png`, `5.png`, `7.png`, `8.png`, `10.png` and `13.png` from the example ships. Both sets are licensed under [Creative Commons Attribution-ShareAlike 3.0](https://creativecommons.org/licenses/by-sa/3.0/). Their original PNG files are included unchanged under descriptive names; the game rotates, slices and scales them for animation. Space backgrounds are [Space Backgrounds by Rawdanitsu](https://opengameart.org/content/space-backgrounds-3), released under [CC0](https://creativecommons.org/publicdomain/zero/1.0/). The Azure service icons shown for rescued resources are property of Microsoft Corporation and identify the corresponding Azure services. Other visuals are generated by the game. See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) for all third-party packages and licenses.

## The integration theme

Azure Integration Services brings together services used to connect applications, data and processes across cloud and on-premises environments. This game uses an intentionally simplified and fictional architecture:

1. **Logic Apps** orchestrates workflows and connects systems.
2. **API Management** publishes, secures and manages APIs.
3. **Service Bus** brokers enterprise messages through queues and topics.
4. **Azure Functions** runs event-driven integration code.
5. **Event Grid** routes discrete events to subscribers.
6. **Event Hubs** ingests event streams.
7. **Blob Storage** holds payloads and other unstructured data.
8. **Data Factory** orchestrates data movement and transformation pipelines.
9. **Integration Account** holds B2B artifacts used with Logic Apps.

The final boss, **OpenTelemetry**, is a real open-source framework for vendor-neutral traces, metrics and logs. In this game it is the villain that traced every battle, so it is destroyed rather than rescued.

Event Hubs, Blob Storage and Data Factory are complementary Azure services represented in the fictional platform. OpenTelemetry is an open-source observability framework supported by Azure Monitor; casting it as the villain is purely a joke. The depicted connections are illustrative, not deployment guidance. A real BizTalk modernization requires an assessment of existing orchestrations, maps, adapters, messaging guarantees, security and operational requirements.

Microsoft Learn references:

- [Logic Apps overview](https://learn.microsoft.com/en-us/azure/logic-apps/logic-apps-overview)
- [API Management overview](https://learn.microsoft.com/en-us/azure/api-management/api-management-key-concepts)
- [Azure Functions overview](https://learn.microsoft.com/en-us/azure/azure-functions/functions-overview)
- [Azure messaging options](https://learn.microsoft.com/en-us/azure/architecture/guide/technology-choices/messaging)
- [Data Factory introduction](https://learn.microsoft.com/en-us/azure/data-factory/introduction)
- [OpenTelemetry on Azure Monitor](https://learn.microsoft.com/en-us/azure/azure-monitor/app/opentelemetry-overview)
- [Basic enterprise integration on Azure](https://learn.microsoft.com/en-us/azure/architecture/reference-architectures/enterprise-integration/basic-enterprise-integration)
- [Integration accounts for B2B workflows](https://learn.microsoft.com/en-us/azure/logic-apps/logic-apps-enterprise-integration-create-integration-account)

## Developer checks

```powershell
dotnet run --project .\AIS-Type.csproj -- --self-test
dotnet run --project .\AIS-Type.csproj -- --smoke-test
```

The self-test exercises the simulation without opening a window. The smoke test opens a window, renders several screens, and exits automatically.

---

## ☕ Support

If you enjoy this game, consider [buying me a coffee](https://ko-fi.com/sahinozd). It helps keep the project maintained.
