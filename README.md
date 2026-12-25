# Two Hearts, One Lie — Karuko & Ruka

A first-person 3D social-stealth game made in Unity. Karuko and Ruka can't stand each other. Over six days you secretly set up surprises that will bring them together, all without either girl catching you in the act.

![Two Hearts, One Lie](images/cover.jpg)

> **Version 1.4.** A personal fun project, made for the joy of it.

## How it plays

- **Six days, one secret:** each day has a list of sneaky tasks around the house, and on Day 5 at school. You hold **E** to finish each step while the girls go about their day.
- **Don't get caught:** both girls patrol, stop, turn their heads and listen for footsteps. Their vision follows their head, not their body, and it's slower to notice you while their hands are busy.
- **Suspicion meters:** being seen raises each girl's suspicion. Karuko is quicker to suspect you, and suspicion slowly fades when you stay out of sight. Hide in places like wardrobes to escape her gaze.
- **Alibis:** when suspicion hits 85%, you get a timed question and have to talk your way out, once per girl per day.
- **Notebook map (Tab):** a top-down plan showing your position, your next target, and where each girl was last seen. Old sightings fade, and time keeps running while it's open.
- **Day 6 finale:** a surprise at a cake café, where you blindfold both girls, followed by a final round of questions.
- **Story Mode:** opens with a prologue cutscene and lets you choose a difficulty.
- **Special Mode:** a winter night with Karuko or Ruka, told in four scenes through the player's eyes (and the girl you didn't pick gets a little jealous).

## Technical highlights

- **Scenes built by code:** an editor tool (`HouseSceneBuilder`) generates every scene: the house, classroom, café, prologue, Special Mode and ending.
- **Expressive characters:** a face rig blends expressions, blinks, eye gaze and lip-sync, plus a body pose library and emote bubbles.
- **Voice pipeline:** an editor tool records every line of dialogue through VOICEVOX's local server, with a separate acting style for each emotion.
- **Event-driven core:** a single `GameManager` owns the game state, and other systems read it or listen for its events.
- **Polished UI:** an animated menu, pause, settings and credits.

## Code

- [`Scripts/`](Scripts): gameplay, with folders for AI, Audio, Café, Character, Core, Player, Special, Story, Tasks, UI and World.
- [`Editor/`](Editor): the scene builder and the voice recorder.

Code comments are written in Malay. The 3D models, textures, audio and voices aren't included in this repository.

## Tech

- Unity 2022.3.62f3
- C#
- Blender
- VOICEVOX

## Credits

- **Director, story, characters and game design:** Hasif
- **Made with AI:** built with the help of Claude (Anthropic) for code, 3D models, animation, drawings, music, sound effects and Japanese lines
- **Voices:** VOICEVOX (九州そら as Karuko, 四国めたん as Ruka)
- **Fonts:** Nunito and Yeseva One (SIL Open Font License 1.1), DejaVu Sans

**Muhammad Hasif Fikri**: [Portfolio](https://umiasanagi.github.io/hasif-portfolio/)
