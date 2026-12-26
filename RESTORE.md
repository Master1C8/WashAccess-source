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
