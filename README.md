# Son Kandil

Batuhan Tunç

**CSE 4213 Game Programming · Final project · 3D track · Unity 6.3 LTS (6000.3.11f1)**

The last *kandil* (oil lamp) of an Anatolian caravanserai must not go out. The game tells one story in two parts:

1. **Nöbet, the watch.** Keep the lamp burning for five nights. Travelers follow its light across the steppe and creatures from folklore hunt them on the road. Escort them in, defend the gate and rebuild the bazaar with the people you save.
2. **Yolculuk, the journey.** The inn holds, but on the sixth morning the sun does not rise. The watchman takes the last kandil down from its post and walks into the underworld to bring the morning back.

Winning the watch leads straight into the journey. Both parts can also be started from the main menu, and *Sonsuz* continues the watch without end. The two share the same instruments on screen, the same arms and the same lamp.

## Yolculuk, the journey

![Ulu Kayın at sunrise, its branches full of lamps](docs/images/journey-5-dawn.jpg)

On the sixth morning the sun does not rise: Erlik Han has stolen it. The watchman takes the last kandil in his left hand, walks down into the underworld and carries the morning back up, through five chapters.

| Chapter | Place | Ends with |
|---|---|---|
| I · Kül Bozkırı | Ash steppe, a ruined shrine, the sinkhole | Evren, the serpent that turns the sky |
| II · Derin Şehir | Underground market, flooded cistern, air shaft, temple | The temple's guard falls |
| III · Ergenekon | Snow valley, frozen lake, three cold forges, the iron gate | Tepegöz |
| IV · Erlik'in Sarayı | Burning lake, iron yard, forge, cells, throne hall | Erlik Han, then the run out of the burning palace |
| V · Şafak | The dead steppe of chapter I, waking up | The kandil is set down and the sun rises |

The lamp is light, resource and weapon. Its flame shrinks over time and grows with the embers creatures leave behind. A burst of flame tears dark curtains and burns through armour. In Ergenekon it relights the forges that melt a way through the mountain. A badly hurt creature reels with a glowing outline: finish it with the yatağan to recover health.

When Erlik falls, the black sun cracks and pours into the kandil. From then on the flame no longer shrinks, a burst costs nothing and every creature the light touches burns. The palace burns away behind the watchman while the freed souls light the road out. In the last chapter the same light wakes the land: ash turns into meadow around him, dead trees blossom, springs fill and lost travellers get their names back.

| Input | In the journey |
|---|---|
| WASD / mouse | Move / look |
| Left Shift | Dash, hold to run |
| Space | Jump (clear Erlik's fire rings) |
| Left click or Enter | Fire |
| 1–5 or wheel | Kubur, Alaybozan, Zemberek, Humbara, Yada Taşı, once found |
| Right click | Burst of flame from the kandil |
| F | Yatağan |
| E | Set the kandil down at the end of the journey |
| Esc | Pause |

Hearths are checkpoints. Finishing a chapter saves the journey, and the menu then offers *Yolculuğa devam* and *Baştan başla*. After each of the first three chapters the ancestors offer three gifts: take one, or two if every hidden place was found. *Yol* opens the chapter map, where any chapter can be walked on its own without touching a saved journey. Falling again and again at one place softens the blows there.

| | |
|---|---|
| ![The watchman on the ash steppe](docs/images/journey-1-steppe.jpg) | ![The flooded cistern of the deep city](docs/images/journey-2-city.jpg) |
| ![A relit forge in the snow of Ergenekon](docs/images/journey-3-ergenekon.jpg) | ![The stolen sun pours into the kandil](docs/images/journey-4-palace.jpg) |

### How the last two chapters work

- **The burning palace.** One number, the world Z of the line, is shared with every shader. Rock, furniture and lava clip themselves beyond it and glow just before it. The line moves at 3.4 to 10.5 m/s depending on how far ahead the player is, so it is always heard and can always be outrun.
- **The waking land.** The lamp paints a 264 × 860 map of the steppe. Ground, plants, springs and lost travellers all read the same map.
- **The meadow.** Plants are crossed drawings baked into a few dozen large meshes when the chapter opens. The vertex shader unfolds each one when its place wakes.
- **Ulu Kayın.** The world tree is a single model in which every vertex knows when it is born and where it slides out from. Growing it means raising one number from 0 to 1.
- **The morning.** The sky blends from a painting of the night to one of the dawn, horizon first, while the moon hands its light over to the sun.

## Run

- **Unity** — Open the project root in Unity Hub with **6000.3.11f1**. Open `Assets/_Project/Scenes/Kervansaray.unity`, press **Play** and choose *Nöbet* or *Yolculuk*.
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

Track: **3D**. Points are the rubric weights, out of 100. Script names refer to [Assets/_Project/Scripts](Assets/_Project/Scripts).

| Criterion | Points | What the game does | Main scripts |
|---|---:|---|---|
| NPC and enemy AI | 25 | Every NPC below runs its own state machine on a NavMesh agent. **Journey creatures** (eight kinds): patrol, search, chase, attack, flinch, reel. **Gulyabani**: patrol, stalk, investigate, chase, attack, flee. **Guards**: post, engage, retreat, repair. **Travelers**: approach, follow, flee, cower, seek shelter. Perception combines a view cone, a line-of-sight raycast and hearing, and whoever notices the player calls the others nearby. Attack tokens keep crowds fair. Tepegöz, Erlik Han and the serpent Evren choose moves by distance and health phase. The wolf Bozkurt leads the way and bites. The swarm at the gate follows a shared flow field. | `Fiend`, `FiendPatrolState`, `FiendChaseState`, `VisionSensor`, `HearingSensor`, `GulyabaniBrain`, `GuardBrain`, `TravelerBrain`, `LordMind`, `SerpentLord`, `WolfGuide`, `HordeManager` |
| Player control and camera | 15 | The Input System drives a CharacterController with acceleration, buffered jumps, coyote time, slopes and a dash. The Cinemachine viewpoint sits inside the collision capsule, so it cannot pass through walls. Landing, recoil and explosions move the camera. | `InputReader`, `PlayerMotor`, `PlayerLook`, `PlayerDash`, `PlayerCameraEffects` |
| Core loop and game state | 10 | One central state machine per part: menu, preparation, night, dawn, win and lose for the watch; card, play, pause, fall, report and epilogue for the journey. Pause, restart, checkpoints, a saved journey and a chapter map. | `GameStateManager`, `NightDirector`, `GameFlowMenus`, `EpilogueCinematic`, `JourneyDirector`, `JourneyCarryOver` |
| Level and environment | 10 | The caravanserai is built with ProBuilder: bazaar, courtyard, ramparts and outer approaches. The journey adds five carved levels with distinct regions. Hearths, lanterns and the kandil lead the way, and each level has its own baked NavMesh. Five night omens change light and weather, the palace burns away behind the player and the steppe comes back to life around him. | `DayNightLighting`, `OmenDirector`, `LevelAssembler`, `HallMood`, `Devouring`, `LivingLand` |
| 3D physics and interaction | 8 | Pickups, keys and sliding doors, a wicket gate, forges that melt a gate, thrown Rigidbody powder barrels with chain explosions, a pitch cauldron, climbing ropes and hazards. Triggers, layers and layer-filtered raycasts decide what can be hit. | `Pickup`, `SlidingDoor`, `Forge`, `PlayerInteractor`, `WicketGate`, `ExplosiveBarrel`, `PitchCauldron`, `HurtZone`, `FallGuard` |
| UI and HUD | 7 | The watchman's face, health, ammunition, lamp, gold and boss bars follow events. World-space health bars, interaction prompts and NPC callouts. Menus work with the mouse and the keyboard. | `WatchmanFace`, `HealthBarView`, `AmmoDisplay`, `KandilHarView`, `JourneyHud`, `LordBar`, `WorldHealthBar`, `WorldCalloutView` |
| Animation and visual feedback | 8 | Rigged first-person arms with a speed-driven idle, walk and run blend tree plus action clips for weapons, climbing and flint strikes. Guards use a velocity-driven blend tree. Creatures are sprites whose poses telegraph every blow. Hit sparks, muzzle flashes, camera shake, hit-stop and restrained post-processing. | `ViewmodelArms`, `JourneyArms`, `GuardSpriteView`, `FiendView`, `CombatHitstop`, `WorldTree` |
| Audio | 5 | Music follows calm, fight, chase and morning. Creatures, fires, springs and the burning palace are spatial sources. Volume sliders for master, music and effects. | `AudioService`, `StateAudioLoops`, `HordeAudio`, `JourneyMusic`, `VolumeSlider` |
| Code architecture | 7 | Small components, data in ScriptableObjects, typed event channels and interfaces between systems, separate assemblies, one feature per branch. | `FiendData`, `WeaponData`, `RunData`, `GameStateEventChannel`, `IState`, `IInteractable` |
| Build, stability and performance | 5 | The Windows build runs all six scenes. Frame time was measured in a development build with the Unity Profiler attached, at 1920×1080 on a GTX 1660 Ti: 8.0 ms on average during a night of battle (13.3 ms p99) and 6.2 to 6.4 ms in the five chapters (8.5 ms p99 or better). | `PrefabPool`, `FlowFieldManager`, `HordeManager` |

Each figure covers 8 to 14 seconds of continuous play with the camera turning, vertical sync off. A few single frames reached about 50 ms.

## Architecture

ScriptableObject assets hold weapon stats, movement settings, NPC tuning and night schedules. Scene references and registries supply runtime dependencies without `FindObjectOfType`. For example, combat publishes a damage report and the effects component listens for it. Each MonoBehaviour has its own matching file. Assembly definitions separate core contracts, input, player, combat, navigation, economy, rendering, audio and UI.

## Credits

**Made for this project** — The levels, 3D models of the weapons, lamps, props and the world tree, shaders, first-person animation clips, and the 2D drawings of characters, creatures, items and story pages were produced for Son Kandil. The arm mesh, rig and base skin are credited below.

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
| [Pirate Pack Vol 1](https://opengameart.org/content/jc-sounds-pirate-pack-vol-1) | JC Sounds | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) | Gunshots layered for three weapons, sword reversed and sped up for the ramrod, rope pulls filtered and layered. In the journey, glass clinks in the cracking sun, sand steps in burning creatures, sand steps and a handled map in growing grass, deck creaks in the burning palace. |
| [Real Foley SFX](https://opengameart.org/content/real-foley-sfx-20-recorded-sounds) | Sound effects by DailySounds (dailysounds.org) | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) | Cocking sound shortened and mixed into reloads. A page flip layered into growing grass. |
| [2 High Quality Explosions](https://opengameart.org/content/2-high-quality-explosions) | Sounds (c) by Michel Baradari apollo-music.de · qubodup | [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) | Explosion trimmed and levelled for powder barrels and layered into two voices of Evren. |
| [Horror Sound Effects Library](https://opengameart.org/content/horror-sound-effects-library) | Little Robot Sound Factory (www.littlerobotsoundfactory.com) | [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) | Seven monster clips trimmed and faded for Gulyabani. A laugh lowered and echoed for Erlik Han, a dark drone and water drips layered into the ambience of chapters II and IV, bone cracks layered into the tearing sound of creatures, a gate creak layered into the burning palace. |
| [Phantom Scream](https://opengameart.org/content/phantom-scream) | VishwaJai | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) | First 3.2 seconds faded out for Al Karısı. |
| [Heated Lands](https://opengameart.org/content/heated-lands-rpg-orchestral-essentials-dungeon-music) | "Heated Lands" Composed by Jonathan Shaw (www.jshaw.co.uk) · InspectorJ | [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) | Night music, file renamed. |
| [Thunder, Very Close, Rain, 01](https://opengameart.org/content/thunder-very-close-rain-01) | "Thunder, Very Close, Rain, 01.wav" by InspectorJ (www.jshaw.co.uk) | [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) | Trimmed, filtered and layered into a close thunder clap. |
| [Thunder / Lightning Ambience](https://opengameart.org/content/thunder-lightning-ambience-field-recording) | Gregor Quendel | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) | Trimmed, filtered and layered into near and far thunder and into the cracking sun. |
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
- rubberduck — [100 CC0 metal and wood SFX](https://opengameart.org/content/100-cc0-metal-and-wood-sfx), [80 CC0 creature SFX](https://opengameart.org/content/80-cc0-creature-sfx), [80 CC0 creature SFX #2](https://opengameart.org/content/80-cc0-creture-sfx-2), [80 CC0 RPG SFX](https://opengameart.org/content/80-cc0-rpg-sfx)
- artisticdude — [Goblins Sound Pack](https://opengameart.org/content/goblins-sound-pack), [Swishes](https://opengameart.org/content/swishes-sound-pack)
- CaveboyTup — [Wolf Monster Sound](https://opengameart.org/content/wolf-monster-sound)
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
