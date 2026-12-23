# Changelog
## 0.1.9 (2026-12-21)
- Fix: 0.1.8 broke rebuilding the tank (no driving after going back to the editor, crash on the way to the main menu).
  It replaced each belt's renderer object with an empty one, which the game later refused to rebuild. That's gone.
- Track links: instead, the game's instanced belt renderer simply skips drawing your own tank's belts while screw drive
  is on. Nothing of the game's is replaced, and other tanks' tracks are untouched.
## 0.1.8 (2026-12-21)
- Hide the status box with ` (the key left of 1) or its HIDE button; the same key shows it again. Screw drive keeps
  working while it's hidden, and the choice is remembered.
- Track links: the belt's drawer is swapped for the game's own empty one while screw drive is on (0.1.7 looked for one
  object per link, but this belt draws its links in one go). The original comes back when screw drive turns off.
## 0.1.7 (2026-12-21)
- Hides the track links too (found through the game's belt renderer, one object per link), so only the screws show.
  Links the game rebuilds while driving are picked up and hidden within a second.
## 0.1.6 (2026-12-21)
- Hides the whole running gear while screw drive is on, so only the screws show: track links (and the low-detail belt),
  road wheels, suspension arms, springs and axles. Found through the game's own track parts; the tracks still carry the tank.
  Kept hidden if the game switches them back on. Turning screw drive off shows them again.
## 0.1.5 (2026-12-21)
- Fix: the screws no longer tip the tank onto its nose. The push now acts as if from where the screws touch the ground
  (before it acted at the hull's middle while the tracks dragged at the ground, which rolled the tank forward).
- Pitch and roll are calmed a little while on the ground, and past 35 degrees of tilt the screws stop pushing.
- Screws are drawn bigger (1.25 x the running gear's height, thicker blade, bigger drum) so they show around the wheels
  instead of hiding inside them. An old config with the old sizes is moved over by itself.
## 0.1.4 (2026-12-20)
- Slide keys moved off comma / full stop (the game uses them to switch vehicles) to semicolon / quote, with numpad 4 / 6 also working.
  Key settings can now list more than one key. A config with Q / E or comma / full stop is moved over by itself.
## 0.1.3 (2026-12-20)
- Keys moved off the ones the Modern Day mod and the game use: crab Q / E -> comma / full stop, ground G -> [,
  handling H -> backslash, notes F4 -> End. Old config values are moved over by themselves. The status box shows the new keys.
## 0.1.2 (2026-12-20)
- On / off key moved from F11 (Mod Menu and SprocketLAN use it) to Insert. A config that still says F11 is moved over by itself.
## 0.1.1 (2026-12-20)
- Q / E now slide the tank sideways instead of turning it like A / D. In Realistic handling, a turn and a slide each mix in a
  little of the other (new setting RealisticCoupling, 0.3); Simple keeps them apart.
- Soft ground rolls sideways a bit better (SoftRoll 0.25 -> 0.4). An existing ScrewDrive.cfg keeps its old value.
## 0.1.0 (2026-12-20)
- First version of the screw drive mod, built on the Screw Drive Test mod (v0.2.1).
- Two screws: W / S both forward or back, A / D one faster than the other, Q / E both the same way (crab, rolls the tank sideways).
- Realistic handling (turning and sliding come together, as with real screws) or Simple (H switches).
- Ground types: Soft (snow, mud, sand) is best, Firm in between, Hard (road, rock) is slow and slippery. Auto reads what's under the tank; G cycles Auto / Soft / Firm / Hard.
- Spinning screws drawn over the running gear, sized from the tank's wheels; track links hidden while on.
- Status box with version, debug notes (F4), drive log CSV, F11 on / off, ] track Cut / Follow, as in the test mod.
