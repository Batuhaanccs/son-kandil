# Son Kandil

Batuhan Tunç

**CSE 4213 Game Programming · Final project · 3D track · Unity 6.3 LTS (6000.3.11f1)**

Keep the last *kandil* (oil lamp) burning for five nights at an Anatolian caravanserai. Travelers follow its light across the steppe, and creatures from folklore hunt them on the road. Leave the ramparts to escort stragglers, open the wicket to let them through, and get back to the main gate before the horde breaks it. A brighter flame brings more gold and a larger siege.

## Yolculuk, the journey

The main game. The caravanserai has fallen and Erlik Han has swallowed the sun. The watchman takes the last kandil in his left hand and walks through four chapters to bring the fire back.

| Chapter | Place | Ends with |
|---|---|---|
| I · Kül Bozkırı | Ash steppe, a ruined shrine, the sinkhole | The way down opens |
| II · Derin Şehir | Underground market, flooded cistern, air shaft, temple | The temple's guard falls |
| III · Ergenekon | Snow valley, frozen lake, three cold forges, the iron gate | Tepegöz |
| IV · Erlik'in Sarayı | Burning lake, iron yard, forge, cells, throne hall | Erlik Han |

The lamp is light, resource and weapon. Its flame shrinks over time and grows with the embers creatures leave behind. A burst of flame tears dark curtains and burns through armour. In Ergenekon it relights the forges that melt a way through the mountain. A badly hurt creature reels with a glowing outline: finish it with the yatağan to recover health.

| Input | In the journey |
|---|---|
| WASD / mouse | Move / look |
| Left Shift / Space | Run / jump (clear Erlik's fire rings) |
| Left click or Enter | Fire |
| 1–5 or wheel | Kubur, Alaybozan, Zemberek, Humbara, Yada Taşı, once found |
| Right click | Burst of flame from the kandil |
| F | Yatağan |
| E | Interact |
| Esc | Pause |

Hearths are checkpoints. Finishing a chapter saves the journey, and the menu then offers *Yolculuğa devam* and *Baştan başla*. *Yol* opens the chapter map, where any chapter can be walked on its own without touching a saved journey. Falling again and again at one place softens the blows there.

The original wave defence is still in the menu as *Nöbet* (five nights) and *Sonsuz* (endless). The sections after the run instructions describe it.

### How the journey maps to the 3D rubric

| Criterion | What the journey adds | Main scripts |
|---|---|---|
| NPC and enemy behavior | Eight creatures on NavMesh with patrol, search, chase, attack, flinch and reel states. Sight cone, line-of-sight raycast, hearing and calls to nearby allies. Attack tokens keep crowds fair. Tepegöz and Erlik Han pick moves by distance and health phase. The wolf Bozkurt leads the way and bites. | `Fiend`, `FiendState`, `FiendData`, `LordMind`, `LordData`, `WolfGuide` |
| Core loop and game state | Chapter card, play, pause, fall, report and epilogue in one state machine | `JourneyDirector`, `JourneyCarryOver` |
| Level and environment | Four carved levels with distinct regions, hearth light leading the way and a baked NavMesh each | `LevelAssembler`, `CarvedMeshImporter`, `HallMood` |
| 3D physics and interaction | Pickups, sliding doors with keys, forges and a melting gate, dark curtains, thrown shells, hazards that return the player to firm ground | `Pickup`, `SlidingDoor`, `Forge`, `MoltenGate`, `ShadowWard`, `ArmShell`, `HurtZone`, `FallGuard` |
| UI and HUD | Health, flame, ammunition, keys and the boss bar follow events | `JourneyHud`, `LordBar`, `JourneyMenus` |
| Animation and visual feedback | Rigged 3D arms and weapons with a speed-driven blend tree, sprite creatures with telegraphed poses | `JourneyArms`, `FiendView` |

## Run

- **Unity** — Open the project root in Unity Hub with **6000.3.11f1**. Open `Assets/_Project/Scenes/Kervansaray.unity`, press **Play** and choose *Yolculuk*.
- **Windows** — Extract the complete build and run the game executable beside its `_Data` folder.

## Keyboard and mouse

The wall guns use dedicated Input System actions in `InputReader`. The other bindings come from [SonKandilControls.inputactions](Assets/_Project/Settings/Input/SonKandilControls.inputactions).

| Input | Action |
|---|---|
| WASD or arrow keys / mouse | Move / look |
| Left Shift / Space / C or Left Ctrl | Sprint / jump / crouch |
| F | Dash and knock enemies aside |
| Left click or Enter / R | Fire / reload |
| Hold right click | Weapon alternate fire: **Şeşhane** 3× scope, **Kubur** rapid hammer-fan, **Alaybozan** double-barrel shock blast |
| 1–3 / wheel up or down | Select a weapon slot / cycle forward or back |
| E | Interact with the object in focus. Hold for a circular progress prompt. Use on a traveler to ask them to follow. |
| E at a dark wall torch | Hold to relight a torch the gale blew out (repels nearby enemies, awards +5 gold and stokes Kandil Har) |
| Q or right stick press | Order a shot. The gunners choose a clear target and lead moving groups. |
| T or D-pad up | Toggle automatic fire. The crew waits for three enemies together or a giant. |
| Hold Tab or gamepad Select | Track the southern approach. Move the reticle with the mouse or right stick and press Q or right stick to fire at that point. The battle continues. |
| G | Throw a carried powder barrel |
| V or gamepad LB | Unleash **Kandil Parlaması** when Kandil Har reaches 100% |
| E at the gatehouse cauldron | Tip the boiling pitch cauldron through the machicolation grate onto enemies at the gate |
| E at a rope | Grab the rope. W climbs, S slides, Left Shift speeds up movement, E or Space lets go. |
| E at the kandil | W/S adjusts the wick during preparation. Strike three times with left click. E releases the lamp. |
| Esc | Pause or resume |
| Mouse or WASD / arrows | Navigate menus. Click or press Enter to confirm. |
| F1 | Toggle the NPC debug overlay |

## The powder crew and the gunsmith

The two wall guns share a powder crew. One gun fires per order. Allow for the flight of the shot. Enemies can leave the six-metre blast radius before impact. Each traveler admitted before sunrise helps carry powder. The first fifteen add six damage each. Additional carriers give smaller gains. The shortest reload is 16 seconds. A new arrival during a reload also saves five seconds. Travelers who only reach safety at dawn still count toward the ending and can open stalls.

The red strip at the foot of the wall is a blind spot. Each gun checks its firing angle and the path of the shell before committing. A blocked shot costs no powder. The **Nöbet defteri** in the pause menu lists orders, rescue controls and close defence. The market delivers up to eight live powder kegs at a time.

After three standard upgrades, the gunsmith offers **Nakış** for gold. Each engraving adds 20% of base damage. The first three also add penetration, shorten the firing interval and tighten the spread, respectively. Further engravings keep raising damage in both campaign and endless play.

## Giants on the road

Shoot a thrown rock before it lands to break it in midair, staggering Tepegöz and earning bonus gold and Kandil Har. A brass HUD reticle tracks airborne boulders alongside an incoming whistle. Repeated eye hits drop the giant to its knees. At 50% health, Tepegöz enters an enraged phase with a glowing eye, faster stride and throws, a shockwave roar and a reinforcement surge. Allied guards also engage Tepegöz from the courtyard. In *Sonsuz*, two giants approach on nights 8, 11 and every third night thereafter. They arrive at different times and attack opposite sides of the gate, each with its own health bar.

## Swarm archetypes and Kandil Har

The first night introduces **Karakoncolos**. **Demir Tırnak** takes its shape until wounded or near the gate or player. **Kıl Barak** wears sand and glue armour inspired by the Oğuzname. Aim for the head or burn off the coating. **Evren** breathes fire. Its death blast fades over 3.6 metres, threatens the gate most and can set off nearby powder barrels. The watch book distinguishes the folklore motifs from their combat adaptations.

Up to three rescued powder hands walk the courtyard between watches. Dawn gifts include **Seken Kurşun** for ricochets and **Sıcak Fişek** for ammunition on kills. In *Sonsuz*, higher tiers unlock over time. Gate plating starts on night six and additional guard posts open on nights 6, 16 and 26. Every tenth night brings extra siege columns from rotating approaches, up to ten columns on night 100.

Consecutive kills, critical hits, midair rock intercepts and relighting Karayel torches build **Kandil Har** momentum, widening the courtyard kandil's light radius and speeding up weapon reloads while the flame stays lit. At 100% Har, pressing **V** unleashes **Kandil Parlaması**, a golden flame shockwave from the courtyard kandil that relights all wind-snuffed wall torches, sears and pushes back the swarm, illuminates lurking elites through fog and rallies panicking travelers toward the gate.

Above the main iron gate, a **boiling pitch cauldron** sits beside the machicolation grate: tipping it with **E** pours a 10-second blazing pitch pool across the gate threshold that burns and slows attackers and chain-detonates powder kegs. During wall gun volleys, an impact beacon ring marks the shell's landing zone and detonates powder barrels within the blast.

Across the ramparts and courtyard, twelve wind-reactive **Seljuk banners** respond to the active night omen's gusts, an approaching dawn glow warms the eastern horizon during the final 24 seconds of night, and world-space NPC callouts bring merchants, guards and travelers to life.

## Five nights on watch

1. **Main menu** — Choose *Sefer* for the five-night campaign or *Sonsuz* for endless play.
2. **Prepare** — Spend gold in the bazaar on supplies, weapons and guards. Repair the gate and position powder barrels.
3. **Light the kandil** — Choose the wick setting, then strike flint against steel. The third spark lights the lamp and starts the night.
4. **Defend** — Follow the turquoise traveler markers. Open the small wicket for travelers waiting outside and escort them to shelter. If Al Karısı snuffs the lamp, repeat the three strikes at the current setting.
5. **Dawn** — Collect gold, choose a blessing and visit the stalls of rescued vendors. Tepegöz joins the siege on night five. Survive to the fifth dawn to win *Sefer*. Death or destruction of the main gate ends the run. Restart or return to the menu from the result screen.
6. **Epilogue** — After the fifth dawn the camera visits every named traveler's stall: open if you brought them in, covered if the steppe kept them. The ending (*Sessiz avlu*, *Eksik sofra* or *Dolu çarşı*) depends on how many you saved.

Each night comes under an omen that changes its weather, lighting and what every creature can see or hear:

| Night | Omen | Effect |
|---|---|---|
| 1 | Durgun Ay | Full moon, clear sight. |
| 2 | Sis | Fog banks; sight range ×0.55 for guards, travelers and hunters. Follow the lanterns. |
| 3 | Karayel | Gusts blow out wall torches (hold E to relight); gunshots carry less (hearing ×0.6). |
| 4 | Kanlı Ay | The moon turns red, then an eclipse plunges the steppe into darkness as the second swarm arrives and grows emboldened (+25% speed and damage). |
| 5 | Kara Fırtına | Rain and lightning; each strike lights the whole steppe for a moment, thunder follows. |

## 3D rubric

Points are the rubric weights, out of 100. Script names refer to [Assets/_Project/Scripts](Assets/_Project/Scripts).

| Criterion | Points | What the game does | Main scripts |
|---|---:|---|---|
| NPC and enemy behavior | 25 | NavMesh hunters patrol, investigate sounds, chase and attack. Guards hold posts, engage, retreat and repair. Travelers can follow, flee, cower or seek shelter. Perception combines a sight cone, line-of-sight raycasts and hearing; each night's omen scales sight and hearing range. Movement speed drives walk animation. Karakoncolos use a shared flow field. | `GulyabaniBrain`, `GuardBrain`, `TravelerBrain`, `VisionSensor`, `HearingSensor`, `OmenEventChannel`, `NavAgentMotor`, `HordeManager` |
| Player control and camera | 15 | Input System drives a CharacterController with acceleration, buffered jumps and slope handling. The Cinemachine viewpoint sits inside the collision capsule. Landing and recoil move the camera. | `InputReader`, `PlayerMotor`, `PlayerLook`, `PlayerCameraEffects` |
| Core loop and game state | 10 | A central state machine controls menu, preparation, night, dawn and results. Pause freezes play. Restart begins a fresh run. The run closes with an epilogue chosen by the travelers rescued. | `GameStateManager`, `NightDirector`, `GameFlowMenus`, `EpilogueCinematic`, `EndingData` |
| Level and environment | 10 | One ProBuilder level connects the bazaar, courtyard, ramparts and outer approaches. Lanterns mark the stable and graves. A wave of light spreads from the kandil, twelve wind-animated Seljuk banners respond to omen gusts, and a pre-dawn horizon glow rises in the final 24 seconds of night. Five night omens (fog, gale, blood-moon eclipse, storm with lightning) change the lighting and weather. Baked NavMesh links connect ground and walls. | `DayNightLighting`, `IgnitionWave`, `OmenAtmosphereDriver`, `NightOmen`, `OmenDirector`, `LightningFlash`, `OmenSceneSet` |
| 3D physics and interaction | 8 | Layer-filtered raycasts select targets. Players operate the wicket, tip the gatehouse boiling pitch cauldron, relight wall torches the wind blows out and throw Rigidbody barrels that can trigger chain explosions. Collider ownership prevents duplicate blast damage. | `PlayerInteractor`, `WicketGate`, `PitchCauldron`, `PitchPool`, `WallTorch`, `PlayerCarry`, `ExplosiveBarrel`, `Hitbox` |
| UI and HUD | 7 | Events update health, ammunition, weapon slots, dynamic crosshair with reload arc, boss stagger bar and gold. World-space health bars and throttled NPC callouts identify wounded NPCs and living caravanserai dialogue. Focus prompts show how to climb and light the wick. | `HealthBarView`, `AmmoDisplay`, `DynamicCrosshair`, `BossBarView`, `WorldCalloutView`, `CaravanseraiBarks`, `WorldHealthBar`, `FocusPanel` |
| Animation and visual feedback | 8 | Rigged first-person watchman arms use a speed-driven idle/walk/run Animator blend tree and action clips for weapons, climbing and flint strikes. Kandil Flare shockwaves, boiling pitch shader, micro-hitstop, hit sparks, muzzle flashes and bloom accent impacts and firelight. | `ViewmodelArms`, `ArmsRitual`, `KandilFlare`, `CombatHitstop`, `HitEmbers`, `MuzzleFlash` |
| Audio | 5 | Music changes with the watch and boss encounter and swells dynamically during Blood Moon eclipse and Tepegöz enrage. Spatial sound locates creatures and crackling fires. Each omen brings its own weather bed, gusts, thunder and torch sounds. Menu sliders control mixer levels. | `AudioService`, `StateAudioLoops`, `HordeAudio`, `KandilAudio`, `VolumeSlider` |
| Code architecture | 7 | Components share data through ScriptableObjects and communicate through typed events and interfaces. | `WeaponData`, `RunData`, `GameStateEventChannel`, `IInteractable` |
| Build, stability and performance | 5 | Windows build completed. Spawn checks relocate unreachable horde positions. A 300-creature Editor test measured 11.45 ms median and 13.28 ms p95 main-thread time at 1280×720; a regular night with travelers (36 creatures, 900 frames, ProfilerRecorder) averaged 10.25 ms (13.44 ms p95, 16.99 ms p99). | `FlowFieldManager`, `HordeManager`, `PrefabPool` |

The ProfilerRecorder figures are Editor measurements, which include the Editor's own overhead; the standalone build runs without it.

## Architecture

ScriptableObject assets hold weapon stats, movement settings, NPC tuning and night schedules. Scene references and registries supply runtime dependencies without `FindObjectOfType`. For example, combat publishes a damage report and the effects component listens for it. Each MonoBehaviour has its own matching file. Assembly definitions separate core contracts, input, player, combat, navigation, economy, rendering, audio and UI.

## Credits

**Original work** — The caravanserai layout, Blender models for the weapons, kandil monument, flint and firesteel, first-person animation clips, and character and creature sprites were made for Son Kandil. The arm mesh, rig and skin are credited below.

### Art and interface · [CC0](https://creativecommons.org/publicdomain/zero/1.0/)

- Drillimpact — [PSX First Person Arms v1.1.0](https://drillimpact.itch.io/psx-first-person-arms-free)
- Kenney — [Particle Pack](https://kenney.nl/assets/particle-pack) and [Fantasy UI Borders](https://kenney.nl/assets/fantasy-ui-borders)
- Screaming Brain Studios — [Tiny Texture Packs 1, 2 and 3](https://screamingbrainstudios.itch.io/)
- System G6 / Qoma — [Medieval Props](https://opengameart.org/content/medieval-props) and [Medieval Tavern Props](https://opengameart.org/content/medieval-tavern-props)
- Quaternius — [Ultimate Nature Pack](https://quaternius.com/packs/ultimatenature.html)

### Fonts and bundled resources

All three fonts use the [SIL Open Font License 1.1](https://openfontlicense.org/open-font-license-official-text/).

- **Lalezar** by Borna Izadpanah. Copyright 2015 [The Lalezar Project Authors](https://github.com/BornaIz/Lalezar).
- **Pixelify Sans** by Stefie Justprince. Copyright 2021 [The Pixelify Sans Project Authors](https://github.com/eifetx/Pixelify-Sans).
- **Liberation Sans** — Google Corporation (2010) and Red Hat, Inc. (2012). [Copyright and license](Assets/TextMesh%20Pro/Fonts/LiberationSans%20-%20OFL.txt).
- [TextMesh Pro Essential Resources](https://docs.unity3d.com/Packages/com.unity.textmeshpro@3.0/manual/index.html) by Unity Technologies, [Unity package terms](https://unity.com/legal/licenses/unity-companion-license). The bundled EmojiOne sample is by [EmojiOne](https://www.emojione.com/) under the [publisher’s licensing terms](Assets/TextMesh%20Pro/Sprites/EmojiOne%20Attribution.txt).

### Music and sound · Creative Commons Attribution

| Work | Attribution | License | Use and changes |
|---|---|---|---|
| [Pirate Pack Vol 1](https://opengameart.org/content/jc-sounds-pirate-pack-vol-1) | JC Sounds | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) | Gunshots layered for three weapons, sword reversed and sped up for the ramrod, rope pulls filtered and layered. |
| [Real Foley SFX](https://opengameart.org/content/real-foley-sfx-20-recorded-sounds) | Sound effects by DailySounds (dailysounds.org) | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) | Cocking sound shortened and mixed into reloads. |
| [2 High Quality Explosions](https://opengameart.org/content/2-high-quality-explosions) | Sounds (c) by Michel Baradari apollo-music.de · qubodup | [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) | Explosion trimmed and levelled for powder barrels. |
| [Horror Sound Effects Library](https://opengameart.org/content/horror-sound-effects-library) | Little Robot Sound Factory (www.littlerobotsoundfactory.com) | [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) | Seven monster clips trimmed and faded for Gulyabani. A laugh lowered and echoed for Erlik Han, a dark drone and water drips layered into the ambience of chapters II and IV. |
| [Phantom Scream](https://opengameart.org/content/phantom-scream) | VishwaJai | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) | First 3.2 seconds faded out for Al Karısı. |
| [Heated Lands](https://opengameart.org/content/heated-lands-rpg-orchestral-essentials-dungeon-music) | "Heated Lands" Composed by Jonathan Shaw (www.jshaw.co.uk) · InspectorJ | [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) | Night music, file renamed. |
| [Thunder, Very Close, Rain, 01](https://opengameart.org/content/thunder-very-close-rain-01) | "Thunder, Very Close, Rain, 01.wav" by InspectorJ (www.jshaw.co.uk) | [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) | Trimmed, filtered and layered into a close thunder clap. |
| [Thunder / Lightning Ambience](https://opengameart.org/content/thunder-lightning-ambience-field-recording) | Gregor Quendel | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) | Trimmed, filtered and layered into near and far thunder. |
| [Colossal Boss Battle Theme](https://opengameart.org/content/colossal-boss-battle-theme) | Music by Matthew Pablo · [www.matthewpablo.com](https://www.matthewpablo.com/) | [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) | Tepegöz and Erlik Han theme, file renamed. |
| [Shifting Sands of Ma-Kali](https://opengameart.org/content/shifting-sands-of-ma-kali) | Hitctrl | [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) | Fight music of the deep city, file renamed. |
| [Perpetual Tension](https://opengameart.org/content/perpetual-tension) | Zander Noriega | [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) | Fight music of the iron palace, file renamed. |

> Rope sounds (Rope_Pull_01, Rope_Pull_02, Rope_Slide) contain material from "JC Sounds Pirate Pack Vol 1" by JC Sounds (https://opengameart.org/content/jc-sounds-pirate-pack-vol-1), licensed CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Modified: trimmed, filtered and layered.

### Freesound recordings · CC0

These clips were trimmed, filtered, pitch-adjusted and layered for the hand actions and the night call.

- **Flint and wick** — [Flint and Steel](https://freesound.org/people/Tairblenn/sounds/538024/) by Tairblenn, [Flint and steel fire starter](https://freesound.org/people/Christian.Combrinck/sounds/764961/) by Christian.Combrinck, [Match Ignite (No Strike)](https://freesound.org/people/brachern/sounds/398448/) by brachern, [Torch - Ignite flame on soft](https://freesound.org/people/ldezem/sounds/386385/) by ldezem.
- **Rope and climbing** — [Creaky Playground Swing - Rope Friction 1](https://freesound.org/people/Valerie-Vivegnis/sounds/862995/) by Valerie-Vivegnis, [Mooring Rope](https://freesound.org/people/Rmutt/sounds/145721/) by Rmutt, [Rope - leash - slide…](https://freesound.org/people/ValentinPetiteau/sounds/624488/) by ValentinPetiteau, [Male Fight Grunts](https://freesound.org/people/ale-batec/sounds/511023/) by ale-batec.
- **Night call and horde** — [davul.wav](https://freesound.org/people/kroshe/sounds/468506/) by kroshe, [Howl_Echo](https://freesound.org/people/taure/sounds/380156/) by taure, [Distant Ghost Howling](https://freesound.org/people/BrainClaim/sounds/267191/) by BrainClaim, [Horde of Dragonkin or Zombies](https://freesound.org/people/SnowFightStudios/sounds/669845/) by SnowFightStudios.

### Other music and sound · CC0

- Kenney — [Impact Sounds](https://kenney.nl/assets/impact-sounds), [RPG Audio](https://kenney.nl/assets/rpg-audio), [Interface Sounds](https://kenney.nl/assets/interface-sounds), [UI Audio](https://kenney.nl/assets/ui-audio)
- Tozan — [Shalibah](https://opengameart.org/content/shalibah)
- yd — [Desert theme](https://opengameart.org/content/desert-theme)
- antonioraymond71 — [Rise of the Early Dawn](https://opengameart.org/content/rise-of-the-early-dawn)
- RandomMind — [Lament for a Warrior's Soul](https://opengameart.org/content/fantasy-lament-for-a-warriors-soul)
- qubodup and yd — [Dark Shrine Loop](https://opengameart.org/content/dark-shrine-loop)
- Darsycho — [Big scary troll sounds](https://opengameart.org/content/big-scary-troll-sounds)
- HaelDB — [Evil temple ambiance loop](https://opengameart.org/content/evil-temple-ambiance-loop)
- kurt — [Gunshots](https://opengameart.org/content/gunshots)
- bart — [Steam release sounds](https://opengameart.org/content/steam-release-sounds)
- qubodup — [Impact](https://opengameart.org/content/impact), [15 vocal male strain/hurt](https://opengameart.org/content/15-vocal-male-strainhurtpainjump-sounds), [37 hits/punches](https://opengameart.org/content/37-hitspunches)
- rubberduck — [100 CC0 metal and wood SFX](https://opengameart.org/content/100-cc0-metal-and-wood-sfx), [80 CC0 creature SFX #2](https://opengameart.org/content/80-cc0-creture-sfx-2), [80 CC0 RPG SFX](https://opengameart.org/content/80-cc0-rpg-sfx)
- artisticdude — [Goblins Sound Pack](https://opengameart.org/content/goblins-sound-pack), [Swishes](https://opengameart.org/content/swishes-sound-pack)
- trazzz123 — [Deep Monster Roar](https://opengameart.org/content/cc0-deep-monster-roar)
- themightyglider — [Moving Boulder](https://opengameart.org/content/moving-boulder), [Breaking Rock](https://opengameart.org/content/breaking-rock), [Catching fire](https://opengameart.org/content/catching-fire)
- Thimras — [Battle at sea](https://opengameart.org/content/battle-at-sea)
- pyranostudios — [Air whoosh](https://opengameart.org/content/air-whoosh)
- PagDev — [Fireplace Sound loop](https://opengameart.org/content/fireplace-sound-loop)
- AntumDeluge — [Fire Crackling](https://opengameart.org/content/fire-crackling)
- WuxiaScrub — [Rain long thunder](https://opengameart.org/content/rain-long-thunder)
- Ylmir — [Rain (loopable)](https://opengameart.org/content/rain-loopable)
- Kresiek The Furry — [Amb rain loop 2](https://opengameart.org/content/amb-rain-loop-2)
- Tsorthan Grove — [Storm Arwen 2022](https://opengameart.org/content/storm-arwen-2022)
- bart — [Heartbeat sounds](https://opengameart.org/content/heartbeat-sounds)
- IgnasD — [Wind](https://opengameart.org/content/wind)
- Ogrebane — [Dark Ambiences](https://opengameart.org/content/dark-ambiences)
- qubodup — [Zippo click](https://opengameart.org/content/zippo-click-sound)
- Wolfgang_ — [Crickets Ambient Noise](https://opengameart.org/content/crickets-ambient-noise-loopable)
- SketchMan3 — [wind whoosh loop](https://opengameart.org/content/wind-whoosh-loop)
- Eldritch Grim — [Ripping Into Meat](https://opengameart.org/content/ripping-into-meat)
