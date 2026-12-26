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

- `talk.window` — A visitor waiting at the window prompts the player to select the window with N and follow R. P repeats the task. E starts the conversation.
- `talk.interrupted` — A character line or hazard can interrupt an invitation. Recheck availability before replaying it. An ordinary action confirmation waits. A consumed offer drops any pending retry. See the queue checks and the [spoken trial](RESTORE.md#checking-conversation-alerts).
- `talk.available` — One rising pair at the moving head and a prompt on a new opportunity. N selects the conversation, R guides, Q confirms, E talks. P reads availability before the rest of the report, including after completion. See README «Разговор с драконом».
- `talk.next` — A new dialogue ID can become available immediately after the current one. The latch tests cover busy speech, repeat suppression, a changed ID and a new opportunity after an unavailable interval. Emitter playback state was observed during a wash. Five ambient reminders preserved one invitation in campaign-HB6YKl6B. Direction and recognition require listening.

## Surface decisions and campaign evidence

- `wash.dirt.covered` — Hold Y with a sponge. Q distinguishes foam over residual dirt. P checks the game objective. Separate-channel tests passed. A campaign run logged 11,473 overlapping samples among 15,533 residual samples in one frame. See README «Губка».
- `rinse.residue` — Hold Y with a sprayer. Q checks impact, P checks progress. The third visit previously stalled at 30 foam samples. Subsequent runs reached completion. Reproducing the exact vertex-free patch after the change remains open. See README «Распылитель».
- `campaign.ordered` — One save, ordered exits and reload checks. Run campaign-3LaDvqnZ saved 13 consecutive visits. The test uses game state to choose inputs. Independent nonvisual operation is untested.
- `campaign.resume` — Copy the protected slot from that run. Run campaign-6VlVCzip confirmed visits 14 and 15, the ending flag and credits, with the source digest unchanged. A replay fails uninterrupted verification.
