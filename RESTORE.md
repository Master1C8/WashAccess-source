# WashAccess source recovery

Use a private checkout on an APFS volume on Apple Silicon macOS. The checkout contains the accessibility layer and its test tools. Supply your own intact Drag’N Wash build 11/4/2026_317a98f0 at `~/Documents/DragNWash.app`. Keep the original and existing profiles separate from generated output. Never redistribute generated app bundles.

1. Install Xcode command line tools, .NET SDK 8 (tested with 8.0.131), uv and Python 3.12. Allow package downloads for NuGet and the voice dependencies.
2. From the checkout root, check `shasum -a 256 "$HOME/Documents/DragNWash.app/Contents/Resources/Data/Managed/Assembly-CSharp.dll"`. Stop unless the digest is `9353ec443750e7a5752ff4033febad49e523be3be22ab24a4195f8c938969248`.
3. Run `uv run --no-project --python 3.12 prepare-voices.py`. Preserve model cards and review third-party licenses before packaging.
4. With no running build or game, run `bash build.sh` and `codesign --verify --deep WashAccess.app`. Start with an absent output bundle on recovery. The build reuses existing copies on subsequent runs.
5. For diagnostics, run `bash build.sh --test`. Only use the test bundle with its disposable profile. Preserve logs by choosing unique log paths. Avoid running multiple build or test scripts simultaneously.

The native plugin, managed assembly and patcher are built locally. Saves, game binaries, speech models, extracted game data, temporary logs, recordings and the separate demo site are excluded from Git.

## Checking conversation alerts

The normal build runs `bash checks/PlayerTalk/check.sh` after signing. Run it separately from the project root to compare an existing player bundle with the current prompt. The check reads the actual managed code for window and wash invitations, both status paths, the dialogue consumption hook and the absence of the test driver. Add `--speak` to play the compiled wash prompt once through the bundled narrator and time its busy and idle states. This does not exercise Unity mixing or measure intelligibility.

To exercise the in-game speech path, use a fresh log after `bash build.sh --test`. This test speaks the invitations and a synthetic interruption through the normal narrator. Other probe speech stays muted. The trial uses an isolated profile and pauses its virtual keyboard during narration.

```bash
mkdir -p .wash-runs
run=$(mktemp -d "$PWD/.wash-runs/talk-XXXXXXXX")
WASH_WALK=1 WASH_TALK=1 WASH_SHIFT=1 WASH_ITEMS=0 \
  .WashAccessTest.app/Contents/MacOS/DragNWash -screen-fullscreen 0 \
  -screen-width 800 -screen-height 500 -logFile "$run/game.log"
python3 -B tests/verify_talk.py "$run/game.log"
python3 -B verify_shift.py "$run/game.log" --index 0
```

For a trial interrupted during rinsing, `python3 -B tests/verify_talk.py PATH_TO_LOG --during-wash-only` checks only the window and the interrupted invitation. It cannot certify end-of-wash speech or a save.

## Reach, routes and acoustic regressions

From the canonical root, run `dotnet run --project tests`. The suite covers reach boundaries, wall openings, a sealed path, profile read/write failures, motion tracking and acoustic calculations. The player check covers the new call paths.

Use `bash campaign.sh --resume PATH_TO_PRIOR_CAMPAIGN_LOG --one-visit` to exercise just the next nonfinal visit on a copy in a fresh test profile. For visit seven, use an isolated log with the last verified save at level index 6. The command verifies the original slot digest before returning. Check the new log with `python3 -B verify_shift.py LOG --campaign --resume --one-visit`. This checks one exit and save, leaving full continuity unverified.

Run `bash tests/audio_profile.sh` separately. It builds an isolated test app, opens the gate, observes source samples, exercises F6 and F7, and launches the app again with only the preferences copied to a second isolated profile. No game saves are copied by the sound test. A listener should still compare Y and R over speech, the reflected layer near walls and rainy weather across a gate transition.

For a trusted previous build in this checkout, `bash tests/audio_profile.sh --reuse RUN_DIRECTORY` checks its source list, test DLL digest and code signature before starting. Use an idle test bundle. Without arguments the script builds fresh.

### Live beacon regression

Start with no running game, build or WASH_ settings. Run these commands from the checkout in Bash. This test uses an isolated profile. It stops at the sponge during Ryan's first visit.

```bash
set -e
mkdir -p .wash-runs
run=$(mktemp -d "$PWD/.wash-runs/beacon-XXXXXXXX")
WASH_BEACON=1 bash bucket.sh "$run/game.log"
python3 -B tests/verify_beacon.py "$run/game.log"
dotnet run --project tests
python3 -B tests/check_live_capture.py
```

The keyboard walk checks all five placement locations, fills and returns the bucket, selects the wetting interaction and dips the sponge. With that selection still active the probe sets the preceding detour label and sends R. It then supplies the two reported level changes and the empty and full boundaries. Verify the R and O lines with directions, since a nearby object or a successful dip can produce a similar message. The temporary light fixture tests the stock component on a shared transform and its removal. It never changes a level asset. Test speech here is logged with synthesis muted.

The normal Russian and English build checks inspect the shipped assemblies for live selection, scene interaction types, scan and speech dispatch paths. Review the first-shift Manual recording with `python3 -B live_ryan.py TAKE --mode guided --check-only`. The check flags inconsistent water reports between confirmed dips and refills, including the two known failures in the original Manual take. Keep recordings and timing-specific masks separate when making a new take.

### Focused sprayer return diagnostic

Set `PREVIOUS_LOG` to the path of a verified isolated campaign log at index 6. Run this in Bash from the checkout root with the test app idle. It measures pickup and return with virtual keys and a fixed clock. The setup walk uses internal coordinates to reproduce the previous return position.

```bash
set -e
mkdir -p .wash-runs
run=$(mktemp -d "$PWD/.wash-runs/rack-XXXXXXXX")
source_visit=$(python3 -B tests/continuation.py "$PREVIOUS_LOG" "$run")
[[ "${source_visit##* }" == 6 ]]
bash build.sh --test
WASH_WALK=1 WASH_CAMPAIGN=1 WASH_ONE_VISIT=1 WASH_RACK=1 WASH_FIXED_FRAMES=1 \
  WASH_REPLAY_PROFILE="${source_visit% *}" WASH_RESUME_VISIT=6 \
  .WashAccessTest.app/Contents/MacOS/DragNWash -screen-fullscreen 0 \
  -screen-width 640 -screen-height 400 -logFile "$run/game.log"
shasum -a 256 -c "$run/source.sha256"
grep -F '[rack]' "$run/game.log"
```

Check that the tool was equipped, the driver reached the test position and the tool returned to the rack. This diagnostic does not count as a completed wash or a saved visit.

## Checking the four keys through Ryan's first visit

From the canonical root with the game and builds idle, run `bash tests/ryan.sh` without other WASH_ environment variables. The script creates an isolated profile and a unique log under `.wash-runs/`. It builds and signs the test app, records both assembly digests, and runs the keyboard scenario using a fixed 60 Hz game clock. It does not import a slot, seed a level, assign wash progress or skip a visitor. F1 through F4 use the regular dispatcher. Only the diagnostic sends menu confirmations, dialogue advancement and answers. Desktop pointer input is excluded from this keyboard replay.

The test-only patch returns from `NextLevel` immediately after the original `Flags.Save` call for this diagnostic. This preserves the end flags and the next save index while stopping before another visitor can spawn. The normal build check rejects the test callback and driver. Run `python3 -B tests/verify_ryan.py PATH_TO_GAME_LOG` while the matching disposable slot is available to check the exact visit sequence and save again. The three invitations use the native narrator. The verifier requires one busy-to-idle interval per invitation and rejects duplicate prompts. Other speech is logged with synthesis muted. Human listening, physical Fn keys and mouse takeover require a separate manual check.

## Recording the first-shift tutorial

Build the English player with `bash build.sh --english`. This uses the owner's existing game and the matching stock files in its `Contents/Resources/VNRevival/dragons-vnrevival/original-backup` directory. It checks the original gameplay assembly digest, copies the original levels, shared assets and managed libraries into generated paths and signs `WashAccess English.app`. No original game files belong in Git. The English player uses its own `org.washaccess.english` profile. The English prompts cover the first-shift demonstration route. Other commands and visits can still have Russian prompts.

For a fresh recording use Python 3, Pillow, NumPy, FFmpeg with libx264, ffprobe and the system Arial fonts on macOS. Leave the existing game, profiles, previous takes and deliveries intact.

1. Run `bash capture-ryan.sh --assisted` and `bash capture-ryan.sh --guided`. Keep the two printed directories as `assisted` and `guided`. Each mode has its own generated app and a fresh disposable profile. Avoid overlapping builds and never rebuild a running bundle. Capture the same story and dialogue path twice. Do not splice a manual example into an F4 pass to stand in for either mode. The recorder issues keyboard events from the opening menus, records from PlayGame through the first save and stops before another visitor can spawn. Music is muted before AudioRenderer starts. The recorder writes consecutive 24 Hz frames and stereo PCM at 48 kHz.
2. Run `bash tests/english_voice.sh "$assisted/game.log"` for the full F1 announcement. A one-sample AVSpeech buffer can end an intermediate chunk. Wait for the delegate to finish the utterance. Listen to the beginning, middle and final X and Z commands. The manual recording omits F1 entirely.
3. For each recording set `mode` to `assisted` or `guided` and `take` to the matching directory. Run `python3 -B live_ryan.py "$take" --mode "$mode" --check-only`. Preserve the profiles for verification. Check the first save, six menus, every focused reply, Tab cycling and Enter confirmations. [The control checks](COVERAGE.md#paired-tutorials) distinguish a spoken suggestion from a keypress or assistance start. The scripts inspect live state to time the keyboard actions.
4. Optionally prepare complete two-minute sections with `python3 -B live_ryan.py "$take" --prepare` during recording. Let it finish before running the final renderer. To preview one frame use `python3 -B live_ryan.py "$take" --preview SECONDS` and prepare the review copy with the workstation screenshot helper. The compositor keeps six illustrative views and the keyboard column. The answer list comes from the real focus readings for that menu. It does not read a separate dialogue script.
5. Run `python3 -B live_ryan.py "$take" --mode "$mode"`. The recorded mode determines the numbered output path, title, chapters and control panel. If the destination exists, choose a fresh file with `--output PATH`. Sections are reusable only after checking source frames, rendered panels, timing, encoder recipe and the section digest. No reading holds, repeated frames, recap, narration track or imported effects are added. The only audio input is the game capture. If necessary, both stereo channels receive the same constant attenuation for AAC headroom. No dynamic remix is applied. Optional English subtitles use actual line timing with approximate sentence splits for long prompts.
6. Repeat delivery checks with `python3 -B live_ryan.py "$take" --verify` and the same output path. Verify frame count, size, audio sample count, stereo, chapters, subtitle language, decoding and waveform error relative to Unity. Set the MP4 movie timescale to 1000. An excessive timescale previously made two chapters start at zero. Check every chapter title and both boundaries against the millisecond metadata. Run `python3 -B tests/check_live_capture.py` for a collapsed chapter with an unchanged chapter count and `python3 -B tests/verify_live_panels.py "$take" "$output"` for the rendered panel comparison, with `output` set to the delivered MP4. Listen to the default encoded track for the invitation, footsteps, breathing nearby, each reply position, sponge, water and rinse. Verify the final save and the absence of another visit.

7. Run `python3 -B tests/verify_tutorial_pair.py "$assisted" "$guided"`. Supply `--assisted-mp4` and `--guided-mp4` if you changed the output paths. Verify independent profiles, original game assemblies, dialogue, answers, modes, titles and chapters. Use `python3 -B tests/prompt_coverage.py --compare "$assisted/game.log" "$guided/game.log"` to compare the recorded English prompts with the current source formatter.

The older `--english` option reproduces the mixed foreleg demonstration. Its manual scan and automatic pass measure soap coverage on two limbs. It has its own checks. The previous two edited editions use `ryan_video.py` and reconstructed voices. They are historical experiments and cannot establish live gameplay fidelity. Do not use that workflow for new lessons.

## Discord copies under 100 MB

With both verified English lessons in `Видео/Первая смена с Райаном/`, run `bash compress-discord.sh` on macOS with FFmpeg and ffprobe. The script creates a `Discord` subfolder and preserves the source files. It encodes H.264 in two passes at 1080p for the assisted lesson and 900p for the longer manual lesson. The bitrate calculation reserves room for 128 kb/s stereo AAC, captions, chapters and container overhead. Each file must fit below 100,000,000 bytes. Files are added independently and the script refuses to overwrite an existing destination.

Verify both copies before sharing. The check compares timing, frame count, chapters and English subtitles, then decodes all audio and video. Inspect a sample of the F1 text and a choice menu, and listen to the radar and dialogue in the compressed files.

```bash
folder="Видео/Первая смена с Райаном"
for name in '01 — Assisted — F1 to F4.mp4' '02 — Manual — F2 and F3.mp4'; do
    python3 -B tests/verify_discord.py "$folder/$name" "$folder/Discord/$name" || exit 1
done
```

## Censored Discord copies

Use the two exact full-size English recordings and their matching Discord copies identified in [STATUS.md](STATUS.md#discord-versions). The edit is tied to the captured camera movements. The renderer checks all four input hashes across the two runs. A fresh recording or an encode with a different hash requires review before reuse.

Run these commands from the checkout with Python 3.9+, NumPy, FFmpeg with libx264 and ffprobe. No game session is involved.

```bash
set -e
folder="Видео/Первая смена с Райаном/Discord"
for mode in assisted manual; do
    if [ "$mode" = assisted ]; then
        name='01 — Assisted — F1 to F4'
    else
        name='02 — Manual — F2 and F3'
    fi
    python3 -B censor_ryan.py "$mode"
    python3 -B tests/verify_censored.py "$mode" "$folder/Censored/$name — Censored.mp4"
done
```

Each run encodes the original picture and copies the Discord audio, captions and chapters. The renderer runs `tests/verify_discord.py` before linking the file in `Discord/Censored`. This checks the decimal size limit, timing, navigation, subtitles and full decode. Existing files are protected. Outputs are independent, so a failed second run leaves the first one available. The separate mask test verifies the AAC payload and measures the interior of every scheduled block in the decoded video.

The files `tests/ryan_*_masks.txt` use inclusive, zero-based frame numbers at 24 fps. Coordinates are relative to a single 320×180 reference view. Each row specifies an interval, two half-extents and frame-specific center points. The renderer interpolates the center, clips to the game view and projects the same opaque region into all six windows. For a new edit, check the quick turns, stationary holds and edges during both scrubbing and rinsing. Include the first and last masked frames and nearby clear frames. Check the reply text and key panel separately. The numeric test checks placement against the schedule. It cannot find an omitted shot or determine whether the schedule covers all sensitive content.
