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
