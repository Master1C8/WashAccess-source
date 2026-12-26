# WashAccess: состояние на 26 декабря 2026 года

Платформа: macOS на Apple Silicon. Версия игры: `11/4/2026_317a98f0`.
Запуск, [выбор маяка](README.md#как-выбрать-маяк), клавиши, прохождение
и сборка описаны в [README](README.md).

## Paired English tutorials with Ryan — 27 December 2026

The two numbered MP4 files in `Видео/Первая смена с Райаном/` cover awakening through the first save. [Recording instructions](RESTORE.md#recording-the-first-shift-tutorial) and [control checks](COVERAGE.md#paired-tutorials) apply to future lessons. Both runs use isolated saves, scripted keyboard input, original game assets and live stereo speech and effects. Music is muted. These drivers use internal game state for targeting and timing. They do not establish independent blind play.

| Recording | F1 | F2 | F3 | F4 | Assisted steps | Frames at 24 fps | Speech starts |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 01 — Assisted — F1 to F4.mp4 | 1 | 2 | 11 | 10 | 36 | 16,644 | 165 |
| 02 — Manual — F2 and F3.mp4 | 0 | 2 | 15 | 0 | 0 | 28,613 | 243 |

- In 01 the first held F4 starts at 03:53.250. The first automatic scrub starts at 03:58.042 and the rinse at 08:15.583. The completion invitation comes at 09:35.417.
- In 02 the radar chapter starts at 04:22.958. Y stays down from 04:33.667 through the Y + O correction at 04:36.417. The bucket chapter starts at 10:08.333 and the rinse at 16:21.583. The completion invitation comes at 17:33.125. The spoken F3 suggestion includes an optional F4 command. It is never pressed.
- Both visits reached 100% clean and zero foam. All 21 story lines, six answer groups, 11 options and 15 focus readings agree. Each run contains its own cold-water reactions and timed reminders. New events superseded 12 short status or guidance messages in 01 and two in 02. Full prompt text remains available in the captions. Ryan lines, answer readings and invitations passed timing checks. Movement during two cold-water descriptions in 02 was checked separately from dialogue advancement.
- Both runs stopped at the first save with level index 1. The identical save digest is `a18b4ac173a8593cefb73fdc0c4e5931052a249995fe6fe8b024c7a2642011bc`. Both use gameplay assembly `dd2f42e9a7fa37a441e8fa60243a2961b1df2d0f0ed0df805543f45fea5bdb61`. Recorder assemblies for 01 and 02 are `b1e68ea3e13836e16c2ecd0d8407ff62f3ec508c5014f93ce3a0196af09da473` and `5d573cb8a25c3f703947da36ca7f18d144ed51bd4025d2520fc2886bb770219f`. The rebuilt English player assembly is `076d2d14b698bc9eb0ff4a1265996bb83356f0b3750758ab9e26233fb61aa8be`.
- The first manual attempt released Y during the hint and repeated it. The first assisted attempt failed after filling the bucket because a projected six-metre waypoint lay inside an obstruction. The revised local search accepts reachable points to either side with forward progress. Tests cover an open side aisle and a sealed wall. The accepted assisted take resumed scrubbing after a refill from a different position. The grid test simulates a blocked projection. The exact earlier position was not replayed. The two rejected recordings remain separate.
- Both player builds passed signature checks. All 104 unit checks passed. The English formatter reproduced 176 distinct spoken phrases. Physical controls, headphone direction and later shifts remain outside this test.

Delivery checks decoded both complete MP4s, compared stereo to the game mix, verified all chapter labels and times, and checked timed lower panels numerically. Listening samples included the invitation, movement, both reply positions, radar, water and rinsing. At 17:09 and 17:17 in 02, both reaction descriptions finish while Y and spray controls resume. The distinct cold-water lines finish before Period. The visual spot checks used two 1280×720 quality-80 WebP previews of the same layouts from the rejected takes. Original PNG SHA-256 values were `e7b6daa23216d2d3d97cc1c11b0cef7869197018f7b11d65af0bc719baa8cd68` and `f85d22d7127642ba5bd0e2f57469a573e5a96d643c147cdfc7ed894521e1dd07`. These samples do not establish a frame-by-frame human review of the final recordings.

| File | SHA-256 | Chapters | Panels / sampled frames | Peak stereo | Relative squared error |
| --- | --- | ---: | ---: | ---: | ---: |
| 01 | `5fecc5897c941cae52fa7d212e054691a6badfbb112c03e9fdea93f5946de164` | 13 | 224 / 451 | 0.816 | 0.000767 |
| 02 | `3d0316bb34b12241d7786f926d4aa872e1ec1ff95ca54db6fa3d490a23020c4a` | 14 | 370 / 746 | 0.821 | 0.000684 |

### Discord versions

Both [compressed copies](RESTORE.md#discord-copies-under-100-mb) passed full decoding. All frames, chapter boundaries and English caption text and timing matched the full-size files above. Stereo AAC is 128 kb/s at 48 kHz. Listening checks covered reply positions, scrubbing, the radar direction and cold-water reactions. The F1 list and reply panel were legible in the sampled previews. No Discord upload was performed.

| File | Bytes | Resolution | SHA-256 |
| --- | ---: | --- | --- |
| 01 | 96,484,186 | 1920×1080 | `f68aa2eaba7eb799d2c5f103e8c86d477bfa440b78db8d52b88c9785245cc495` |
| 02 | 96,887,518 | 1600×900 | `8bba80b2c2d4d55eabe7c42878a21fc2f0a0ab9a1d2878278251d71558fe2b6a` |

Preview inputs were uncropped 1280×720 WebP copies at quality 80. Source PNG SHA-256 values were `254a77f2d90e497a097a99b08672515a821e2b1f9e9e09dcd4e8f68994b585f5` at 00:26 in 01 and `9f3e0aa207edb6a364df5a3478c8868bd86ae515d08cbbaf435bd48bfd2cff7f` at 01:25 in 02.

## Historical mixed English demonstration

`Видео/Первая смена с Райаном/WashAccess — Live English.mp4` compares two legs within one shift.

On Apple Silicon macOS the recorder used English gameplay assembly `dd2f42e9a7fa37a441e8fa60243a2961b1df2d0f0ed0df805543f45fea5bdb61` and WashAccess `66af31b0ae25bc157332aea64958ece4d4bc43e52e90f3f8d0febfae09b11564`. The player build `87e50fef980c7b9474db5cf4228be26ef093536e60052cbf31395114d23a27bb` excludes the virtual keyboard and recording hooks. A subsequent menu-only formatter correction covers the brightness range before PlayGame. All 101 distinct recorded phrases matched the updated formatter. Other routes may still produce Russian prompts. Hardware controls, headphone localization, independent blind play and later shifts remain untested here.

The game ran on a disposable profile with stock English assets. The movie starts at PlayGame. AudioRenderer captured the Unity stereo mix with music muted. Both English builds send synthesized speech to a Unity AudioSource. Contacts come from the two original ground raycasts. Breathing follows the snout and chest motion. Long speech now ends on the synthesizer delegate callback. The first single-sample chunk boundary cut off the original F1 at about 18 seconds. The final F1 measured 69.33 seconds.

The recorder submitted ordinary keyboard events. There were 208 speech starts including 31 Ryan cues (one punctuation-only pause), six answer menus with 11 options, four return readings and three invitations. The driver never entered another visit. The slot at the first save had level index 1 and the first completion flag. Its SHA-256 was `a18b4ac173a8593cefb73fdc0c4e5931052a249995fe6fe8b024c7a2642011bc`.

- **04:47.833–05:52.750** — Manual scrub with the first-visit foreleg radar. Left Shift + Y locked the left front leg. Y + O, keyboard steering, crouch, movement, Enter and a manual refill with E occurred without F4. The left leg went from zero to 7,234 of 7,234 mapped points soaped. The other leg picked up 34 of 7,472 points.
- **06:22.083** — Held F4 started the automatic pass. The main burst on the right front leg ran from 07:00.625 to 07:11.958. The count reached 6,421 of 7,472. This measures sampled foam on the limb before the mid-wash conversation, not a complete per-leg rinse or a human playtest.
- **10:48.417** — Sprayer pickup began the rinse chapter. The game credited the wash at 13:09.792. The exit and save closed the take with 21,736 frames and 43,471,872 stereo samples. The visual comparison, labels and optional subtitles are explanatory overlays. The footage and sound run on the captured timeline.

Delivery SHA-256 `cf328e1ead39f76a429fad0dc88c9210543a7a27b976d812d01752755ab94a92`. Full decoding passed at 2560×1440, 24 fps, 48 kHz stereo. Decoded audio peaked at 0.819 with relative squared error 0.000898 against the attenuated Unity signal. All 15 chapter boundaries and labels matched. The panel check compared 582 sampled frames covering 288 panels, with maximum mean absolute luma error 1.92 or lower. This is a numeric comparison. Listening checks sampled F1, both answer positions, movement, the invitation, radar, scrubbing and rinse. One guidance prompt interrupted by dialogue and two short bucket messages superseded by later cues remain as captured. Captions retain the prompt text.

## Historical edited first-shift videos

The local editions in `Видео/Первая смена с Райаном/` share the same 3×2 grid, instructions and character voices. The original view stays at the top centre. The two blind-spot views and the audio-only tile remain excluded. The earlier 3×3 movies are separate. Scripted inputs, reconstructed speech and reading pauses illustrate the interface. They do not measure live speech latency or independent blind play.

The first six-view edit omitted dialogue. The renderer consumed guidance and commentary cues alone, and the focus log contained only one answer per menu. Counting the word “Guide” in the embedded captions did not detect this. The revised editor matches the recorded branch to the owner's original English game text and the installed Russian strings by Yarn ID. It checks each focused answer against the menu size and Enter event. It reads every alternative in order and separately confirms the selected answer. The recorded player chose the first row each time.

The 2560×1440 edit gives the keys a permanent column. The guide and the commentary have independent reading areas. A menu keeps the question and every response visible, with a yellow reading marker followed by a mint confirmation. Inputs, sound, panel changes, chapters and captions follow the same pauses. The player build and the original 24 fps capture were left intact.

Capture `.movie-ryan-IoAOMu2O` on macOS used movie DLL `7119723aed7f14d388c734054ae963d13139b886c6e908869e22d28cdb57e6a5`. The capture contains 12,105 consecutive frames and 24,209,408 stereo sample pairs. The invitation at the window occurred at 10.792 s. The two positional alerts occurred at 199.042 s and 432.917 s. The helper refilled the bucket, resumed after four cold-water reactions, reached the outro, opened the exit and stopped at the first save. The isolated slot SHA-256 matches the first-visit test below. The next visitor never started. Steam was offline. Unity logged thread finalization warnings after closing the recording.

The revised exports run 716.167 seconds (17,188 frames at 24 fps). Both passed decoding, chapter and subtitle checks. Both have 24 Ryan lines, a voiced pause marking his ellipsis, 11 numbered response options in six menus and six spoken confirmations. The guided mix contains 86 spoken intervals. The commentary mix adds 18. Minimum measured correlation of each decoded speech interval with the isolated mix contribution was 0.9996. Both positional signals remain audible in the stereo data at 289.917 s and 573.917 s. Both editions carry identical video and effects-only streams. The two responses beginning with “Mhm” use a pronunciation override. Their second mix kept the approved picture timing and the resulting longer gaps. A fresh render can trim about one second of silence.

Decoded panel luminance matched all 141 scheduled panel states plus the closing card across the full video. This checks the authored transitions, not subjective reading comfort. The shortest guide and commentary replacement intervals outside dialogue were 6.0 s and 7.575 s. The option list remains visible through confirmation. Tests with a wrong menu size and wrong recorded focus both failed at the expected option guard. Audio spot checks included Ryan, both response voices, the explanation and confirmation. No full human listening pass or interactive player chapter test was performed.

Two uncropped 2560×1440 frames were reviewed as 1280×720 WebP quality-80 previews. Original PNG SHA-256 values were `c452a22cb3822702da740576f5617e4b0fbbd56da937a2b52be908fe818c37fc` for the three-reply layout proof and `c73fffef7eec973e56024f5cb8e01809c5eb5c72a14dcad7018acd65c93f0ee8` for the final guide at 223 s.

See [recording and verification](RESTORE.md#recording-the-first-shift-tutorial).

### Prior edit without dialogue

Both earlier exports passed full video and audio decoding on macOS 27.3 with FFmpeg 9.1. Each has 12,393 frames at 24 fps, 1920×1080, lasting 516.375 s. The video streams and effects-only tracks match across editions. The two rising cues were detected in all four decoded stereo streams. The shortest of the 23 marked instruction-to-action intervals is 1.38 s. The first mux exposed eight chapters through the Nero atom but only one QuickTime chapter sample. A 24,000 Hz movie time base fixed the overflow. Verification now requires eight samples spanning the entire film in addition to the chapter names and start times.

The invitation and spray commentary were spot-checked by ear. The grid and recap were reviewed as 1280×720 quality-80 WebP previews of uncropped 1920×1080 frames. The source PNG hashes were `b1325e0901f929db0c4ee63aa7fc6db5cf9deb9ef43bf8836f30a5ff64f87f67` for the grid proof and `6eb37d7609a61cb178b9d6e4cea28505c9f12947fc6fb51b2a625f487265a695` for the final card. Full listening and interactive chapter selection in QuickTime remain untested.

See [recording and verification](RESTORE.md#recording-the-first-shift-tutorial).

## Four primary keys

See the [player guide](README.md#четыре-основные-клавиши), [coverage](COVERAGE.md#four-primary-keys) and [first-visit test](RESTORE.md#checking-the-four-keys-through-ryans-first-visit). This change starts at 62326cd. Testing stops at the save immediately following Ryan's first visit. Older campaign results below do not describe F4 coverage.

The first complete run, `ryan-svHoCdzW`, reached the game's DONE evaluation at 0.80197 clean and 0.19305 foam. The first slot had levelIndex 1 and level_1_complete true. The test DLL was `d614a43c8e248e773ca0a5155838c8b1381411604b6e1314d53c86d22e6fc1a2`. The game sent duplicate invitations during F4 assistance. Both the stop handler and CheckTalk requested the same line. Only CheckTalk now sends the prompt. The stricter verifier rejects the earlier log for duplicate prompts.

The first attempt to check native invitations, `ryan-H5ICnzs7`, lost menu selection before the greeting. The diagnostic waited indefinitely for a selected control and was stopped before entering gameplay. The four keys work without selection. F2 now suggests Tab to restore focus. The test obtains focus through the existing keyboard menu driver.

In `ryan-34ziUZ6u` the native narrator reported one start and one idle transition for each invitation at the window, during the wash and at completion. The durations were 7.89, 4.27 and 4.27 seconds. Both head cues started. The game reached DONE at 0.80461 clean and 0.16137 foam. The save and ordered transitions passed. The diagnostic reported a false wrong-visit failure on the last LateUpdate after saving. Unity still reported Exited but the game had advanced the saved index to 1. The guard now accepts that pair and rejects index 1 in a live visit. The earlier log retains its failure.

The final run `ryan-b3B7w5Tz` passed `bash tests/ryan.sh` on a fresh profile. The virtual keyboard checked the menu guard, manual takeover, choice protection and release of a held F4. The assistant collected and wet the sponge, cleaned, returned it, collected the sprayer and rinsed. The game reached DONE at 0.80035 clean and 0.18605 foam. The test confirmed exactly one narrator interval for each invitation and both positional signals. Ryan's outro, exit gate, Exited, the completion flag and the save at index 1 all occurred before the diagnostic stopped. There was no next visitor. The first-slot bytes matched across all three complete visits. Save SHA-256 `a18b4ac173a8593cefb73fdc0c4e5931052a249995fe6fe8b024c7a2642011bc`. Test DLL SHA-256 `bc3b54e60bfc83d904ab439495d9bd7eb10ad5e39c69ff2f0432b0b7333c3c80`. The game ran offline with a fixed 60 Hz simulation step. The diagnostic advanced lines and answered through separate keys. Only the invitations used native speech.

The normal build passed strict code signature verification and the compiled checks for F1–F4, movement, posture, look, interaction handlers, conversation hooks and absence of the diagnostic driver and stop callback. Player DLL SHA-256 `30ae35a81072201b8fc88d90568246d8d3299ab242b32017c923e3af8fa6553f`. All 99 deterministic checks passed. The original managed DLL retained its reference hash and no player profile was created. Runtime evidence comes from the isolated diagnostic app. Manual testing with a physical keyboard, macOS Fn settings, a mouse, live narration over game audio and independent play by a blind player remains open.

## Current audit checkpoint

See [repair history](#audit-repair-log), [coverage](COVERAGE.md) and [build recovery](RESTORE.md). The baseline notes below describe older results. The longest checked uninterrupted run saved 13 visits. A protected copy of its slot subsequently reached credits. Keep those two results separate.

Run `bash campaign.sh` from the project root. It prints the unique run directory. Check its `campaign.log` with `python3 -B verify_shift.py PATH_TO_LOG --campaign`. For a continuation use `bash campaign.sh --resume PATH_TO_PREVIOUS_LOG`. Its verification requires both `--campaign` and `--resume`. The historical root campaign.log is preserved.

## Reach and audio repair checkpoint

The changes start from c90691e on macOS arm64. The local checks cover reach and interaction distance, a different first collider, wall openings, a sealed path, all 12 combinations of F6 and F7, failed writes, chest motion, idle phase, extra path delay and gate attenuation.

The old radar gave a finite score penalty to hidden and distant samples. It could accept another collider at a similar depth. The new probe compares the first collider and hit distance with the active dragon and the tool origin. Distant visible samples rank after reachable ones. The local path search checks support and clearance in addition to the existing room waypoints. It cannot certify arbitrary obstacles, stairs, jumping or paths across the moving dragon.

In repairs-iTLdWtJ2, seven1 mistook the tray lip for a wall on the way to the window. The updated sweep allows a supported rise of up to 35 cm. In seven2 the driver reached the sponge but kept its old perimeter route despite a Y approach to the head. It timed out at 61.05% clean. The test now takes temporary Y waypoints for high stains. The wash thresholds and campaign time limits are unchanged. The isolated sound-only trial now allows 240 seconds after acoustics-Gv8H2whM stopped while the dragon was walking at 105 seconds.

In acoustics-tTCVsuZy both gate states and a delayed reflection were observed. F6 and F7 were restored as 1 and 1 but the original single-pivot chest tracker did not engage. The follow-up uses an off-axis point, a breathing shape where available and the animation clock during weak movement. Layer processing is limited to the mod. The rain filter acts on the added weather source. The wall effect models one delayed reflection of breathing. It is not a full-room simulation.

In seven4 the driver followed five Y waypoints and reached the rinse phase at 82.18% clean. It then stopped near the sprayer at a position within the normal three-metre selection range. The planner had required a physical approach to within 1.22 m of the rack. It now returns the final bearing for nearby non-hand interactions. Hand contact checks remain in force. The isolated run used the same test save lineage as the earlier 76.44% stall.

The signed test assembly `1a48e7df2045d41ec79e23f175e86b3a246abbf8dceb33f6a30b4657507d17bb` passed acoustics-bHX8qQhq. The measured Dragon-idle phase and normalized time were both 0.2189 for a 3.967 s loop. Chest motion weight stayed at zero on this rig. The animation loop supplied the timing. Source peaks for breath, chest and reflection were 0.06553, 0.02331 and 0.02205. The largest measured delay was 171 samples at 24 kHz. Both gate flags and F7 mute were observed. A second process loaded the copied preferences with detail 1 and ambience 1 after the initial 0 and 2. Four negative controls were rejected for missing reflection, missing gate transition, a mismatched phase and an incorrect settings transition. The rain filter model is unit tested. Listening, actual rainy weather, device output, other rigs and independent blind play remain unverified.

In seven5 the Unity clock advanced 0.0027 s over 5.01 s at arrival. This run ended before target selection. The next trial used a 640 × 400 window with the same build and isolated input slot. The regression suite passed 87 assertions.

In seven6 the game accepted the wash at 80.04% clean and 13.73% foam. The driver picked up the sprayer, rinsed and completed the conversation. It failed while returning the sprayer. Although the rack was 6.77 m away, the usable aisle was less than four metres away. The local path horizon now accounts for the usable radius and the vertical offset before choosing waypoints. The seven7 launch stalled before arrival with 0.0027 s of game progress over 5 s. The diagnostic seven8 run uses Unity batch mode with Metal and the same signed test assembly `a067b09769075db8ba73bbd4154067cc24b42428b66b1aa9d2dd1d177e4e5442`.

In rack3 the signed test DLL `62672020637ab2448ae4c552669381970aca4760355a7f1d9e54d6baa859d4fd` equipped the sprayer, walked to (-2.99, 2.12, 1.80), announced the detour, followed the landmark and returned to empty hands. This was a 640 × 400 test with a fixed 60 Hz step. The source slot digest was unchanged. The exit and save after that precise post-dialogue return still need a complete visit on the final revision.

The player DLL SHA-256 is `f4b726e4fae35061e372d0cb41175fe73ede09dc02c5105071db3d0e87a5d467`. Strict code signature and compiled hook checks passed. The build did not create a player profile. The original game's managed assembly and the source test save retained their checksums.

The batch-mode trial timed out at 52.48% clean. Its model bounds and initial sampled geometry differed from the windowed runs, including some below-floor samples. The cause is unknown. In seven9 and seven10 the clock stalled before interaction, including with direct graphics threading.

The separate rack diagnostic uses a fixed simulation step and an isolated copy of the same visit. It exercises keyboard pickup, carrying and return before washing. It cannot certify the post-dialogue state or exit. In rack1 the camera still read the stalled unscaled clock. The test now uses the same fixed step for camera input. In rack2 the yaw error dropped from 169 to 19 degrees, but the position-only watchdog ended the run before the walk. The harness now credits bounded heading improvements while stationary and retains the overall timeout.

## Conversation alert verification

The earlier local player DLL `ae55ee8dcd4f2e165968610cf7e5b697d4e9f6982670fcc9e46758ead06ef030` lacked the wash invitation. A muted probe log could not establish player delivery. The [player check](RESTORE.md#checking-conversation-alerts) rejected the intermediate DLL `d05e11eda113b3e57810d57d68c3cf6226c8dbe5307ad4ac4f14d1396a86dd54` with the old prompt. The specific build and scene heard by the player remain unknown.

The window announcement and wash invitation take priority over aim hints. Dialogue and safety warnings may interrupt them. Once speech is free the current offer is checked again. Consumption clears pending retries. P reports an invitation before wash details. A still-unread offer gets one reminder upon completion. The queue and state tests include delayed delivery, interruptions, completion with the same dialogue ID and repeated completion updates.

The normal player build passed the strict signature and compiled-hook checks. Player DLL SHA-256 `27428abb3152fe171205bc1ec11be929fcaf2a85fa32a654aece1cfb7f5e861d`. The original managed assembly and the isolated test build were unchanged. The player profile was absent before and after the build. All 48 deterministic checks passed. The additional reminder when a dialogue ID stays unchanged across completion is covered by the state tests.

In `talk-fjDldFRT`, the test DLL `a55325ce73b6176b0578c0d9185fafdb74cf240cae073e2bfaba7b5d62ec1f3e` recorded one window invitation. During the wash the narrator was interrupted after 0.51 s. The emitter restarted, speech resumed and returned to idle after 4.28 s while the offer was still available. This test build preceded the additional same-ID reminder at completion. The process exited during rinse at 80.2% clean and 25.3% foam. The full verifier rejected the missing completion event. No end-of-wash speech, save, speaker output or listener comprehension is claimed for this run.

The separate campaign `campaign-v261XWpr` at 6b1e532 recorded six saves before the seventh wash stalled at 76.44% clean. The remaining samples were concentrated around the head. The campaign audit is paused.

## Сравнительное видео 3×3

`WashAccess - Real Time.mp4` (106,1 с) — запись `.movie-KLbcwy` на
скорости 1×, без монтажных остановок и растягивания звука. Паузы между
действиями задаёт виртуальная клавиатура только в тестовом режиме записи.
Английская речь добавлена по меткам сценария. От окончания семи ключевых
подсказок до нажатий прошло от 0,90 до 2,12 с. Проверены полное декодирование,
две стереодорожки и покрытие 7234/7234. Сборка и проверка:
`python3 compare-vision.py .movie-KLbcwy --leg`,
`python3 check-leg-audio.py .movie-KLbcwy`.
`WashAccess - Real Time Game Audio.mp4` — тот же дубль без диктора.

`WashAccess - Front Leg Stereo.mp4` (118,75 с) — новый дубль `.movie-atxRCQ`,
два смачивания губки, 7234/7234 отслеживаемых точек под пеной.
`python3 compare-vision.py .movie-atxRCQ --leg` создаёт текущую версию
с английским диктором и второй дорожкой без диктора. Движение и звук
замедлены вдвое с сохранением высоты тона. `WashAccess - Game Audio.mp4`
содержит только вторую дорожку. `python3 check-leg-audio.py .movie-atxRCQ`
проверяет события, стереосигнал в выбранных интервалах и совпадение
с исходным миксом до AAC. Обе дорожки и видео декодированы без ошибок.
Различимость каждого эффекта на слух отдельно не проверялась.
В пользовательской сборке перегруппированы уровни окружения, убрано
приглушение при поиске, добавлены всплеск и капли при работе с губкой.
Подпись `WashAccess.app` проверена с `--deep --strict`.

Предыдущая версия `WashAccess - Front Leg 3x3.mp4` (117,5 с) — только показ с модом,
английским диктором и субтитрами. Запись: `WASH_LEG=1 bash capture-game.sh`.
Исходный дубль: `.movie-DC1Kca` (монтажный скрипт с тех пор обновлён).
Тестовый радар ограничен левой передней ногой. В 97,583 с исходной записи
пена покрыла 7234 из 7234 отслеживаемых точек исходной грязи на ноге.
Счётчик и голос добавлены при монтаже. Смывание не показано.
Проверено полное декодирование MP4 и финальный крупный план.

`WashAccess — сравнение.mp4` (62,6 с) показывает два дубля автоигры.
В первом при записи выключены источники звука мода (`WASH_BASELINE=1`),
во втором слышны стереомаяки и звуки контакта. Речь Милены добавлена
при монтаже: выбраны и сокращены подсказки из журнала, добавлены вводные
фразы. Клавиши взяты из событий виртуальной клавиатуры; короткие нажатия
показаны минимум 0,45 с. Оба дубля доведены до контакта губки с лапой
и роста чистоты. После показанного отрезка тесты остановились при попытке
продолжить маршрут. Ролик не подтверждает прохождение человеком на слух.
Сборка: `python3 compare-vision.py .movie-4qOb6C .movie-95g1Xg`.
Сценарий монтажа использует тайминг этих дублей. Для новых записей нужно
сверить время и текст подсказок с журналами. Проверены полное декодирование
MP4, стереодорожка и встроенные русские субтитры.

### Первый вариант без диктора

`bash capture-game.sh` собирает отдельную `.WashMovieTest.app` с виртуальной
клавиатурой. Во время первой мойки `RecordGame.cs` пишет кадры и звук
игрового слушателя в новый каталог `.movie-*`. Системная речь macOS в этот
канал не входит. `python3 vision-grid.py КАТАЛОГ` собирает MP4 с помощью
FFmpeg, Pillow и NumPy. Ключи `--start` и `--end` задают границы в секундах;
`--preview` формирует пробный кадр. Все девять ячеек используют одну запись.

В центре — исходное изображение. Вокруг него показаны примеры снижения
остроты и контрастности, сужения поля зрения, выпадения центра, отдельных
участков и левой половины поля, дейтеранопии и отсутствия изображения.
Для дейтеранопии используется матрица Machado и соавторов в линейном RGB.
Маски закреплены относительно экрана. Они не отслеживают взгляд и не
воспроизводят субъективный опыт конкретного человека.

## Пространственный звук до обновления акустики

`Immersion.cs` добавляет монофонические источники Unity с трёхмерным
позиционированием через игровой канал эффектов. Подключение к костям
проверено на Райане, Конраде и Александре: нос, грудь, голова, конец
хвоста и четыре лапы. Шаги дракона и ворота уже озвучивает сама игра.
Новые звуки синтезируются локально. Ритм дыхания задан для каждого
персонажа и не синхронизирован с анимацией вдоха. Шорох зависит от
движения костей относительно тела. Отдельных костей крыльев в проверенных
списках не найдено. Отражения от стен и имитация акустики закрытых ворот
не реализованы.

`bash sound.sh` запускает Unity последовательно в тестовых профилях.
`sound-0.log`, `sound-1.log`, `sound-5.log`: в первом цикле на всех трёх
моделях зарегистрированы ненулевые отсчёты `AudioSource.GetOutputData`
для дыхания и груди, переключение F6 и отключение звуков через F7.
`pose.log`, `pet.log`, `walk.log` — позы, поглаживание, губка и струя.
Проверка плеска при переносе вынесена в `bucket.sh`, поскольку `walk.sh`
смачивает губку в уже установленном ведре. Тесты не оценивают качество
тембра, локализацию на слух и баланс с речью в наушниках.

## Аудит интерфейса

`bash ui.sh` прошёл в двух тестовых профилях (`ui-fresh.log`, `ui.log`).
Проверены возрастное предупреждение, обход четырёх начальных элементов,
три слота, вызов и отмена удаления копии сохранения, главное меню,
пауза, переход в настройки из обоих меню, продолжение игры, освобождение
персонажа и выход к выбору слота. Прогресс слота при озвучивании
исправляется с «15 / 14» на «15 из 15». Данные игры не переписываются.

Изменены девять ползунков и два переключателя. Для шести списков проверены
открытие, переход к соседнему варианту и обратно. Список значков подтверждён
на исходном варианте, остальные закрыты через Esc. Проверены отмена изменений
и кнопка «Сохранить» после двойного переключения с восстановлением значения.
Сохранение настроек после перезапуска, сброс по умолчанию, фактическое удаление
слота, смена разрешения и выход из приложения кнопкой не проверялись.
В меню настроек недоступным оказался служебный контейнер `SelectableContainerProxy`.
Выбор языка, переназначение клавиш и вход в галерею в проверенном меню
не обнаружены. В изученных классах игры дополнительных кнопок мира
с отдельным обработчиком щелчка мыши не найдено.

В титрах найдено 76 текстовых элементов, проверено чтение первого через Tab.
`bash ending.sh` повторно подтвердил диалог и титры. В финальной сцене
Александра активный `HoldToContinue` не найден, пропуск не проверен.
Тест проверяет вызовы озвучивания при отключённом синтезе речи.

## Проверка 15 смен

**Автотесты прошли все 15 смен с отдельных стартов.** Номера смен ниже
начинаются с единицы. Индекс для `shift.sh` начинается с нуля.
Например, `bash shift.sh 4` проверяет пятую смену целиком, а `bash items.sh 4`
проверяет только работу с повязками. Проценты ниже — чистота и остаток пены
при оценке `DONE`.

1. **Райан, встреча 1 — пройдена.** Ведро, губка, распылитель, разговоры,
   ворота и уход. Отдельно проверены восемь поз, поглаживание, реакции
   на воду и перемещение по спине.
2. **Конрад, встреча 1 — пройдена.** Сняты и выброшены шесть палок,
   мойка: 84,73% и 19,88%. Отдельно проверена мастурбация.
3. **Александр, встреча 1 — пройдена.** Мелкие пятна: 80,36% и 16,07%.
4. **Райан, встреча 2 — пройдена.** Следы маркеров: 80,12% и 18,43%.
5. **Конрад, встреча 2 — пройдена.** Установлена аптечка, наложены
   пять повязок, мойка: 80,49% и 18,61%.
6. **Александр, встреча 2 — пройдена.** Сняты и выброшены оба ботинка,
   два подъёма на спину с губкой, мойка: 80,58% и 18,57%.
7. **Райан, встреча 3 — пройдена.** Мойка: 85,59% и 17,53%, разговор и уход.
8. **Конрад, встреча 3 — пройдена.** Доставка, сборка и использование
   станка, второе задание, диалоги, ворота и уход.
9. **Александр, встреча 3 — пройдена.** 80,23% и 19,48%. Отдельно после
   ухода Конрада проверены отказ от станка и возврат на склад.
10. **Райан, встреча 4 — пройдена.** Корзинка для пикника, четыре
    продукта, диалоги, ворота и уход.
11. **Конрад, встреча 4 — пройдена.** 85,48% и 19,89%. После ухода
    установлен флаг совместной сцены. Просмотр сцены в этот тест не входил.
12. **Александр, встреча 4 — пройдена.** Мойка со спины и с пола:
    81,20% и 17,95%.
13. **Райан, встреча 5 — пройдена.** 80,73% и 19,18%. Два предыдущих
    прогона выявили исключение при попадании воды в `HitboxPlapInteractable`.
    В копии игры добавлена проверка поля `interactable` на `null` перед
    обращением к нему. Повторный прогон прошёл без исключений.
14. **Конрад, встреча 5 — пройдена.** 83,41% и 7,33%, уход и `levelIndex=14`.
15. **Александр, встреча 5 — пройдена до титров.** В `shift-14.log`
    игра засчитала мойку (80,11% и 19,64%), Александр ушёл, сохранён
    `levelIndex=15`. В том же прогоне подтверждены финальный диалог,
    флаг `finished_watching_alexander_sex_scene`, переход в `EndScene`
    и сообщение «Титры». Исключений в журнале нет.

### Как подтвердить полное прохождение

Для каждой пройденной смены проверены события задания, уход посетителя
и индекс следующего уровня в отдельном сохранении. Повторная проверка
существующих журналов и сохранений без запуска игры:

```sh
python3 verify_shift.py shift.log
for i in 1 2 3 4 5 6; do python3 verify_shift.py "shift-$i.log" --index "$i"; done
python3 verify_shift.py mount.log --mount
python3 verify_shift.py shift-8.log --index 8
python3 verify_shift.py picnic.log --picnic
for i in 10 11 12 13 14; do python3 verify_shift.py "shift-$i.log" --index "$i"; done
```

Ожидаемые значения `levelIndex` по порядку: от `1` до `15`. Проверяющий
скрипт берёт путь к профилю из соответствующего журнала. Для нового прогона
запускайте `bash shift.sh`, `bash mount.sh` и `bash picnic.sh` по очереди:
они используют одну `.WashAccessTest.app` и перезаписывают свои журналы.
Каждый прогон начинает отдельную игру. Перенос состояния между сменами
проверен для станка в сценарии `WASH_DENIAL=1 bash mount.sh`.

Финал отдельно: `python3 verify_shift.py ending-replay.log --ending`.
Для повтора `bash ending.sh` копирует файл сохранения из тестового профиля
`shift-14-before-finale.log` в новый профиль. Проверяются диалог, переход в
`EndScene`, сообщение «Титры» и сохранение флага завершения сцены. В одном
из повторов диалог не начался до тайм-аута; причина не установлена.

В `patcher/Program.cs` для финала исправлена попытка прочитать точку появления
за пределами списка смен. Игра использует стандартную точку сцены. При
завершении диалога проверяется наличие контроллера и инструментов, при смене
сцены — наличие объектов, на которые отложено нанесение эффектов. Изменения
вносятся только в копии игровых библиотек.

### Непрерывное прохождение до аудита

Для проверки непрерывной игры подготовлен `bash campaign.sh`. Он начинает
новую игру с первой смены, не вызывает `SetLevel` и сверяет текущий уровень
игры после каждого ухода. Проверка `python3 verify_shift.py campaign.log --campaign`
требует все 15 уходов по порядку, загрузку титров и `levelIndex=15`.
Сценарий выбирает ответы в сюжетных сценах. В первом прогоне сохранены
смены 1–3. На четвёртой тест застрял между лапами при возврате к ведру.
После добавления обхода со стороны головы в следующем прогоне сохранены
смены 1–4. На пятой смене тест дошёл до 46,9% чистоты за отведённое время.
Успешный непрерывный прогон пока не подтверждён.

## Что доступно игроку

- `WashAccess.app` работает с отдельным профилем `org.washaccess.prototype`.
  Оригинал в `~/Documents/DragNWash.app` служит источником для сборки.
- Меню, текст экрана, реплики Yarn и ответы можно читать и повторять.
  Райан, Конрад и Александр в русской версии получили три разных голоса.
  Синтез работает локально. Собственные подсказки мода пока на русском.
- Игрок сам ходит, поворачивается, приседает, выбирает предметы и применяет
  инструменты. Стереомаяк указывает направление, голос сообщает расстояние
  и поправки. Маршрут к окну учитывает лестницу. На ровном полу маяк подсказывает локальный обход.
- Радар ищет грязь и пену на движущейся модели. Тон сообщает состояние
  поверхности и контакт губки. Для распылителя учитываются положение сопла
  и падение струи. Можно узнать запас воды, чистоту, остаток пены и задачу.
  Для мелких пятен мод сопоставляет пиксели маски с треугольниками модели
  и отслеживает их при движении. Положение берётся в системе координат
  игровой поверхности касания. Это исправляет смещение на модели Александра.
- В пользовательской сборке нет автоматического прохождения. Сценарии
  управления тестовой клавиатурой компилируются только с `TEST_BUILD`.

## Что проверено

### Состав предметов в 15 сменах

`bash inventory.sh` запускает `.WashCastTest.app` с отдельным профилем
для каждого индекса и пишет `inventory/0.log` — `inventory/14.log`.
Проверены все 15 стартов. В загруженных ресурсах найден 21 тип `Tool`,
включая пустые руки. Объект `FellatioStraps_Socket` был неактивен на всех
стартах. Инструмент Herb и объекты `InteractableLightToggle` не обнаружены
в зале даже при поиске неактивных компонентов. Для выключателя добавлено
чтение состояния, если он встретится. Проверить его переключение не удалось.
Снимок начала смены не охватывает объекты, создаваемые позднее в диалогах.
Сценарии Unity лучше запускать по очереди: при одновременных запусках
проверки ведра и пикника завершились раньше времени, по отдельности прошли.

### Окно, ворота и кран

В `bucket.log` и `picnic.log` подтверждены выбор окна, переход к разговору,
подсказки для входа и выхода через ворота, неактивное состояние кнопки,
наполнение ведра и сообщение «Кран. Ведро уже полное». Кран проверяет
состояние места под ним. `bash bucket.sh` также проверяет все пять мест.

### Корзинка, продукты и станок

`bash picnic.sh` подтвердил установку корзинки, T со списком содержимого,
свободный поиск с R + O, четыре продукта, реакции, диалоги и выход Райана.
Сохранён `levelIndex=10`. `WASH_DENIAL=1 bash mount.sh` подтвердил сборку,
статус станка по T, установку и использование, уход Конрада (`levelIndex=8`),
отказ Александра и возврат станка на склад. После отказа подсказка у места
установки направляет игрока на склад. Журналы: `picnic.log`, `mount.log`.

### Ведро

`bash bucket.sh` запускает отдельную `.WashBucketTest.app`. В `bucket.log`
подтверждены Shift+T и поиск всех пяти мест поворотом и наклоном взгляда
при удержании R. Для установки тест не перебирает ориентиры через N.
Проверена установка в двух местах: под краном и у головы со стороны крана.
Ведро взято с 50% воды, наполнено до 100% и перенесено. После смачивания
сухой губки в ведре осталось 90%. Тест читает выбранную звуковым маяком цель
и текст сообщений. Различимость сигналов в наушниках требует оценки игроком.
Полные прогоны отдельных смен проводились до изменения управления ведром.

### Губка

`bash sponge.sh` проверяет смачивание, досягаемость, контакт, увеличение
чистоты, предупреждение при низком запасе, высыхание и повторное смачивание.
В `sponge.log` при наведении на переднюю лапу с 1,6 м клавиша Q сначала
сообщила «Можно дотянуться», затем «Контакт с драконом». Подтверждены
два смачивания: запас в ведре уменьшился с 50% до 40%, затем до 30%.
`Sponge.cs` запускает восходящий сигнал только при росте показателя чистоты
после контакта с драконом. В тесте проверены события запуска сигнала;
различимость звуков и случай частичного смачивания требуют отдельной проверки.
Повторный `bash bucket.sh` также прошёл.

### Распылитель

`bash walk.sh` подтвердил два ответа Q в `walk.log`: прогноз попадания
в переднюю лапу с 6,1 м и фактическое попадание в переднюю лапу после
приближения до 3,2 м. При снижении показателя пены с 0,01137 до 0,00965
зарегистрирован запуск нисходящего сигнала. `bash spray.sh` повторно
подтвердил фырканье Райана, встряхивание и повтор реакции через Shift+V.
В одном из запусков `walk.sh` Райан не дошёл до окна за время теста.
Точность прогноза при неподвижном прицеле и слышимость сигнала на фоне
струи отдельно не проверены.

### Табурет

`bash stool.sh` на первой встрече с Райаном обнаружил восемь мест, включая
исходное. В `stool.log` проверены получение табурета, поиск места перед
мордой через R, подтверждение цели, установка, маяк к табурету, прыжок,
проверка опоры клавишей `]` и возвращение на пол. Опора определяется через
`LocomotionRaycastTools.IsGrounded`. Короткие переходы между ступенькой и
верхом отфильтрованы. Прыжок может потребовать нескольких попыток.
Установка в остальных местах и мойка с табурета пока не проверены.
После объединения поиска мест для ведра и табурета прошёл `bash bucket.sh`.

### Телефон

В `LevelFlow` телефонные диалоги заданы для смен 1 и 8. Проверены
`bash phone.sh 0` и `bash phone.sh 7` (`phone-0.log`, `phone-7.log`):
проверка до звонка, уведомление, выбор апострофом, маршрут к телефону,
ответ через E, реплики и выбор ответов в `Ryan_1_PhoneTutorial` и
`Conrad_3_PhoneTutorial`. После диалога ориентир снимается.
Оба разговора используют системную роль 4. Автотест проверяет текст и
выбор роли, синтез отключён. В тестовой копии ожидание ускорено в шесть
раз после прибытия посетителя к окну. Исходный таймер — 180 игровых секунд.
В смене 8 Конрад направился к окну после сборки станка; оригинальные
реплики о вскрытии ящика к этому моменту уже устарели.

### Музыкальный автомат

`bash jukebox.sh` в первой смене: с распылителем в руках проверены выбор
через Shift+M, подход по маяку, выключение и включение через E. В `jukebox.log`
есть предупреждение о пересечении траектории струи с корпусом и подтверждение
отключения водой. Патч копии игры вызывает `MusicChanged` после изменения
настройки в `InteractableJukebox.Interact` или `Sprayed`. Фактическую громкость
музыки и силу отбрасывания тест не измеряет. После изменений `bash walk.sh`
повторно подтвердил попадание в дракона и уменьшение пены.

### Аптечка

`bash items.sh 4` на второй встрече с Конрадом: аптечка установлена,
запас после взятия и возврата повязки изменился с 5 до 4 и обратно до 5.
В `items-4.log` подтверждены повторное взятие, отчёт T, поиск поворотом
с R и поправка R + O для передней лапы. Затем тест выбирал цели через `;`
и наложил все пять повязок. Запас в аптечке снизился до нуля.
Названия участков привязаны к местам на модели Конрада. Их расположение
сверено с ближайшими костями модели. Тест завершается до мойки, поэтому
оценка `CONFUSED` при чистоте ниже 30% ожидаема. Прохождение всего задания
только свободным поиском на слух пока не проверено.

### Лом и ящики с доставкой

`bash delivery.sh` и `bash delivery.sh reverse` проверили оба порядка
вскрытия в восьмой смене. В `delivery-reverse.log` тест обошёл закрытый
ящик с рамой, открыл ящик со вставкой, вернул лом, снова взял его и
открыл второй ящик. Подтверждения основаны на поле `InteractableCrate.opened`.
В обоих журналах проверены поправка R + O при свободном поиске, выбор
маршрута через `;`, сборка и склад по флагам `BuiltMount`, `HasMountFrame`
и `PlacedMount`. Тесты останавливаются до разговора у окна. Прохождение
доставки только на слух без чтения состояния тестом не проверялось.

### Палки, ботинки, контейнер и перо

В `items-1.log` зафиксированы шесть снятых палок и шесть подтверждений
контейнера. В `items-5.log` — два ботинка, появление пера после первого
ботинка, перенос пера и `HasPhoenixFeather=True`. Тесты проверяют свободный
поиск с R + O и далее пользуются `;`. Мод называет сторону относительно
крана и высоту в координатах зала. Обработчик `PlacedObject` учитывает
именно приём контейнером: снятие предмета с дракона проверяется отдельно.
Команды: `bash items.sh 1`, `bash items.sh 5`. Сохранение пера при переходе
в следующую смену не проверялось.

### Спиннер

`bash spinner.sh` использует `.WashCastTest.app`. В `spinner.log` проверены
взятие, подход к Райану, выбор игрушки в качестве цели взгляда `LookIK`
и возврат. Игрок держит спиннер, решение посмотреть на него принимает
игра. Повторяемость реакции у каждого посетителя не проверена.

### Остальные проверки

1. `test.sh`: запуск, активность синтезатора, меню, разговор, ворота и
   изменение состояния участка при программных событиях контакта.
2. `walk.sh`: с виртуальной клавиатуры удалось взять и смочить губку,
   очистить участок, сменить инструмент и уменьшить количество пены.
3. `shift.sh`: два успешных прохождения первой смены с Райаном. При оценке `DONE`
   игра показала 80,64% чистоты и 19,85% пены в `first-success.log`,
   затем 80,13% и 17,51% в `shift.log`. После разговоров и открытия ворот
   зарегистрированы `WalkingToExit → Exited → WaitingToAppear` и сохранение
   `levelIndex=1`. Журналы тестов могут перезаписываться при новом запуске.
4. `voice-check.sh`: для одной реплики из каждого из 30 переводов получены
   аудиоданные для трёх ролей (90 сочетаний). При нехватке отдельных голосов
   меняются параметры речи. `cast.sh`: в Unity проиграны первая реплика
   Райана и две тестовые фразы голосами Конрада и Александра. После исправления
   выхода из теста диалог закрылся без исключений.

## Что ещё требует проверки

- Пройти все смены подряд в одном профиле, проверить перенос предметов
  и сюжетных решений, загрузку сохранения и финал.
- Проверить игру с незрячим игроком. Автотесты используют координаты
  и данные игры при отключённой речи. Отдельно оценить слышимость маяков,
  точность наведения и возможность повторить сообщение после диалога.
- Проверить подъём на спину Конрада, позы и индивидуальные реакции Конрада
  и Александра. Подробно проверить специальные сюжетные сцены.
- Проверить произношение с носителями языков, распределение ролей
  в совместных сценах и перевод собственных подсказок мода.
- Перед публикацией проверить лицензии. Локальная копия содержит ресурсы игры.

## Шлепок и смена позы

В игре действие `Plap` привязано к E, левой кнопке мыши и левому бамперу
геймпада. `PlapperHand` проверяет контакт примерно в двух метрах от игрока.
Время для шлепка отсчитывается от касания: отпустить кнопку нужно менее чем
через 0,2 секунды. При удержании игра обрабатывает растирание.

`PlapResponseDispatcher` ищет ближайшие точки на модели отдельно для
вздрагивания и основной реакции. `DragonBarkMachine.barkTransitionFromTo`
сообщает о фактической смене реакции. Само нажатие E не гарантирует, что
дракон сменит позу. Подъём лап и наклон шеи проверяли отдельно
от двух полных прохождений первой смены.

В `Poses.cs` добавлены выбор зоны, стереомаяк и сообщения о начале и
завершении реакции. На первой мойке обнаружено восемь подходящих зон:
по одной на лапу (8 секунд), шея, подъём хвоста и посадка (10 секунд),
а также переворот. Это базовые настройки реакции. Игра может продлить
или прервать её. У переворота таймер равен нулю, поэтому объявляется
только начало. Продолжительность движения по таймеру не вычисляется.

`bash pose.sh` запускает отдельную проверку левой передней лапы и шеи
через виртуальную клавиатуру. Журнал — `pose.log`. Запускать отдельно
от `test.sh`, `walk.sh` и `shift.sh`, использующих ту же копию.
В первом прогоне клавиша E вызвала `footraise/LeftFront` и `Kneel`.
Проверка выявила пропуск обратных переходов: у `DragonBarkIdle` такой же
приоритет по умолчанию, как у вздрагиваний. Теперь обработчик сверяет
названия обеих анимаций. Тест требует все четыре сообщения в журнале.

Итоговый прогон `pose.sh` прошёл успешно. Тест дождался событий игры
и подтвердил по журналу четыре сообщения: «Поднимает левую переднюю лапу»,
«Опускает левую переднюю лапу», «Наклоняет шею», «Выпрямляет шею».
Синтез речи в этом тесте отключён.

`WASH_ALL_POSES=1 bash pose.sh` дважды прошёл все восемь поз Райана.
Тест проверяет вход и выход из игровых реакций и сообщения о начале
каждой позы. Для посадки персонаж поднялся по хвосту и присел на спине.
При наведении сбоку иногда срабатывал переворот. Маяк проверяет несколько
направлений по высоте, если ближайшая точка закрыта другим участком тела.

## Реакции и пикник

- `bash spray.sh`: на первой встрече с Райаном распылитель вызвал
  `Sputter` и `ShakeWater`. Проверен повтор через Shift + V.
- `bash pet.sh`: подтверждены контакт с головой, реакция правой щеки
  и сердечки. Для левой щеки, вздрагивания, реакции на холодную воду
  и `DragonBarkSexActWithCutscene` добавлены сообщения без отдельной
  проверки каждого события.
- `bash picnic.sh`: отдельный старт с индекса 9. Проверены получение
  и установка корзинки, передача яйца, арбуза, винограда и мяса,
  четыре начала и окончания анимации, диалоги, ворота, уход Райана,
  `PicnicCompleted` и сохранённый `levelIndex=10`. В этой сцене
  `DragonBarkOviposition` используется для проглатывания всех четырёх
  продуктов. Отдельная механика откладывания яиц не подтверждена.

Тесты запускаются по очереди. Они читают координаты и игровые события
и проверяют текст сообщений при отключённом синтезе. Описание кормления
может прерваться диалогом; повтор последней реакции доступен по Shift + V.

## Поглаживание головы

В `Poses.cs` после шеи добавлена отдельная зона «Голова. Погладить».
Маяк следует за ближайшей из четырёх точек Райана. Контакт определяется
по `PlapperHand.RubEvent` и радиусу ближайшей точки. Реакция подтверждается
переходом в `HeadRubHearts` при контакте руки. Шлепки по другим зонам
по-прежнему используют собственный список целей.

`bash pet.sh` через виртуальную клавиатуру вызвал наклон шеи, выбрал
голову, удерживал E и двигал рукой. В `pet.log` подтверждены контакт,
запуск сердечек, сообщение об успешном поглаживании и потеря контакта.
Синтез речи отключён для этого теста. Проверен Райан на первой мойке.
Запускать отдельно от других сценариев с `.WashAccessTest.app`.

## Мастурбация

`ManualTask.cs` читает разрешение `GetBonerOverride`, события контакта
двух игровых областей и прогресс `GetCumProgress()`. Процент подготовки
мод вычисляет относительно порога начала накопления прогресса (0,9).
О завершении сообщает при установке игрой `DragonFinishedFromHandJob`.
Подсказки не меняют игровые показатели.

`bash manual.sh` открывает в отдельном тестовом профиле сразу уровень
с индексом 1 (первая встреча с Конрадом). Дальше тест использует виртуальную
клавиатуру Unity. В `manual.log` подтверждены выбор зоны, контакт, показания
P для обеих стадий, завершение и две последующие реплики с ролью Конрада.
При повторном `bash pet.sh` на первой мойке Райана зона была недоступна,
а поглаживание головы сработало. Тесты запускаются по очереди, синтез речи
отключён. Звучание сигналов, другие встречи и полное прохождение смены
Конрада в этой проверке не оценивались.

## Предметы на теле дракона

`Attachments.cs` читает состояние `DragonAttachment` и проверяет доступность
действий через игровое `CanInteract`. Нумерация сохраняется в пределах
встречи. После смены предмета в руке игрок снова выбирает цель клавишей `;`.

Проверены три сценария. Команды запускать по очереди:

- `bash items.sh 1` — первая встреча с Конрадом: сняты и выброшены 6 палок.
- `bash items.sh 4` — вторая встреча с Конрадом: аптечка установлена, наложено 5 повязок.
- `bash items.sh 5` — вторая встреча с Александром: сняты и выброшены 2 ботинка.

Число в команде — индекс уровня с нуля. Тестовая копия запускает нужную
встречу в отдельном профиле. Ввод выполняется виртуальной клавиатурой Unity,
проверяются состояние предметов, освобождение рук и количество сообщений
в `items-1.log`, `items-4.log` или `items-5.log`. Синтез речи отключён.
После работы с предметами оценка игры во всех трёх случаях — `CONFUSED`
(чистота ниже 30%). Полные проверки с мойкой и уходом — `shift.sh` с теми же индексами.

## Перемещение по дракону

`Climb.cs` сверяет опору игрового контроллера с точками подвижной модели
и проверяет поверхность по направлению ходьбы. Маяк выбирает низкую
точку для входа, затем промежуточные точки к центру спины или обратно.
Смена направления при движении дракона и предупреждения на крутых
участках возможны. Проверка опоры не гарантирует безопасный переход.

`bash climb.sh` прошёл на первой встрече с Райаном. В `climb.log` отмечены
подъём на хвост, достижение центра спины с подтверждённой опорой,
возвращение к хвосту, предупреждение о крае и приземление на пол.
Тест управляет виртуальной клавиатурой, читает положение и скорость игрока,
использует цель маяка. Речь отключена. В `shift-5.log` подтверждены два
подъёма на спину Александра. Для загнутого хвоста маяк ищет путь по соседним
точкам опоры с ограничением на перепад высоты. Подъём на Конрада и прохождение
исключительно по звуку пока не проверены.

## Станок и третья встреча с Конрадом

`bash mount.sh` начинает с индекса 7 в новом тестовом профиле. Проверены
лом, оба ящика, сборка, доставка на склад, приём Конрада, установка,
использование станка, второе задание, диалоги и открытие ворот.
`python3 verify_shift.py mount.log --mount` проверяет порядок событий, уход
Конрада и `levelIndex=8` в сохранении. После станка прогресс следующего
задания отсчитывается отдельно с нуля.

`WASH_DENIAL=1 bash mount.sh` продолжает тот же сеанс до Александра.
Проверены обход стены от места появления, обход дракона, снятие
оставшегося станка, повторная установка, сообщение об отказе и возврат
на склад. Этот сценарий завершается после возврата станка. Полная мойка
девятой смены проверена с отдельного старта командой `bash shift.sh 8`.
Тест читает игровые координаты и флаги, синтез речи отключён.
В одном из прогонов на переходе возникло исключение `SkinnedMeshDecals`,
в другом перестал поворачиваться обзор у лома. Последний прогон прошёл
без этих сбоев; причина не установлена.

## Где находится код

- `Mount.cs` — доставка, сборка, установка и реакция на станок, выбор еды на пикнике.
- `Attachments.cs` — выбор предметов задания, контейнера и аптечки, счётчики.
- `Poses.cs` — зоны, позы, поглаживание, реакции на воду и кормление, повтор по Shift + V.
- `Climb.cs` — маяк подъёма и спуска, проверка опоры и предупреждения о крае.
- `ManualTask.cs` — доступность зоны, контакт, звуковой сигнал и прогресс ручного действия.
- `WashAccess.cs` — запуск мода, клавиши, меню, диалоги и выбор роли.
- `Voice.m`, `Offline.m`, `prepare-voices.py` — воспроизведение, синтез и подготовка моделей.
- `World.cs`, `Guidance.cs` — взаимодействие, ориентиры, маршрут и препятствия.
- `Surface.cs` — чтение масок, поиск участков на модели, звук поверхности.
- `WalkTest.cs`, `ShiftTest.cs`, `verify_shift.py` — ввод Unity и проверка сохранения.
- `build.sh`, `patcher/` — сборка отдельной копии и подключение мода.

## Audit repair log

### 01 Source preservation
Private Master1C8/WashAccess-source main 5e2edcc. Verified 68 remote file hashes and modes against the checkout. Game assembly matches RESTORE.md. Existing dependencies were reused. Fresh dependency download and clean recovery remain untested.

### 02 Speech arbitration
Run `dotnet run --project tests` for deterministic priority and stale-focus checks. All 12 assertions passed. Test DLL SHA-256 02af78c9dc6428c62a3fdb41ab2eb7d7db22ef28315e3858f3e91cf673008c25. WASH_PROBE=1 WASH_CAST=1 with the test build showed roles 1, 2 and 3 busy then idle and closed the dialogue (cast-01.log). This observes backend status. Listening and real-time warning interruption still need a player check.

### 03 Simultaneous scan and query
Test DLL SHA-256 4eeecf6baa5fa598f3560ab3969a50d69aad767747309de1755242622072727d. Run `bash bucket.sh "$PWD/.wash-runs/bucket-new.log"` with a fresh path. First diagnostic run stopped at WalkingToWindow before any bucket action. The dedicated bucket build reached all five places, dispatched R+Q, reported the aimed socket before actual placement, filled and carried the bucket and wetted the sponge. The observer initially ended at a pre-input ready marker. Checking through actual placement passes bucket-02.log and rejects the same trace without the R+Q dispatch. Synthesizer disabled for this run.

### 04 Recovery
Test DLL SHA-256 08f2a51ce83667e260beb88d0d4c4ce946c23f4a7da38c4d9ff1e9361de29b93. Build with `bash build.sh --test`. Run the test executable with WASH_PROBE=1 WASH_CAST=1 WASH_RECOVERY=1 and a unique -logFile path. Check with `python3 -B tests/verify_recovery.py LOG`. The first run detected an extra warning on return from dialogue. After separating suspended sampling from a failed read, recovery-02.log passed both injected faults, renewed readback, the three native speech busy/idle pairs and dialogue exit. These are test-only faults, without removing models or changing the audio device.

### 05 Conversation availability
Test DLL SHA-256 3cbadc4727511bd5badd0563fa73ebd321c70e3abd2c39342743a0fe5e5d0f1d. The notification reads the same available-dialogue condition as the game and leaves the chosen navigation target intact. Four latch assertions passed along with the speech checks. Look for `[talk] available done=False playing=True` before completion. Mixer output and player recognition remain open.

### 06 Continuous-run experiment
Run `bash campaign.sh` from an idle checkout. Each run records revision, source and binary checksums, a distinct Unity log and verification output in a unique directory under .wash-runs. Only the mechanics driver uses internal state and test routes. The historical fifth visit started at 66% sponge water and left dense stains near the neck and tail. The experiment resets transient driver state, refills at the bucket before the first pass and varies approach and height on that visit. Watchdogs and game success thresholds remain unchanged. The verifier now also requires full water on entry to each wash and the ending flag in the same save. Direct historical shift-4.log passed its separate single-visit check. The legacy incomplete campaign lacks the new start records.

### 06.1 First continuous attempt
9c38e81, test DLL 221e1f98b6802b9bfa4304b7c11fae0005e43f6e7f463086ea623f955641bff6, campaign-ybm3mT2O. Failed before rinse at 76.2% on visit one. Late stations aimed beyond sponge reach near the tail. Added a crouched approach from each side within the same time budget. The pre-completion conversation emitter started six times around five ambient nag lines without consumption. Preserve the current offer across ambient lines and clear it on actual dialogue consumption or visitor departure.

### 06.2 Second continuous attempt
b9a936b, campaign-HB6YKl6B. One conversation alert across five ambient reminders. The extended route alone failed at 74.8% on visit one. The dense-mask radar rejected all foamy samples even though the evaluator sums clean and foam channels independently. Test residual strength on covered areas and sample all sponge vertices. Log the number of covered residual pixels to distinguish overlap from remaining clear stains.

### 06.3 Third continuous attempt
ab72b10, campaign-DlF9O6KP, DLL 40c06c4b6718038d0a558c99592bc9f0a639825b21ec7be39f1f27fb3404d6d0. Two ordered exits and save index 2. First wash clean 0.8129 and soap 0.1859, second 0.8450 and 0.1905. Third rinse stalled at 0.268 with 30 foam pixels and no vertex target. Stopped the isolated process after confirming 55 consecutive reports with no target over 63 seconds. Keep its profile unchanged. Resolve small foam patches by mapping current foam pixels to triangle coordinates independently of initial dirt.

### 06.4 Clock preflight
cdb0b42, campaign-cuUDrCQm. Inconclusive. Unity reported a frame interval of approximately 10 microseconds at time scale 1 for over four wall minutes. The visitor could not reach the window. The task-owned run was stopped before interaction. Detect this failure across a five-second wall interval during arrival, without changing speed, player settings or save data.

### 06.5 Fifth continuous attempt
dcc7639, campaign-mueif8h7, DLL ae5c1e4b4674a36619da6c492967200a9c35781dcf7a324a3124fc3d0f92568c. Eleven ordered departures and save reads on one profile. The third wash reached soap 0.1786 without reproducing the same 30-pixel case. The fifth completed all bandages and reached clean 0.8019 and soap 0.1958. The twelfth reached clean 0.8034 and soap 0.1738, then WalkingToExit, but the application quit before Exited. Save remains at 11. The timing is consistent with the 530-second test limit, which lacked a diagnostic. Separate bounded completion, gate and departure allowances now start only upon progress. No change to the game's thresholds or the scrub limit. Log explicit watchdog failures and reject them.

### 06.6 Sixth continuous attempt
a16c219, campaign-3LaDvqnZ, DLL d60aa4e25419d7b584e43814d55fa352abb26c04723197e4a5ebd9f6ca2ce192. Thirteen ordered saves on one profile, including the twelfth departure. The fourteenth reached the scrub watchdog at 0.4814 clean. Initial dirt comprised 9255 pixels instead of the earlier direct-start 7383. Late residuals clustered around the inner legs. A test-only centre pass and `bash campaign.sh --resume PREVIOUS_LOG` support diagnosis from an isolated copy of the exact saved slot. A resumed run is explicitly rejected as uninterrupted evidence. Original slot SHA-256 1fe3b4bd3cf167dcda4f0d6909e33c0d3343e51472d66bed7d0033b6774a253d.

### 06.7 Continued save
df84234, campaign-6VlVCzip, DLL a9a379729da368ecdaa1f0ae77bea8f2c8c9169675126929cca546a6e57b4fe7. The copied slot loaded at index 13 with the same 9255 initial dirt pixels. The fourteenth wash reached clean 0.8050 and soap 0.1827. The fifteenth reached clean 0.8004 and soap 0.1996. Both ordered departures, index 15, ending flag and credits passed. The original slot retained its SHA-256. The uninterrupted verifier rejects this log as expected.

### 06.8 Small-patch stability
969e646, campaign-HrKs6lBG. The third wash stalled at 0.7857. Repeated visits to the same two patches from fixed positions produced no further improvement. After 18 seconds without measurable late progress, vary the approach, stance and sweep size in the mechanics harness. Keep the same wash deadline and completion rules.

### 06.9 Progress watchdog
0b6a565, campaign-q7FFqoTE. Third wash changed approach at 0.7500 and reached 0.8214. Eight saves. Ninth wash grew from 0.742 to 0.782 during the last minute before the 310-second scrub deadline. In campaigns only, track the high-water mark for cleaning and low-water mark for foam separately. After the normal phase budget, require improvement over 0.004 within 105 seconds. Enforce an absolute double-budget cap. Single-visit deadlines, game thresholds, exit and save checks remain intact.

### 06.10 Travel time
dd6a2ee, campaign-fzhBA9Xs. Thirteen consecutive departures again. In the fourteenth, wall time advanced faster than simulation time. The driver abandoned stops before reaching them and timed out at 0.6107. Measure station dwell in game time, restart it on measurable distance reduction and once on arrival. Keep absolute wall limits. Approach the inner legs from the open side that produced actual progress in campaign-6VlVCzip.

### Censored English lessons for Discord

The [rebuild procedure](RESTORE.md#censored-discord-copies) produces separate MP4s in `Discord/Censored`. The opaque blocks track selected areas during scrubbing and rinsing in all six views. The masks include a margin for camera motion and can also cover nearby detail or part of the in-game progress bar. They stay inside the views, clear of the key guide and lower speech panel.

| File | Bytes | Frames with masks | Mask interiors checked | SHA-256 |
| --- | ---: | ---: | ---: | --- |
| 01 | 92,025,465 | 1,773 | 10,638 | `16d2df0c2f5b5f5eb73e4d82cd471ff91155cb87219f37cf603ebde64a1c0f13` |
| 02 | 94,956,092 | 1,579 | 9,474 | `51b183311c40c0841120920ac687535ef0ad7a5da1618c1ccc4cc7cd410281b2` |

Both MP4s passed full decoding with FFmpeg 9.1 on macOS. Audio payload hashes match the Discord copies. English captions, timing, 13 and 14 chapters, 24 fps and all 16,644 and 28,613 frames were retained. The decoded mask checks covered every scheduled rectangle. The maximum mean absolute luma error inside any block was 0.21 on the 8-bit scale. The brightness view was clear immediately before and after all 17 intervals. Visual sampling covered 32 frames across both deliveries, including quick turns and pauses. This was a spot check of coverage. No Discord upload or playback test was performed.

Review used uncropped quality-80 WebP copies with a maximum edge of 1280 pixels. Source PNG sheet SHA-256 values follow.

- Recording overview and angles — `d3dc1775b1da23ef4c16bc640ab2cedd759902f79fbc990fe54d189f300f3abf`, `43eceb40514081864dd6a21a96a071831acd484d02bb441e3b05c6d1f145a668`
- Close views — `b9c655b7021ff49c59d1f82584dc73e2c2ccbb543f71483fb2df7ddfe241ba27`
- Tracking samples — `8b33ae0b1c340cdb91c2855adc5ff3086869a2adc91af0ff758548907759d312`, `55751160d81439532c2fe065c46d00b3a9ea7fc24eac0778969545f4d5f74e68`
- Delivery sheet — `8288636bcad85e87fdb6f3f5e3ebf5ed1a8f263bbe3aba0888595a02ff112145`, WebP `35ae52a35d95be64b40e6c11737decb9cf385ca058f0686e8a3c29f1e180f818`. The two full views were sampled at 532 and 1029 seconds. The other samples use game tile bounds x=489 y=100 w=462 h=260 in 01 and x=408 y=84 w=385 h=216 in 02.

### Live landmark descriptions — 27 December 2026

The published Manual recording announced 50% at 05:30.208 after a confirmed dip to 30%, then 20% at 08:23.750 after a dip to 11%. The same values appeared in the Russian speech requests, English playback log, AAC track and captions. The first divergence was the landmark description stored at selection. The route reused that text after leaving a detour. The focus reading rebuilt it from the bucket. The recordings are unchanged. The first-visit Manual capture check now flags both original inconsistencies and accepts a confirmed refill.

The [beacon test](RESTORE.md#live-beacon-regression) uses Drag’N Wash 11/4/2026_317a98f0 on arm64 macOS 27.3. The first isolated walk passed all five placement locations and a real 100% to 90% dip. The same wetting target stayed selected for controlled 50% to 30%, 20% to 11%, empty and full inputs. Both the R route transition and O query reported the current amount. The driver supplied the prior detour state. A natural obstacle and the original camera trajectory were not replayed. The disposable test substituted logs for game speech and used scene state to steer. The English formatter and installed English voice library separately rendered the two new directional reports. Both percentages were intelligible in the samples. This did not exercise Unity mixing, physical input or independent blind play.

Both signed player builds passed the assembly checks for all ten direct interaction types, selection sources, scan callbacks and speech refresh. The 115 unit checks include queued updates, retry, explicit repeat, changing or losing a target during voice preparation and clearing the queue on scene change. The compiled type checks cover routing to a live description and do not assert the content of every possible state in later visits.

| Build | WashAccess.dll SHA-256 |
| --- | --- |
| Russian player | `38f379f63e8490ce78710b4848573b9be740d84f995023b4fc3fb24a19ee3985` |
| English player | `fef49b284d5df1ce08bfe22bcaa87126f4835276c71fe9aa69969d179c45ec88` |
| First bucket walk | `e5e7ba4bae3ebe484d788dd7e4b7698ca0cee90a1614883ab41bcb9684859c52` |
| Bucket walk with light switches | `5b280908b032f779be05e746572eccdea2318e2cde468137cbb31ed977fc6fc0` |
| Final bucket walk | `e0e9c01338800526cb7de57ff80f3f0254a86afd6dd78eaf638907c9cdef1f4e` |

Both successful walks with the light fixture checked 57 scene components in nine classes, plus the current dragon's head. For active components the check compared the landmark text to the current game description. Inactive targets had no name. Ryan's scene has no light switch. Two temporary stock switches on one transform controlled different lights. Changing, disabling, enabling and removing the selected switch never substituted the neighboring switch or a head target. The first fixture attempt expected the status alone. The corrected assertion checks both status and action. Injecting either original stale percentage into an otherwise passing R log failed the corresponding directional check.
