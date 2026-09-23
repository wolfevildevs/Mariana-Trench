# Rotation / Camera Anti-Clipping Update Notes

## What changed

- PlayerLook no longer rotates PlayerRoot directly when PlayerMotor is available.
- PlayerMotor now validates Crouch/Prone yaw against the existing stance boxes.
- If a requested rotation is blocked, the player can be nudged a small safe distance away from the obstacle.
- If the full rotation still does not fit, the motor applies only the largest safe part of that rotation.
- PlayerCameraStance now uses a safety SphereCast so an animated head/follow target cannot pull CameraRoot through a wall.

## Recommended first test values

### PlayerMotor > Crouch / Prone Rotation Safety
- Prevent Stance Rotation Penetration: On
- Enable Rotation Auto Nudge: On
- Rotation Auto Nudge Max Distance: 0.18
- Rotation Auto Nudge Step: 0.02
- Rotation Binary Search Iterations: 6
- Rotation Nudge Probe Angle: 35

### PlayerCameraStance > Camera Collision Safety
- Enable Camera Collision Safety: On
- Camera Safety Radius: 0.08
- Camera Collision Skin: 0.02
- Camera Collision Mask: world/environment layers that may block the camera

## Debug Gizmos

### PlayerMotor
- Red requested box: requested stance rotation is blocked.
- Green/orange applied box: final safe rotation.
- Green line/sphere: auto-nudge displacement.

### PlayerCameraStance
- Blue safety sphere/line: camera safety path is clear.
- Red safety sphere/hit normal: camera path is blocked and clamped.

The optional limited free-look system mentioned during design discussion is intentionally NOT included in this update, so the existing feel and stance look settings remain unchanged.
