SANITY / PHOBIA SYSTEM - SETUP

1) Import More Mountains FEEL before adding SanityFeelFeedbacks.cs to the project.
2) Create: Assets/Data/Sanity/SanityConfig.asset
   Right click -> Create -> Game -> Sanity -> Sanity Config

PLAYER ROOT:
- SanitySystem
- SanityController (assign SanityConfig)
- SanityZoneReceiver
- DarknessSanitySource
- SafeLightSanitySource
- HidingSanitySource
- MonsterGazeSanitySource
- PhobiaController
- SanityCriticalDeathBridge
- SanityFeelFeedbacks (optional but recommended with FEEL)
- SanityDebugHUD (optional, development only)

ZONES:
- Create GameObjects with Collider -> Is Trigger = true.
- Add DarknessZone or SafeLightZone.

MONSTER GAZE:
Option A: Raycast
- Keep Use Raycast Detection enabled.
- Assign player camera.
- Put SanityMonsterTarget on monster root.
- Gaze Blocking Mask must include monsters AND walls/level geometry so walls block the gaze.

Option B: Existing enemy/interaction system
- Disable Use Raycast Detection.
- Call SanitySystem.SetMonsterGaze(true/false).

FLASHLIGHT:
- When flashlight becomes effective safe light:
  SanitySystem.SetFlashlightSafeLight(true)
- When it no longer protects the player:
  SanitySystem.SetFlashlightSafeLight(false)

BREATH HOLD:
- Start holding:
  SanitySystem.SetBreathHolding(true)
- Stop holding:
  SanitySystem.SetBreathHolding(false)

HIDING:
- SanitySystem.SetHiding(true/false)

SCRIPTED EVENTS:
- Horror event: SanitySystem.ApplyHorrorEvent()
- Don radio: SanitySystem.RecoverFromDonRadio()
- Story milestone: SanitySystem.ApplyStoryMilestoneRecovery()

DEATH / CHECKPOINT:
- Connect SanityCriticalDeathBridge.OnDeathRequested to the real Death System.
- After respawning/restarting from the latest checkpoint:
  SanitySystem.ResetAfterCheckpointRespawn()

FEEL:
- Create MMF_Player objects/components for Distorted, Panic, Critical,
  Instant Drain, Instant Recovery, Phobia Attack and Phobia Recovery.
- Assign them to SanityFeelFeedbacks.
- Keep visual/audio/camera effect implementation inside FEEL, not inside SanityController.

RULES IMPLEMENTED:
- SafeLight/flashlight overrides DarknessZone.
- Monster gaze drain overrides light recovery.
- Strongest active drain wins; drains are not stacked.
- If there is no active drain, strongest recovery wins.
- Breath hold pauses continuous drain and freezes Phobia build-up.
- Breath hold does NOT cancel an already-triggered Phobia Attack.
- Instant scripted horror drain still applies during breath hold.
- Phobia Attack is separate from SanityLevel.
- Entering safe light before the attack cancels build-up.
- Once attack is active it lasts at least the configured minimum duration.
- Critical does not kill instantly. The death bridge waits a configurable delay.
- Leaving Critical before the delay cancels the pending death.
- Checkpoint respawn resets Sanity to full and clears temporary state.
