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

The lesson uses the original game and a separate movie build on Apple Silicon macOS. Preserve the player installation, saves, the previous exports and the original take. Allow several GB for the recording and edits. Install FFmpeg with libx264, ffprobe, Python with NumPy and Pillow, and the macOS voices listed below. Verify them with `say -v '?'`. Run from the checkout with no WASH_ variables set.

The dialogue editor reads existing lines by Yarn ID from the matching local copies of `sharedassets2.assets` in `~/Documents/DragNWash.app/Contents/Resources/Data/` and `~/Documents/DragNWash.app/Contents/Resources/VNRevival/dragons-vnrevival/original-backup/`. The former matches the Russian capture, the latter supplies the game's original English dialogue. Keep both copies private. No game dialogue table is committed. Other builds or branches require their own verified identifiers, option order and timing.

1. With no earlier capture running, run `bash capture-ryan.sh`. Save the printed directory as `take`. The movie app starts recording at PlayGame and mutes the game music. AudioRenderer captures stereo at 48 kHz. Unity advances 1/24 second per frame. Leave the game running through the first save and automatic exit.
2. Run `python3 -B check_ryan_video.py "$take" --capture-only` before removing the disposable profile. It checks the visit sequence, first slot, frame continuity, clock, wash, rinse and conversation signals. Stop if this fails.
3. Run `python3 -B ryan_video.py "$take" --draft`. Compare the branch and take to the recorded input. A focus announcement covers the selected answer only. Verify every available option against the source and visible menu. The driver always chose the first response in this take. An extra Tab, missing Period or changed count must invalidate this edit. Do not silently assume the same selection in a new take.
4. Use `python3 -B ryan_video.py "$take" --preview 612` to review a frame at a time on the edited clock. Use the screenshot preview helper for review copies. The compositor retains the full option list. Reading a row and confirming a row have separate visual states. The right column stays fixed. Guide and commentary occupy separate slots and stay visible between voice clips. Check for rapid replacements, especially when a dialogue interrupts washing.
5. Run `python3 -B ryan_video.py "$take"`, then `python3 -B check_ryan_video.py "$take"`. Both accept `--output DIRECTORY`. Use an empty destination if either MP4 already exists. The encoder refuses to overwrite an existing file. Failure during the second export may leave the first export in place. The take's `dialogue/` folder contains temporary voice, panel, reading pause and mix files. The build determines reading times from each generated voice. Exact offsets can change between speech engine versions or when a pronunciation changes.
6. Listen to the default tracks for Ryan (Daniel), kobold replies (Moira), menu position and guidance (Samantha) and commentary (Karen). Commentary is exclusive to `С диктором.mp4`. Both editions retain the other voices, English captions, eight chapters and a second stereo track with effects only. Compare both invitation signals with the shifted timeline. Test the physical recording and keyboard paths separately from this edited demonstration.

Regression checks cover the 24 spoken lines, the ellipsis, six reply menus and 11 options. Require the last option to finish at least 3.6 seconds before confirmation, with sound for each selection. Verify both MP4s after encoding, including every speaker interval, the subtitle contents, both chapter representations and the first-shift stop. Do not accept guide-only narration as dialogue coverage. Keep generated footage, private game tables, profile data and intermediate mixes out of Git.
