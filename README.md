# Screw Drive v0.1.9 (Sprocket, BepInEx 6 IL2CPP)

Makes a tank in Sprocket drive like a screw (auger) vehicle. The game's tracks stay underneath for ground contact and
suspension; the mod takes over the driving, works out what two counter-rotating screws would do on the ground under the
tank, and draws a spinning screw over each side's running gear. Made for the screw-drive Jagdpanther.

An unofficial fan mod, not made by or connected to the makers of Sprocket. It contains no game files.

Same setup as SprocketLAN and the test mod: Sprocket 0.2.55.5 with BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.780.
Works with or without SprocketLAN.

## Install
Download the zip from this repo's Releases page (or build it, see Building below).

1. **Remove the Screw Drive Test mod first** (delete `BepInEx/plugins/ScrewDriveTest`): both take over the same tank.
2. Copy `BepInEx/plugins/ScrewDrive/ScrewDrive.dll` from this package into the same place in the Sprocket folder.
3. Start the game. A box with **Screw Drive v0.1.9** shows at the top left, and the BepInEx log says `Screw Drive v0.1.9 loaded`.

To remove it, delete `BepInEx/plugins/ScrewDrive` (and `BepInEx/ScrewDrive` for its logs and notes).

## Driving
The keys stay clear of the Modern Day mod (Q / E gear shift, G / H smoke, F11 Mod Menu) and the game's own keys (F1-F10 weapon slots, comma / full stop to switch vehicles). Any key setting can list more than one key, separated by commas.
Start a test drive and press **Insert** (or click SCREW DRIVE in the box). A tank whose design name contains "screw" gets it
turned on by itself.

| Key | What the screws do |
|---|---|
| W / S | both screws counter-rotate: forward / back |
| A / D | one screw faster than the other: turn |
| ; / ' (semicolon / quote), or Num4 / Num6 | both screws turn the same way: roll sideways (crab) left / right |
| [ | ground type: Auto, Soft, Firm, Hard |
| \\ (backslash) | handling: Realistic or Simple |
| ] | tracks Cut (screws push alone) or Follow (tracks also get your throttle) |
| End | debug note |
| Insert | screw drive on / off |
| ` (left of 1) | hide / show the status box (or click HIDE) |

**Ground.** Screws are best in soft ground and poor on hard ground:
- **Soft** (snow, mud, sand): full speed (9 m/s, about 20 mph), strong grip, weak sideways roll.
- **Firm** (grass, dirt): about two thirds of the speed, medium grip and roll.
- **Hard** (road, rock): slow (under a third), slides easily, rolls sideways well.

Auto looks at what's under the tank and sorts it by its name (snow, mud, road, rock and so on). If it guesses wrong on a map,
press [ to set the ground yourself. The status box shows what Auto found, which helps tune the word lists.

**Handling.**
- **Realistic** (default): A / D turn and ; / ' slide sideways, and each also does a little of the other, as real screws
  would (RealisticCoupling, 0.3). The ground matters more: sliding sideways is weak in soft ground, turning is weak on hard ground.
- **Simple**: A / D only turn and ; / ' only slide, working fairly well on any ground.

## Staying on its tracks
The mod pushes the tank as if from where the screws touch the ground (not its middle), so speeding up lifts the nose a
little and braking dips it, like a real tank. Rocking is calmed a little while the tracks touch the ground, and past 35
degrees of tilt the screws stop pushing until the tank is back on its tracks (the box says "tipped"). Settings:
PushAtGround, PushHeightOffsetMetres, PitchRollDamping, TipAngleDegrees.

## The screws you see
While screw drive is on, the mod draws a screw over each side's running gear (diameter = 1.25 x the height of the running gear,
length = its length, so they stand out around the wheels), left a right-hand screw and right a left-hand one, spinning with the drive. The running gear (track links, road wheels,
suspension arms and springs) is hidden while screw drive is on, so you see only the screws; the tracks still carry the tank
underneath. If some part still shows, a debug note (End) records how many parts the mod found and hid. If the screws sit wrong,
the [Screws] settings move and size them (or give a fixed diameter and length in metres). The screws are drawing only:
the tracks still carry the tank.

## Status box
Speed (actual / target), sideways speed, turn rate, each screw's spin (+/-%), push and drag (kN), the ground, handling,
track mode. **(limit)** means the push hit its cap; "not touching ground" means no track touches the ground.

## Files it writes (in `BepInEx/ScrewDrive/`)
- `ScrewDrive.log`: what the mod did, with a summary every 5 s while on, plus the screw sizes it worked out.
- `drive_[date_time].csv`: one line every 0.5 s while on (keys, screw spins, ground, target and actual speeds, pushes, drag).
- `notes/[date_time]/`: debug notes.

## Debug notes (End)
Press **End** (or click NOTES). It takes a snapshot right away: the drive's state, ground, screws, settings, the last 60 log
lines and, if this game build allows it, a screenshot. Type what you saw, then **Enter** saves; **Esc** or End cancels.
Stop the tank before typing: the game still reads your keys. To remove the notes tool, set `NotesEnabled = false`.

## Settings (`BepInEx/config/ScrewDrive.cfg`, made on first start)
- **Keys**: every key above (Unity Input System key names).
- **Drive**: top speeds (forward, back, crab), acceleration, turn rate, gains, handling and ground at start, screw spin-up,
  track mode at start, drag compensation and its limits, AutoOnForNames.
- **Ground**: the words that mean Soft and Hard, and for each ground type its thrust (speed and turning), roll (crab) and grip (stops sliding).
- **Screws**: show / hide, hide tracks, size (scales or fixed metres), pitch, drum size, offsets, colour, spin speed cap.
- **Debug**: log interval, status box, notes tool.

## How it works
Harmony patches on `SprocketApplication.Update` and `FixedUpdate`, as in the test mod. While on, the crew driver gets zero
throttle and steer (Cut), the track brakes are released, and every physics step the hull's forward speed, sideways speed
and turn rate are pushed toward what the screws ask for on this ground (pushing through measured drag, up to a limit).
The left screw is right-handed and the right one left-handed: counter-rotation pushes forward, same-way rotation turns and
rolls the tank sideways.

## Building
- `build.ps1` builds on Windows against your own game files (needs the .NET SDK):
  `powershell -ExecutionPolicy Bypass -File build.ps1 -Sprocket "<Sprocket folder>" -Install`
- `tools/build-cloud.sh` is how the included DLL was built without the game: against small reference stubs (`tools/stubs`)
  that copy names and signatures the game is known to have (from SprocketLAN 6.19.2's DLL). If the included DLL won't load,
  `build.ps1` is the fix.
