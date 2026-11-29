# CSC495 Lab 09 - Intelligent Enemy AI (Patrol / Chase / Return)

Unity 6000.3.24f1 | Built-in render pipeline | legacy Input Manager

## Open it
1. Unity Hub > Add > Add project from disk > select this folder (the one containing Assets/ and Packages/).
2. Wait for the first import (installs AI Navigation, compiles scripts).
3. The scene is generated automatically: Assets/Scenes/IndoorAIDemo.unity
   (menu: Lab 9 > Build Indoor AI Scene (overwrites) rebuilds it any time).
4. If a dialog says Active Input Handling was changed, restart Unity once.
5. Press Play.

## Controls
WASD / arrows = move, Left Shift = run, G = show/hide detection rings.

## What is where
Assets/Scripts/IndoorPlayerController.cs   - manual Listing 1 (unchanged)
Assets/Scripts/IndoorFollowCamera.cs       - manual Listing 2 (unchanged)
Assets/Scripts/EnemyPatrolChase.cs         - manual Listing 3 (unchanged)
Assets/Scripts/AIDemoOverlay.cs            - HUD + radius rings (demo helper)
Assets/Scripts/ProceduralHumanoidAnimator.cs - placeholder Idle/Walk/Run swing
Assets/Scripts/RuntimeNavMeshFallback.cs   - bakes NavMesh at Play if missing
Assets/Editor/Lab9LevelBuilder.cs          - builds the level (menu: Lab 9)
Assets/Editor/Lab9MixamoSetup.cs           - Mixamo wizard (menu: Lab 9 > Mixamo Character Setup...)
Assets/Editor/Lab9AutoSetup.cs             - first-open build + input check

## Characters and animations (already included)
Player  = Medea (Assets/Models/Player: Medea_By_M__Arrebola + Idle / Walking / Fast_Run)
Enemy   = Parasite (Assets/Models/Enemy: Parasite_L_Starkie + Idle / Walking / Fast_Run)

When the scene is generated, Lab9MixamoSetup runs automatically: it sets the Humanoid
rigs, makes the clips loop in place, builds Assets/Animations/PlayerAnimator and
EnemyAnimator (Idle / Walk / Run driven by the float "Speed"), and replaces the
placeholder bodies. Nothing has to be done by hand.

Speed -> animation: < 0.1 Idle, 0.1-0.75 Walk, > 0.75 Run
  Player: walking = 0.5, Left Shift = 1.0
  Enemy : patrol (2 m/s) = Walk, chase (3.5 m/s) = Run

If you ever need to redo it: open the scene > Lab 9 > Apply Mixamo Characters (auto)
(or Lab 9 > Mixamo Character Setup... for the manual window), then save the scene.
To use other characters, replace the FBX files in the two folders (keep "idle",
"walk", "run" in the clip file names) and run the same menu item.
