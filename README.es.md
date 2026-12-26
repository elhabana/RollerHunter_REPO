# Roller Hunter

*[English version](README.md)*

**Shooter roguelike en tercera persona sobre patines.** Patina a toda velocidad, tumba oleadas de demonios con tu tirachinas y defiende los edificios que quieren destruir.

[![Ver el tráiler de Roller Hunter](https://i.ytimg.com/vi/5AoCKrsbO0U/maxresdefault.jpg)](https://www.youtube.com/watch?v=5AoCKrsbO0U)

**[▶ Tráiler](https://www.youtube.com/watch?v=5AoCKrsbO0U)** · **[Proyecto en The Rookies](https://www.therookies.co/projects/100977)**

Hecho con **Unity 6 (URP)** y **C#** por un equipo de tres personas, como proyecto académico en Florida Universitària y con la orientación de Valentia Studio.

## Cómo se juega

- Tres tipos de enemigo y oleadas sin fin, cada vez más difíciles.
- Cada oleada marca los edificios que tienes que defender.
- Entre oleadas eliges una mejora: daño, armadura o velocidad.
- Sumas puntos por cada enemigo y cada oleada, y tus mejores partidas quedan en una clasificación local.

| Acción | Control |
|---|---|
| Moverse | WASD / flechas |
| Mirar | Ratón |
| Apuntar / disparar | Clic derecho / clic izquierdo |
| Saltar | Espacio |
| Impulso | Mayús izquierda |
| Pausa | Esc |

## Qué mirar en el código

Está todo en [`Assets/_Project/Scripts`](RollerHunter_Project/Assets/_Project/Scripts):

- [`Player/PlayerMovement.Locomotion.cs`](RollerHunter_Project/Assets/_Project/Scripts/Player/PlayerMovement.Locomotion.cs): cómo se siente patinar.
- [`Player/WeaponShooter.AutoAim.cs`](RollerHunter_Project/Assets/_Project/Scripts/Player/WeaponShooter.AutoAim.cs): cómo se elige el objetivo.
- [`Enemies/WaveSpawner.cs`](RollerHunter_Project/Assets/_Project/Scripts/Enemies/WaveSpawner.cs): el sistema de oleadas.
- [`Systems/RuntimePrefabPool.cs`](RollerHunter_Project/Assets/_Project/Scripts/Systems/RuntimePrefabPool.cs): los enemigos y efectos se reutilizan en vez de crearse cada vez.

## Abrir el proyecto

1. Clona el repositorio (unos 2 GB).
2. Abre la carpeta `RollerHunter_Project` con **Unity 6000.2.10f1**.
3. Abre `Assets/_Project/Scenes/MainMenu.unity` y pulsa Play.

## Equipo

[@elhabana](https://github.com/elhabana) · [@luciallanes12-design](https://github.com/luciallanes12-design) · [@Piitussas08](https://github.com/Piitussas08)

Los recursos de terceros están en `Assets/_Packages` y son de sus autores.
