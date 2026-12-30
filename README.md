# Subway Runner 3D — Unity 6 (URP)

Complete playable Unity 3D project implementing the full **Projet - Animation 3D : Jeu Subway** specification.

## Requirements Checklist (Cahier des charges)

### Partie modélisation
- **Environnement Subway (trains, rails, tunnels, obstacles, textures & décor)**
  - `Assets/Prefabs/TunnelChunk.prefab` — 30 m modular tunnel with ballast gravel bed, **3 steel rail tracks** with wooden sleepers, raised concrete platforms with yellow safety lines, ribbed arched walls, utility pipes, posters, and overhead warm/cool LED lights.
  - `Assets/Prefabs/Train_Blue.prefab`, `Train_Green.prefab`, `Train_Red.prefab` — multi-part subway cars with undercarriage bogies/wheels, tinted windows, headlights, taillights, destination board, and roof AC units.
  - `Assets/Prefabs/Train_Ramp.prefab` — subway car with a climbable yellow/black safety ramp onto the roof.
  - `Assets/Prefabs/Obstacle_LowBarrier.prefab` — red/white hurdle barrier (jump over).
  - `Assets/Prefabs/Obstacle_HighBarrier.prefab` — yellow/black overhead gantry (roll under).
  - `Assets/Textures/` — procedural PBR-ready textures (ballast, concrete tunnel wall, platforms, hazard stripes, train liveries, posters).
- **Personnage 3D & Animations**
  - `Assets/Prefabs/Player.prefab` — articulated stylized runner with `CharacterController`, `Animator`, `PlayerController`, and running dust particles.
  - `Assets/Animations/` — `Idle.anim`, `Run.anim`, `Jump.anim`, `Roll.anim`, `Hit.anim` wired into `PlayerAnimator.controller`.
  - To swap in a Mixamo FBX character later: place the FBX inside `Player/VisualRoot`, assign its Humanoid Avatar + Animator Controller (`Assets/Animations/PlayerAnimator.controller`), and replace the animation motions with your Mixamo clips.
- **Coins (en nombre illimité)**
  - `Assets/Prefabs/Coin.prefab` — spinning/bobbing metallic gold 3D coin with `CoinPickupVFX.prefab` golden burst particles.
  - `Assets/Scripts/TunnelManager.cs` — infinitely recycles tunnel chunks and spawns unlimited coin trails (straight lines, jump arcs, low crouch lines, and train roof lines).

### Partie Programmation
- **Animator + script C#** — `Assets/Animations/PlayerAnimator.controller` + `Assets/Scripts/PlayerController.cs` (parameters: `IsRunning`, `IsGrounded`, `Jump`, `Roll`, `Hit`, `SpeedMultiplier`).
- **Ramassage des coins avec son** — `Assets/Scripts/CoinItem.cs` + `Assets/Scripts/AudioManager.cs` + synthesized audio files in `Assets/Audio/` (`coin_pickup.wav`, `jump.wav`, `roll.wav`, `lane_switch.wav`, `crash.wav`, `button_click.wav`, `subway_loop.wav`).
- **Surpasser tous les obstacles (Jump / Roll / Changement de voie)** — `PlayerController.cs` dynamically shrinks the `CharacterController` hitbox during `Roll` to clear overhead gantries, uses coyote time + jump buffering to clear low barriers, and supports climbing train ramps.
- **Compteur de coins & score** — `Assets/Scripts/GameManager.cs` + `Assets/Scripts/GameHUD.cs` (live counter with bounce animation, distance, speed, high score & total coins saved via `PlayerPrefs`).
- **Caméra qui suit le Player** — `Assets/Scripts/CameraFollow.cs` (smooth lane damping, jump lift, speed FOV boost, and crash/bump camera shake).
- **Menu principal (Play, Instructions, Exit)** — `Assets/Scenes/MainMenu.unity` + `Assets/Scripts/MainMenuController.cs` over a live animated 3D subway tunnel backdrop (`MenuBackdropCamera.cs`).

## Controls
- **Left / Right** (`←`/`→`, `A`/`D`, or Swipe): Switch rail lanes
- **Jump** (`↑`, `W`, `Space`, or Swipe Up): Jump over low red barriers
- **Roll** (`↓`, `S`, `Left Ctrl`, or Swipe Down): Roll under overhead yellow gantries (or fast-drop in mid-air)
- **Pause** (`Esc` or `P`): Pause / Resume

## How to Open & Play
1. Open **Unity Hub** → **Add** → select `SubwayRunner3D`.
2. Open with **Unity `6000.6.5f1`**.
3. Open `Assets/Scenes/MainMenu.unity` and press **Play**.
4. Optional: To regenerate all procedural textures, audio, animations, prefabs, and scenes at any time, click **Tools → Subway Runner → Rebuild Project Assets & Scenes**.
