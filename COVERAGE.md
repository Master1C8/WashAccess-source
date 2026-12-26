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

## Four primary keys

The [quick start](README.md#четыре-основные-клавиши) describes the public controls. The [Ryan test](RESTORE.md#checking-the-four-keys-through-ryans-first-visit) exercises the game and a separate save. See [status](STATUS.md#four-primary-keys) for build identities and results.

- **F1** starts with F2, F3 and F4 before describing the active context. Verify the greeting, warning, floor, dialogue and answer selection separately. F1 through F3 share a speech priority that waits for dialogue. A new query replaces a queued one.
- **F2** reports menu focus, line, choice or world state. On the floor it uses the live visitor, direction, tool and evaluation. At the window check for Ryan and the conversation prompt. After dipping, check both water readings and progress.
- **F3** and **F4** call the same recommendation function. A tap targets one step. A held key can chain steps until release. A changed target, an unavailable interaction or a manual decision stops execution. Test cancellation during the walk, release before reaching a rack and release during a scrub. The original controller consumes motion, hand and tool input. The game owns all progress and saves.
- **Conversation** has one notification owner, `CheckTalk`. When another interaction becomes available, F4 stops working on the surface. The player can request F3, then F4 to approach. Pressing F4 over a response must keep focus on that response without submitting it.
- **Limits** include physical keyboard and mouse checks, listening, stale-target transitions and non-Ryan layouts. Other visitors use local radar guidance for surface work. Special tasks can return manual instructions. The diagnostic does not play any part of a later visit.

## Selected objects and live speech

- N, Shift + N, task shortcuts and F4 retain the selected interaction component. The dragon's head is a separate positional target tied to the current visitor. Direct beacon announcements after a detour and O queries read the selection again. A new selection invalidates queued reports about the old one.
- Dynamic speech resolves at dispatch and on retry. English speech also checks the text before playing the synthesized samples and discards pending audio on a scene reset. A change after playback starts does not rewrite an utterance already being heard. Z is an explicit repeat.
- The [beacon regression](RESTORE.md#live-beacon-regression) separates an actual dip from controlled test values. Check 50% to 30%, 20% to 11%, empty and full. A passing test needs a directional announcement at the new level without another N press.
- For a listening test, follow a detour back to the bucket, check with O, then use Shift + T. Change the selection during a higher-priority utterance. Listen for the new target only. Test the jukebox before and after toggling music and the gate before and after admitting Ryan. A compiled type check cannot establish that every interaction was played.

## Paired tutorials

Require two complete runs per lesson. Check the input stream and actual assistance starts separately. Both recordings keep the original game speed and speech. Match the starting scenario, choices, outcomes and save boundary. Allow different completion times.

- **Assisted** uses F1, F2, F3, short and held F4. Require assistance on the approach, gate, tools, wetting, scrub, rinse and conversation. The player advances dialogue and confirms answers. Reject any manual steering or manual work during this run.
- **Manual** uses F2 and F3 as its only function keys. Check landmark cycling, beacon, movement, aim, interaction, radar and Enter for both scrubbing and rinsing. Reject any other function key even in a chord. Reject an assistance event even without a logged key. An F4 suggestion in speech is valid.
- Test both guards with `python3 -B tests/check_live_capture.py`. Deliberately supply an extra F4, Shift + F7, an assistant start without F4, a missing rinse and a manual stroke in the assisted run. The old mixed recording cannot satisfy either half of the pair. The recorder has access to positions, targets, task and progress. Independent play by ear and physical keyboard testing are separate checks.

## Historical first-shift comparison

- With empty hands F1 includes the arrow keys, C, O and Enter. With a sponge during the first visit it includes Left Shift + Y. Confirm that the full list ends with X and Z before a queued visitor prompt starts. Check the in-game speech output as well as the queued text.
- Compare the near front leg with the opposite leg. The manual scan follows the nearest front limb while Y stays down. Release Y to return to general scanning. Test stationary and moving targets, crouching, E to rewet, Y + O for direction and Enter with actual aim movement. Reject F4 or an active assistance controller during the manual segment.
- Match both legs to the same initial mask and limb assignments across the whole comparison. Record the number of already soaped points before the automatic segment. Use a sustained increase on the opposite leg while F4 is held to locate its chapter. Foam can touch neighbouring points. Verify the subsequent rinse and first save independently.
- `python3 -B tests/check_live_capture.py` exercises the evidence checks with synthetic events. `python3 -B tests/prompt_coverage.py --compare "$take/game.log"` compares captured utterances with the source formatter. It substitutes constants and logging for the game runtime. Neither exercise demonstrates how the game sounds. Decode the delivery and compare its panels with `python3 -B tests/verify_live_panels.py "$take"`.
- English speech uses a Unity AudioSource for both the player and the recorder. The supported route uses the original English game assets. Test voice availability, F7, real hardware keys, controller takeover, direction recognition and headphone playback separately. Other visits and unexercised prompts are outside the recording's evidence.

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

## Reach, routing and room audio

- `wash.reach` — Hold Y with the sponge. The radar checks first contact with the dragon and the strict two-metre reach from the offset ray origin. An unobstructed in-range sample wins over a better-aligned remote sample. Y+O reads the region and correction. Q confirms actual contact and P confirms progress. The spray preview and actual water impacts remain distinct.
- `route.obstacle` — R follows a landmark. R+O queries the next leg. A capsule sweep and floor samples guard short detours. F checks obstacles and M switches to the direct bearing. A failed search suppresses the guided R ping. The grid is local, with a 7.2 m half-width. It does not plan climbs or certify the whole scene.
- `route.rack` — Approaching the sprayer, the aisle is sufficient to target a non-hand interaction within 3 m. Use Q to confirm and E to pick up or return. The rack3 trial confirmed equip, detour and return. The previous run seven6 confirmed wash completion and the dialogue before the return problem.
- `settings.audio` — F6 selects detail, F7 cycles ambience. The next start reads both from the WashAccess profile. A failed write keeps the live setting and reports the failure. Out-of-range data resets both values in memory.
- `audio.chest` — Slow chest elevation drives inhale and exhale while washing. If chest motion is weak, a looping animation supplies the phase. Walking or a missing loop uses the character rhythm. The test records motion blend, normalized clip time and phase separately from source output.
- `audio.room` — A quiet delayed copy of breathing follows a nearby wall. Rain at the gate is filtered and attenuated while the gate is closed. F7 also mutes these effects. Beacon and speech channels bypass them. See STATUS.md for run-specific limits.
