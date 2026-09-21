PLAYER MOTOR - SAFE SPLIT
=========================

What this package does
----------------------
The original PlayerMotor was split by responsibility without changing the public PlayerMotor API or moving serialized fields to new Unity components.

Files
-----
1. PlayerMotor.cs
   - Serialized settings, runtime state, public API, events, lifecycle/orchestration.

2. PlayerMotor.Movement.cs
   - Ground check, walking/running, acceleration/deceleration, jump, gravity, final movement.

3. PlayerMotor.Stance.cs
   - Standing/Crouching/Prone transitions, crouch/prone volumes, movement blocking, CharacterController resizing, headroom checks.

4. PlayerMotor.HeadClearance.cs
   - Head/camera movement clearance and head/camera yaw sweep checks.

5. PlayerMotor.RotationSafety.cs
   - Safe yaw rotation, body/head combined rotation checks, auto-nudge, safe partial rotation.

6. PlayerMotor.CollisionHelpers.cs
   - Shared own-collider/overlap/escape-direction helper methods.

7. PlayerMotor.Debug.cs
   - Editor Gizmos and debug visualization.

Installation
------------
- Back up your project / commit to Git first.
- Replace the old PlayerMotor.cs with the new PlayerMotor.cs.
- Put all six companion PlayerMotor.*.cs files in the same Scripts folder (or any runtime Scripts folder).
- Do NOT keep the old monolithic PlayerMotor.cs at the same time, or Unity will report duplicate members.
- Keep your existing PlayerMotor component on the Player object. You should not need to reassign Inspector values because all serialized fields remain in PlayerMotor.cs.
- Existing scripts that call PlayerMotor (PlayerLook, PlayerAnimationController, PlayerCameraStance, PlayerSprintFOV, PlayerAnimationEvents) keep the same public API.

Why partial classes?
--------------------
This is the safest first refactor for an already-wired Unity player: it physically separates responsibilities while preserving the exact MonoBehaviour component, serialized field ownership, events, and public methods. It avoids a risky scene/prefab migration before we have explained and tested every subsystem.

Important architectural note
----------------------------
This split improves maintainability and makes each responsibility much easier to understand. At runtime it is still one PlayerMotor MonoBehaviour because the files are partial definitions of the same class. Later, if desired, individual domains can be promoted into independent components after tests are in place.
