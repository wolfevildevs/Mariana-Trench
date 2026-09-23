# PlayerMotor

## Overview

`PlayerMotor` is the main player locomotion system.

It handles the player's core movement behaviour, including:

* Walking and sprinting
* Jumping and gravity
* Standing, crouching, and prone stances
* CharacterController resizing
* Movement collision safety
* Head / camera clearance
* Safe player rotation

The system also exposes player state such as `IsGrounded`, `IsRunning`, `Stance`, `PlanarSpeed`, and `VerticalVelocity` for other systems like animation and camera controllers.

---

## Recent Update

Previously, all PlayerMotor logic was stored inside a single large `PlayerMotor.cs` file.

The system has now been reorganized using C# **partial classes**.

The functionality is split into multiple files based on responsibility:

* `PlayerMotor.cs`

  * Main configuration
  * Runtime state
  * Public properties and events
  * Main update pipeline

* `PlayerMotor.Movement.cs`

  * Movement
  * Sprinting
  * Ground detection
  * Jumping
  * Gravity

* `PlayerMotor.Stance.cs`

  * Standing
  * Crouching
  * Prone
  * CharacterController height
  * Stance clearance

* `PlayerMotor.HeadClearance.cs`

  * Head and camera collision protection

* `PlayerMotor.RotationSafety.cs`

  * Safe player rotation
  * Rotation collision checks
  * Automatic clearance nudging

* `PlayerMotor.CollisionHelpers.cs`

  * Shared collision utility methods

* `PlayerMotor.Debug.cs`

  * Scene view Gizmos
  * Collision debugging

This update only reorganizes the code.

All files still belong to the same `PlayerMotor` class, so Unity still sees only **one PlayerMotor component**.

## Existing systems such as `PlayerLook`, `PlayerAnimationController`, and `PlayerCameraStance` can continue using the same PlayerMotor API without modification.

## Setup

### Required Components

The Player root should contain:

* `CharacterController`
* `PlayerInputReader`
* `PlayerMotor`

`PlayerMotor` automatically looks for the required `CharacterController` and `PlayerInputReader` references if they are not manually assigned.

### Important

Only add **one `PlayerMotor` component** to the player.

The other `PlayerMotor.*.cs` files are partial class files and must **not** be added as separate components.

Keep all PlayerMotor partial files inside the project together.

Do not keep the old monolithic `PlayerMotor.cs` together with the new split version, otherwise duplicate class members may cause compiler errors.

---

## Architecture

The main execution flow remains:

`Ground Check → Stance → Controller Resize → Movement → Jump → Gravity → Final Movement`

The main `PlayerMotor` coordinates this pipeline while the implementation is organized across the partial files.

The purpose of this update is to make the PlayerMotor easier to read, maintain, debug, and extend without changing its existing gameplay behaviour.
