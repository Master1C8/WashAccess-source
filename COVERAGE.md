# Nonvisual play coverage

Drag’N Wash 11/4/2026_317a98f0 • Apple Silicon macOS • keyboard • Russian guidance

This register tracks audit repairs from source baseline 5e2edcc. Historical per-visit results remain in STATUS.md. Input simulation, software checks and human listening are separate.

| ID | Context and decision | Cue and input | Confirmation and recovery | Implementation | Guide | Evidence |
|---|---|---|---|---|---|---|
| speech.dry | Sponge runs out while aiming at a bucket | Dry alert, Z | Wet with E, check T | World, SpeechQueue | Губка | Priority test only |
| speech.edge | Approaching edge during speech | Edge warning | Stop moving, repeat via V | Climb, SpeechQueue | Подъём | Queue test only |
| speech.stop | Stop and repeat | X, Z | Clears pending speech, recalls last started message | WashAccess | Controls | Queue test only |
| speech.choice | Change focus during a line | Tab or Shift+Tab | Latest choice after line, leave to discard | WashAccess, SpeechQueue | Разговор с драконом | Queue test only |

See STATUS.md for artifact identity and limits. Independent operation, intelligibility and actual speaker recognition remain unverified for all rows.

## Held scans

- `scan.bucket.aim` — Hold R, aim under the tap, press Q, then E. World.cs dispatch and placement observed. Check T and return to the tap when empty. See README «Ведро».
- `scan.stool.aim`, `scan.food.aim`, `scan.bandage.aim`, `scan.debris.aim`, `scan.boot.aim`, `scan.crate.aim` — Same early Q branch before scanning. Runtime checks for these variants remain open.

## Recovery

- `radar.readback` — Invalidate the old target and stop the surface tone on a failed read. Retry with bounded backoff. A healthy frame after a dialogue refreshes the map silently. Injected failure and recovery passed. Physical GPU failure unrun.
- `speech.retry` — Keep the original role and retry a rejected line. X cancels pending retries. Injected first failure followed by native busy and idle passed. Missing native library and listener comprehension unrun.

## Conversation

- `talk.available` — One rising pair at the moving head and a prompt on a new opportunity. N selects the conversation, R guides, Q confirms, E talks. P queries again without a new alert. See README «Разговор с драконом».
- `talk.next` — A new dialogue ID can become available immediately after the current one. The latch tests cover busy speech, repeat suppression, a changed ID and a new opportunity after an unavailable interval. Check the emitter during the campaign and direction with a listener.
