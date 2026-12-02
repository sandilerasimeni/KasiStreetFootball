# Kasi Street Football gameplay scripts

These scripts and the generated `KasiStreetFootball` scene form a Unity 6 URP 5v5 street-football starter. URP is configured by the project; the gameplay components do not depend on URP rendering APIs. The original `SampleScene` is preserved. The scene generator builds a warm, floodlit cage court, tiered supporter terraces, urban backdrop, framed goals, and stylized kit players with skin, hair, boots, socks, shirt numbers, and contrasting team trim.

The editor setup creates `Assets/Scenes/KasiStreetFootball.unity`, team/material assets, required goal/cage tags, and adds the scene to Build Settings. If the editor has not refreshed the new files, run **Assets > Refresh**. The scene can be regenerated with **Kasi Street Football > Create or Rebuild Starter Scene**.

## Scene setup

- Add a `CharacterController`, `PlayerController`, and optionally `SkillMoveController` to each player. Assign each player's team ID. Assign a dribble anchor in front of the feet, or let `PlayerController` create a default one.
- Add a `Rigidbody` and collider to the ball, then add `BallController`. Keep the ball collider non-trigger so ground and cage collisions work.
- Add `TeamManager` for each team and assign the five players, the ball, team ID, and attack direction. If no players are assigned, it discovers scene players with the matching team ID. Formation anchors are created when omitted.
- Add `AIPlayerStateMachine` to AI-controlled players and assign their team manager, ball, and role. The five roles are goalkeeper, defender, two midfielders, and striker.
- Add a Screen Space Canvas, an `EventSystem` with `InputSystemUIInputModule`, and a raycastable left-side joystick area. Place the joystick base and handle under the area. Attach `MobileInputHandler` and assign those references; add three `MobileActionButton` components to the A/B/C UI buttons and assign the handler and each label.
- Call `MobileInputHandler.ToggleSprint` from a UI control if a sprint toggle is needed. The button context follows ball possession when `updateContextFromPossession` is enabled; unowned balls leave the current context unchanged.
- Add `KasiBroadcastCamera` to the camera and assign the ball. Add `CourtEnvironmentController` to a scene object and wire particle/audio references and skill events in the Inspector. Assign the corresponding cage, goalpost, and goal tags to colliders used for presentation triggers.
- The generated HUD includes the Input System UI module, floating joystick, contextual A/B/C buttons, a sprint toggle, and a normalized power gauge. The selected Home Team midfielder is player-controlled; the other nine players use lightweight formation/pressing AI.
- The generated scene starts with the Home Team midfielder possessing the center ball. Away players can collect loose balls, tackle opponents, dribble toward their goal, and shoot when in range.
- `AdaptiveDifficultyController` counts skill moves performed near an opponent and lowers only the opposing team's AI difficulty every two successful moves, down to its configured minimum. The HUD displays the move count and current opponent difficulty.
- `MatchFlowController` detects a ball outside the court or below the ground, freezes it so it cannot fall indefinitely, and restarts play after a short pause with the opposing team's goalkeeper (based on the last player to possess it). Goals update the HUD score and restart with the conceding goalkeeper.

## Input and events

`MobileInputHandler` implements Unity UI pointer interfaces, so touch and pointer events arrive through `InputSystemUIInputModule` without requiring custom Input Actions. Left-half touches drive the floating joystick; swipes and double taps trigger skills. A and C charge while held and invoke the shot or lofted pass on release. `OnPowerChanged`, `OnContextChanged`, second-defender, and player-switch events are available for UI and game logic.

The ball exposes possession, collision, and trigger events. Use `BallController.Tackle` for externally detected tackle contacts. Passing selects the best same-team receiver in a forward cone and leads their current velocity; unassisted directions remain available when no teammate qualifies. Shot curve is applied as angular spin and a lateral Magnus force while the ball is airborne or rolling.
