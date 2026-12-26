# Roller Hunter

*[Versión en español](README.es.md)*

**Third-person roguelike shooter on roller skates.** Skate at full speed, take down waves of demons with your slingshot and defend the buildings they are after.

[![Watch the Roller Hunter trailer](https://i.ytimg.com/vi/5AoCKrsbO0U/maxresdefault.jpg)](https://www.youtube.com/watch?v=5AoCKrsbO0U)

**[▶ Trailer](https://www.youtube.com/watch?v=5AoCKrsbO0U)** · **[Project on The Rookies](https://www.therookies.co/projects/100977)**

Made with **Unity 6 (URP)** and **C#** by a team of three, as an academic project at Florida Universitària with feedback from Valentia Studio.

## How it plays

- Three enemy types and endless waves that keep getting harder.
- Each wave marks the buildings you have to defend.
- Between waves you choose an upgrade: damage, armor or speed.
- You score for every enemy and every wave, and your best runs go to a local leaderboard.

| Action | Control |
|---|---|
| Move | WASD / arrow keys |
| Look | Mouse |
| Aim / shoot | Right click / left click |
| Jump | Space |
| Dash | Left Shift |
| Pause | Esc |

## Worth a look in the code

Everything is in [`Assets/_Project/Scripts`](RollerHunter_Project/Assets/_Project/Scripts):

- [`Player/PlayerMovement.Locomotion.cs`](RollerHunter_Project/Assets/_Project/Scripts/Player/PlayerMovement.Locomotion.cs): how skating feels.
- [`Player/WeaponShooter.AutoAim.cs`](RollerHunter_Project/Assets/_Project/Scripts/Player/WeaponShooter.AutoAim.cs): how the target is chosen.
- [`Enemies/WaveSpawner.cs`](RollerHunter_Project/Assets/_Project/Scripts/Enemies/WaveSpawner.cs): the wave system.
- [`Systems/RuntimePrefabPool.cs`](RollerHunter_Project/Assets/_Project/Scripts/Systems/RuntimePrefabPool.cs): object pooling, so enemies and effects are reused instead of created every time.

## Open the project

1. Clone the repository (around 2 GB).
2. Open the `RollerHunter_Project` folder with **Unity 6000.2.10f1**.
3. Open `Assets/_Project/Scenes/MainMenu.unity` and press Play.

## Team

[@elhabana](https://github.com/elhabana) · [@luciallanes12-design](https://github.com/luciallanes12-design) · [@Piitussas08](https://github.com/Piitussas08)

Third-party assets are in `Assets/_Packages` and belong to their authors.
