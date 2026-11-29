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
