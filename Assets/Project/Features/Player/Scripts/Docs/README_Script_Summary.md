# Player System Script Summary

These files preserve the existing runtime behavior while replacing Arabic Inspector tooltips/comments with English documentation and adding XML `<summary>` documentation to classes, public APIs, and major methods.

- **PlayerMotor.cs** — Core locomotion: movement, sprinting, gravity, animation-timed jump, stance switching, CharacterController resizing, crouch/prone clearance, and crouch/prone movement blocking.
- **PlayerAnimationController.cs** — Sends PlayerMotor state to Animator parameters, handles jump trigger requests, locomotion playback multipliers, and turn-in-place values.
- **PlayerAnimationEvents.cs** — Receives Animation Events and forwards gameplay events such as the jump impulse to PlayerMotor.
- **PlayerCameraStance.cs** — Follows the configured camera target and applies separate camera-bob settings for Standing, Crouching, and Prone stances, including Scene gizmos.
- **PlayerLook.cs** — Handles PlayerRoot yaw and CameraRoot pitch with separate sensitivity and pitch limits for Standing, Crouching, and Prone.
- **PlayerInputReader.cs** — Wraps Unity Input System actions and exposes movement, look, sprint, jump, crouch, and prone input states.
- **PlayerSprintFOV.cs** — Smoothly transitions the camera field of view between normal and sprint FOV values.
- **PlayerStance.cs** — Defines the Standing, Crouching, and Prone stance states shared by the player systems.

## Important

Field names, class names, Animator parameter names, events, and gameplay logic were intentionally kept unchanged so existing Inspector serialization and system connections remain compatible.
