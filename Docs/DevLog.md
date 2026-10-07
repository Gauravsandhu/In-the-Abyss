# In The Abyss — DevLog

Your notes, in your own words. Each phase adds:
1. **Plan:** before you code, a few lines on what you'll build and how the pieces talk to each other.
2. **Self-check answers:** after you code. Explain them as if teaching a friend.
3. **Playtest notes:** what feels good, what feels bad, what to tweak.

The full roadmap is in the plan Claude wrote. Find all your gaps with a project-wide search for `TODO(you)`.

---

## Phase 0 — Setup and debug tools
**What exists:**
- `Log` adds category-prefixed logging.
- `RunRandom` is a seeded random number generator. Same seed means the same run.
- `DebugOverlay` shows an F1 panel, and any script can `Watch` values on it.
- The `Abyss.Runtime` and `Abyss.Tests.EditMode` assembly definitions.

**Self-check:**
- Why does a roguelike need its own seeded `RunRandom` instead of `UnityEngine.Random`?
  > _your answer_
- What does an Assembly Definition (`.asmdef`) do, and why does the test assembly reference the runtime one?
  > _your answer_

---

## Phase 1 — Player movement
**Unity setup checklist** (you do this in the Editor):
- [ ] **Layers** (Project Settings → Tags and Layers): add `Ground`, `OneWayPlatform`, `Player`.
- [ ] **Input:** open `Assets/InputSystem_Actions` and add a **Dash** action (Button) to the Player map. Bind it to Left Shift and Gamepad Right Shoulder. Click *Save Asset*.
- [ ] **Config:** in `Data/Player/`, right-click → Create → Abyss → Player → Movement Config.
- [ ] **Physics material:** create a Physics Material 2D called `NoFriction` (Friction 0) in `Data/Player/`. Without it you'll stick to walls.
- [ ] **Player GameObject** (on the `Player` layer):
  - [ ] a Sprite Renderer (a square or capsule is fine);
  - [ ] a Capsule Collider 2D using the `NoFriction` material;
  - [ ] a Rigidbody2D: Dynamic, Interpolate = *Interpolate*, Collision Detection = *Continuous*, Constraints → Freeze Rotation Z;
  - [ ] `PlayerInputReader`: drag in Player/Move, Player/Jump and Player/Dash;
  - [ ] `PlayerMovement`: assign the config. Set Ground Layers = Ground + OneWayPlatform, and One Way Platform Layers = OneWayPlatform.
- [ ] **Test room:** Ground blocks on the `Ground` layer, with gaps of different widths and ledges of different heights.
  - [ ] Add a few **one-way platforms**: BoxCollider2D with *Used By Effector* ticked, plus a PlatformEffector2D, on the `OneWayPlatform` layer.
- [ ] **Camera:** add a *Pixel Perfect Camera* to the Main Camera. Set Assets PPU to 16 and Reference Resolution to 480×270, then try 640×360. Treat 1 tile = 1 unit, so `jumpHeight = 3.5` means 3.5 tiles.
- [ ] Save the scene as `Assets/_Project/Scenes/Sandbox_Movement.unity`.

**Suggested TODO order** (each step is playable on its own):
1. `MovementMath.JumpVelocityForHeight`. Turn the tests in the Test Runner green.
2. `HandleRun`. You can walk.
3. Buffer, part 1 (`OnJumpPressed`), then `UpdateTimers`, then `HandleJump`. You can jump.
4. `ApplyGravity`. Jumps stop feeling floaty.
5. `OnJumpReleased`. Short hops.
6. The drop-through branch in `HandleJump`.
7. Dash (bonus).

Watch the F1 overlay while you test. The Coyote and JumpBuffer timers show exactly what your code is doing.

**Plan (write before coding):**
> _your plan_

**Self-check:**
- Why does coyote time need a *timer* and not just a bool?
  > _your answer_
- Why is physics done in `FixedUpdate` but input read in `Update`, or through events?
  > _your answer_
- How does the jump-height formula `v = sqrt(2·g·h)` let a designer think in *tiles* instead of *forces*?
  > _your answer_

**Playtest notes:**
> _your notes_
