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
