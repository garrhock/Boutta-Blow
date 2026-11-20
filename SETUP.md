# Movement Branch Setup

## 1. Install

- **Unity 6000.6.8f1** (install this version through Unity hub)
- **Git** and **Git LFS**, then run once: `git lfs install`

## 2. Get the branch

```
git clone https://github.com/garrhock/Boutta-Blow.git
cd Boutta-Blow
git checkout movement
git lfs pull
```

## 3. Open it

1. Unity Hub → **Add** → select the `Boutta-Blow` folder → open it with 6000.6.8f1.
2. Wait for the first import to finish (a few minutes).
3. Open `Assets/_Game/Scenes/Sandbox/Sandbox_Movement.unity`.
4. Press **Play**, then click inside the Game view.

## 4. Controls

| Input                            | Action                                                        |
| -------------------------------- | ------------------------------------------------------------- |
| WASD / Mouse                     | Move / look                                                   |
| Left Shift (hold)                | Sprint                                                        |
| Space                            | Jump. In the air: air kick (2 per jump). On a wall: wall kick |
| S + Space in the air             | Backflip air kick                                             |
| C (hold)                         | Crouch. Slide when fast. In the air: air slide                |
| Jump at a ledge + hold toward it | Mantle                                                        |

## 5. Tuning

Select **Player** (`Assets/_Game/Movement/Player.prefab`) → **Player Controller** in the Inspector. Settings are grouped by move.
