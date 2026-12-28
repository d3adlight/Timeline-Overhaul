![Timeline Overhaul](logo/banner.png)

# Timeline Overhaul

A faster, friendlier version of [Timeline](https://github.com/notnotnotswipez/Timeline) by **notnotnotswipez**, the BONELAB mod that records you and plays you back as actors in a scene. Made with Quest 3 in mind.

![A drawing of the menu](docs/menu.png)

*A drawing of the menu, not a screenshot.*

## What is different

**Recording**
- No more freeze of about 4 seconds when a take starts on Quest without microphone permission. Takes now start in 4 to 45 ms.
- A record button you can choose: a stick click, both sticks, X, Y, A or B, as a hold, a double tap or a press. The same button stops a take or cancels the countdown. It starts as "hold the left stick".
- Actors of earlier takes load one by one during the countdown.

**Playback**
- Much less work per frame, so scenes can have more actors.
- Actors outside the view can be skipped (on by default on Quest).
- Saved scenes load and start without a long freeze.
- Recorded guns show a muzzle flash for every shot, not only the first ones.

**Gore (off until you turn it on)**
- Actors can be shot, stabbed and hit, by you and by each other. They bleed, keep their wounds and fall as ragdolls that stagger, hold the wound and try to stay up.
- A body falls the same way every time the scene is played, so actors recorded later still aim at the right spot. Falls are saved with the scene.
- Turn it on under Timeline > Gore. There you can also change the amount of blood and the health of the actors, or switch off single parts.

**Menu**
- A new black and green BoneMenu with Record, Play, Pause and Stop on the first page.
- Saved scenes are a list, with a question before one replaces takes you have not saved.

**Fixes**
- "Remove Last Take" no longer leaves the actor behind when a take started with a prop in hand.
- Saving during a take keeps its voice.
- The save name survives a level change.
- Stopping during the countdown really cancels the take.

## Install

1. You need [MelonLoader](https://melonwiki.xyz) and [BoneLib](https://github.com/yowchap/BoneLib).
2. Download `TimelineOverhaul.dll` from the releases page.
3. Put it in the `Mods` folder of the game. If there is a `Timeline.dll` in there (the original mod, or an older copy of this one), remove it first. They cannot run together. The same goes for `TimelineGore.dll`, which is built in now.

It is made for and tested on Quest 3. The PC version has not been tested.

Want your voice in takes? Allow the microphone for BONELAB in the headset settings.

## Build

You need the .NET 8 SDK and the game's Il2Cpp assemblies, which MelonLoader makes.

```
dotnet build Timeline/Timeline.csproj -c Release -p:MelonDir=<MelonLoader net8 folder> -p:Il2CppDir=<Il2CppAssemblies folder> -p:ModsDir=<Mods folder with BoneLib.dll>
```

The pictures of the menu are drawn by `tools/menuart` (Windows only):

```
dotnet run --project tools/menuart -c Release -- Timeline/Resources/menu
```

The pictures of the blood come from `tools/goreart`.

## Credits

Timeline was made by [notnotnotswipez](https://github.com/notnotnotswipez/Timeline) and is used here under the MIT license, see `LICENSE.txt`. This is an unofficial version, so please do not send its bugs to the original author.
