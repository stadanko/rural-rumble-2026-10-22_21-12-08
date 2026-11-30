# Rural Rumble

## ▶ Play it now: https://thekevinrobertsgmailcom.itch.io/rural-rumble

Runs in the browser (Chrome, Edge or Firefox on a desktop). No download, no install, no account.

1. Open the link and click **Run game**. It loads in a few seconds (about 22 MB). The ⛶ button at the bottom right goes full screen.
2. Click inside the game once so it gets your keyboard, then press any key at the title screen.
3. Pick Barry or Peaux with **A / D** and confirm with **Enter**.
4. Knock out the CPU wrestler.

| Action | Keyboard | Xbox-style controller |
|---|---|---|
| Move (8 directions) | **W A S D** | Left stick / D-pad |
| Punch / kick combo (tap up to 3×), stomp a downed opponent | **J** | X |
| Run (press once), or Irish Whip during a lock-up | **Space** | B |
| Lock up when close, then bodyslam | **K** (tap again for the slam) | A |
| Menus: confirm / back | **Enter** / **Esc** | A or Start / B |

Tips: walk up close and press **K** to lock up, then **K** again to bodyslam, or **Space** to whip them across the yard. Hit a downed wrestler with **J** to stomp. A controller works too: plug it in and press a button. Full input rules are in [`docs/CONTROLS.md`](docs/CONTROLS.md).

---

A single-player 2D arcade wrestling game set in a fictional Louisiana trailer park (Unity 6, C#). Design docs live in `docs/` (start with `docs/GDD.md`).

To rebuild the web version: in the Unity Editor, choose **Rural Rumble → Build WebGL (itch.io)**. It writes `Builds/RuralRumble-WebGL.zip`, ready to upload to itch.io as an HTML game played in the browser.

## Third-party audio (not included in this repository)

Some sound effects come from paid Unity Asset Store packs. Their license doesn't allow redistribution, so they are **git-ignored** and not in this public repository (DECISION_LOG D-034, amendment). The game runs without them; those sounds are simply silent.

To get the full audio, buy and import these packs in Unity, then copy the files listed in `docs/ASSET_REGISTRY.csv` (license `Unity Asset Store EULA`) into `Assets/Audio/ThirdParty/`, at the exact path and name in each row's `file_path`. Some files (the footsteps) are trimmed copies; the row's `modifications` column says how to recreate them:

| Pack | Publisher | Store page |
|---|---|---|
| Pro Sound Collection | Gamemaster Audio | https://assetstore.unity.com/packages/audio/sound-fx/pro-sound-collection-50235 |

## Pipeline run video and engine integration (Assignment #7)

**▶ Pipeline Run Video:** https://drive.google.com/file/d/1La9zl5z8I1EdB1LiGtk7wxsdopv455-a/view

**Target engine:** Unity 6 (WebGL build, played in the browser).

**Automated flow:**
1. `python Tools/DynamicContent/pipeline.py` reads the design docs (`docs/GDD.md`, `docs/STYLE_GUIDE.md`, `docs/DECISION_LOG.md`) and has Claude generate each wrestler's tagline and Victory screen lines.
2. A separate Content Critic checks every draft against those docs. Rejected drafts are revised, at most twice. Only approved text is written to `Tools/DynamicContent/outputs/*.json`, and every attempt is logged in `reports/`.
3. An Editor importer, `Assets/Editor/Tooling/PipelineContentImporter.cs` (D-052), watches `outputs/`. It writes each wrestler's full name, tagline and victory lines into `Assets/Data/Wrestlers/<Id>.asset`.
4. Character Select and the Victory screen already read those assets, so the new text is in the scene on the next Play or build. Nothing is copied or reformatted by hand.

**One manual step remains:** the designer approves the text by committing it. The in-game text comes from run `Tools/DynamicContent/reports/runs/run_2026-11-08T215010Z.json`, with designer wording edits that are listed in `Tools/DynamicContent/README.md`. The run in the video shows the same flow. Its output was not kept in the build.

## Pipeline audit (Assignment #7)

Rural Rumble was built by a crew of nine specialist Claude Code agents (`.claude/agents/`, diagram in `docs/agent-crew/`) under one orchestrator. Three scripted pipelines sit next to them: `Tools/DynamicContent` (text), `Tools/GoalAgent` (code) and `Tools/StyleAgent` (art briefs). Every agent reads the same design docs in `docs/`, and every decision is recorded in `docs/DECISION_LOG.md`.

### What the pipeline produced (in the playable build)

| In the game | Produced by | Human part |
|---|---|---|
| Barry's and Peaux's sprite animations: stand, walk, strikes, lock-up, bodyslam throw, Irish Whip, stomp, struck, fall, downed, crouch (66 approved frames); the arena backdrop (6); UI art (4) | Art Wrangler + Unity AI, from the designer's concept art. 76 of the 109 approved assets in `docs/ASSET_REGISTRY.csv` | Designer approved every frame. 246 candidates were rejected, and 37 approved assets have designer hand-edits |
| Character Select names and taglines; Victory screen gloat lines | `Tools/DynamicContent`: Generator → Content Critic → revise, then imported automatically into `Assets/Data/Wrestlers/*.asset` (D-052) | Designer rewrote 5 of the 8 victory lines |
| All gameplay code: movement, combat, lock-up, bodyslam, Irish Whip, CPU opponent (FSM), HUD, menus, effects, audio playback; 82 C# scripts and 62 test files | Combat, Animation, UI, Juice and Architect agents; the Start Screen came from `Tools/GoalAgent` | Designer playtests and tuning values (Decision Log) |
| Sound effects (33 files) | Sound Wrangler picked and trimmed them from licensed packs (human-made audio) | Designer bought the packs |

Not in the build: the Style Agent's art briefs and trash talk (the briefs were never rendered, to save Unity AI credits), and the character bios (the game has no field for them).

### What manual steps remain

1. **Approving art.** Every generated frame is staged, and the designer approves or rejects it. Recurring defects (an extra leg, wrong facing, hand placement) sometimes needed a hand-edit in an image editor.
2. **Approving text and code.** Pipeline text reaches the game automatically. The designer approves it, and all agent code, by merging the pull request.
3. **Playtesting and tuning.** Feel (timing, damage, effects) is judged by playing. Compilation and 700+ automated tests don't prove it's fun.
4. **Publishing.** **Rural Rumble → Build WebGL (itch.io)** builds the zip in one step. Uploading to itch.io is still manual.
5. **Third-party audio.** Paid packs can't be redistributed, so they are imported by hand (see above).

### What it would take to eliminate them

- **Art approval:** add an automatic vision check before staging. A model compares each frame with the approved reference frames for limb count, facing and hand placement, and every past defect becomes a check in the brief. The designer would then review only the frames that fail the check.
- **Publishing:** a CI job (GitHub Actions) that runs `unity build --target WebGL --execute-method RuralRumble.EditorBuild.WebGLBuild.Build` on merge to `main` and uploads with itch.io's `butler` CLI.
- **Approvals and playtesting** are kept on purpose. They are the designer's quality gate, and removing them would trade quality for automation.

### Architectural decision I would change

**Current:** art generation runs as long, open-ended Art Wrangler agent sessions. One Opus agent plans, calls Unity AI, inspects results, regenerates and stages, all in one growing conversation. It was the most expensive step ($199.63, 29% of the Claude total), and 42% of the agent cost was cache reads: the agent re-reading its own long context on every turn.

**Alternative:** a scripted art pipeline (`Tools/ArtPipeline/`). A per-move JSON spec lists the frames, pose reference images, prompt template and required checks.
1. A Python driver loops over the frames and calls Unity AI through the same generation tool the agent uses, always with `forceGeneration: true`.
2. Each frame runs through the existing deterministic cleanup (`clean_sprite.py`, `key_background.py`) and size, palette and pivot checks.
3. One short, stateless vision-model call per frame gives a pass/fail verdict against the reference frames.
4. Passing frames are staged with their `ASSET_REGISTRY.csv` row written automatically.

This keeps the LLM for judgment only, gives fixed context per call, and makes runs repeatable and cheaper.

### Cost analysis

Full numbers: [`Tools/CostReport/COST_REPORT.md`](Tools/CostReport/COST_REPORT.md), produced by `Tools/CostReport/cost_report.py` from the committed run reports and the agent sessions' logged token usage. Dollar figures are Anthropic API list prices for the tokens actually used. The work itself ran on a flat-rate Claude subscription.

- **Total actual run cost: $686** at API prices: $681 for the 20 agent sessions that built the game (Opus 5.5) and $5.17 for the 100 calls of the scripted pipelines (Sonnet 5.5). The text run behind today's in-game text cost $0.29. On top of that are 492 Unity AI generation calls, paid in Unity AI credits.
- **Most expensive step:** the Art Wrangler agent, $199.63 over 23 runs ($8.68 per run), not counting its Unity AI credits.
- **Solo / small-team sustainability:** yes. About $686 of API-equivalent usage over about a month (Oct 30 – Nov 29) costs less than one week of a contract artist or programmer, and on a flat subscription the monthly cost is fixed. The risk is art regeneration loops. The architectural change above, and approving art in larger batches, are how to keep that cost down.

### Mid-project cost reduction

| | Before (Oct 31 – Nov 17, 14:37 UTC) | After (Nov 17 – Nov 25) |
|---|---|---|
| Strategy | Art Wrangler briefs didn't require `forceGeneration` on Unity AI calls | Every brief requires `forceGeneration: true` (rule saved to the agents' memory on 2026-11-17) |
| Unity AI calls wasted | 93 of 430 (21.6%) came back "interrupted" with no image, still counting against the generation budget. All 93 lacked the flag | 0 of 62 (0%) |

This cut wasted Unity AI calls, not Claude tokens. Claude cost per Art Wrangler run didn't drop, because the same week the briefs started passing approved frames as reference images (to stop old defects coming back). That made each run's context larger.
