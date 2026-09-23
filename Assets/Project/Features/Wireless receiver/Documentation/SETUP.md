# Radio System v1.5 — Setup & Integration Guide

This document is the practical setup guide for the Radio System.

The core package is intentionally independent from:
- Save / Load systems
- Checkpoints
- Dialogue systems
- Quest systems
- Timeline
- Player input implementations

External systems communicate with the radio through a small public API, while the radio remains responsible only for its own state, monster detection, signal audio, and incoming call events.

---

## 1. Recommended Scene Hierarchy

Use a hierarchy similar to this:

```text
Player
└── Radio
    ├── RadioController
    ├── RadioPower
    ├── RadioMonsterDetector
    ├── RadioMonsterRegistry
    ├── RadioSignalAudio
    ├── RadioCallReceiver
    │
    ├── BeepAudio
    │   └── AudioSource
    │
    └── StaticAudio
        └── AudioSource

Monster_01
├── RadioDetectableTarget
└── Collider

Monster_02
├── RadioDetectableTarget
└── Collider

Optional Story Call Zone
├── Collider (Is Trigger = true)
└── RadioCallTrigger
```

The `Radio` can be a child of the player, the hand rig, or another player-owned object. The detection ranges are centered on the `Detection Origin` assigned in `RadioMonsterDetector`.

---

## 2. Radio GameObject — Required Components

Put all of the following components on the same `Radio` GameObject:

### RadioController
Purpose:
- Main external facade for the radio.
- Player, story, quest, Timeline, or other gameplay scripts should normally communicate with this component instead of reaching into internal radio subsystems.

Public commands:
```csharp
radioController.TogglePower();
radioController.PowerOn();
radioController.PowerOff();
radioController.ReceiveCall(callData);
```

References:
- `Power` -> `RadioPower` on the same GameObject.
- `Call Receiver` -> `RadioCallReceiver` on the same GameObject.

These references are auto-assigned when possible.

---

### RadioPower
Purpose:
- Owns only the radio ON / OFF state.

Important setting:
- `Start Powered On` -> determines the initial state when the scene starts.

Inspector events:
- `On Powered On`
- `On Powered Off`

Public API:
```csharp
bool isOn = radioPower.IsPoweredOn;

radioPower.TogglePower();
radioPower.PowerOn();
radioPower.PowerOff();
radioPower.SetPoweredOn(true);
radioPower.SetPoweredOn(false);
```

`SetPoweredOn(bool)` is also the restore hook intended for a future global Save System.

---

### RadioMonsterDetector
Purpose:
- The single source of truth for monster scanning and all detection / zone ranges.
- It decides which unregistered monster is currently tracked.
- It registers a monster when it reaches the Registration Radius.
- It outputs the current signal zone: Weak, Medium, Strong, or None.

Required references:
- `Power` -> `RadioPower` on the Radio.
- `Registry` -> `RadioMonsterRegistry` on the Radio.
- `Detection Origin` -> normally the Radio transform itself.

If `Detection Origin` is left unassigned, the component uses its own transform.

#### Detection & Zone Ranges

Example configuration:

```text
20m  Detection Radius
 │
 │  WEAK
 │
14m  Weak / Medium Boundary
 │
 │  MEDIUM
 │
 9m  Medium / Strong Boundary
 │
 │  STRONG
 │
 6m  Registration Radius
 │
 ▼
Monster is registered
```

The Registration Radius is separate from the three signal zones.

Recommended starting values:
- `Detection Radius` = 20
- `Weak / Medium Boundary` = 14
- `Medium / Strong Boundary` = 9
- `Registration Radius` = 6

#### Detection Filter
- `Detectable Layers` -> must include the layer used by monster colliders.
- `Scan Interval Seconds` -> how often the detector scans.
- `Collider Buffer Size` -> maximum overlap results stored per scan.
- `Trigger Interaction` -> determines whether trigger colliders can be detected.

#### Stability
- `Detection Exit Padding` -> prevents signal flicker at the outer detection edge.
- `Zone Hysteresis` -> prevents rapid Weak/Medium/Strong switching when a monster sits directly on a boundary.

#### Scene Gizmos
Enable:
- `Draw Gizmos`

Optional:
- `Draw Only When Selected`
- `Draw Labels When Selected`
- `Draw Current Target Line`

The Scene view shows the detection, zone, and registration boundaries.

---

### RadioMonsterRegistry
Purpose:
- Stores the unique IDs of monsters that have already been registered.
- Registered monsters are ignored by future detection.

Important:
- The live gameplay collection is internal.
- Runtime IDs can be displayed in the custom Inspector for debugging.

Debug setting:
- `Show Runtime Debug = ON` while developing.
- Set it to `OFF` when you no longer need the runtime registry display.

Useful public API:
```csharp
bool registered = registry.IsRegistered("MONSTER_01");

string[] ids = registry.GetRegisteredIdsSnapshot();

registry.RestoreRegisteredIds(ids);

registry.ClearRegistry();
```

Save systems should use `GetRegisteredIdsSnapshot()` and `RestoreRegisteredIds(...)` instead of modifying internal data directly.

---

### RadioSignalAudio
Purpose:
- Owns only monster detection audio.
- It does not scan for monsters.
- It does not contain detection ranges.
- It does not play Don dialogue.

Required references:
- `Power` -> `RadioPower`.
- `Detector` -> `RadioMonsterDetector`.

#### Beep Audio
Assign:
- `Beep Source` -> `BeepAudio` child `AudioSource`.
- `Beep Clip` -> the beep AudioClip.
- `Beep Pitch` -> global beep pitch.

#### Static Audio
Assign:
- `Static Source` -> `StaticAudio` child `AudioSource`.
- `Static Loop` -> looping static AudioClip.
- `Static Pitch` -> fixed static pitch.
- `Static Fade Seconds` -> fade time when static volume changes.

The static sound is a continuous loop. Its volume changes per zone; it does not speed up like the beep.

#### Per-Zone Audio
Each signal zone contains:
- `Beep Volume`
- `Beep Interval Seconds`
- `Static Volume`

Example starting values:

```text
Weak
- Beep Volume: 0.15
- Beep Interval: 3.00
- Static Volume: 0.00

Medium
- Beep Volume: 0.45
- Beep Interval: 1.50
- Static Volume: 0.05

Strong
- Beep Volume: 0.85
- Beep Interval: 0.55
- Static Volume: 0.15
```

---

### RadioCallReceiver
Purpose:
- Receives an incoming `RadioCallData` event token.
- Applies the powered-off policy.
- Emits call events to external systems.
- It does NOT contain dialogue text, voice playback, subtitles, choices, or story progression.

Required reference:
- `Power` -> `RadioPower` on the same GameObject.

Powered Off Policy:
- `Queue Until Powered On` -> store calls while the radio is off, then dispatch them when powered on.
- `Ignore While Powered Off` -> discard calls received while the radio is off.
- `Receive Even While Powered Off` -> dispatch the event even while the radio is off.

Event outputs:
- `On Call Received (RadioCallData)`
- `On Call Queued (RadioCallData)`
- `On Call Ignored (RadioCallData)`

The default policy is `Queue Until Powered On`.

---

## 3. Audio Child Objects

Create two child GameObjects under the Radio.

### BeepAudio
Add:
- `AudioSource`

Then assign that AudioSource to:
```text
RadioSignalAudio -> Beep Source
```

Also assign the beep AudioClip to:
```text
RadioSignalAudio -> Beep Clip
```

The radio script configures the beep AudioSource as non-looping and disables Play On Awake.

### StaticAudio
Add:
- `AudioSource`

Then assign it to:
```text
RadioSignalAudio -> Static Source
```

Assign the looping static clip to:
```text
RadioSignalAudio -> Static Loop
```

The script configures the static AudioSource as looping and disables Play On Awake.

---

## 4. Monster Setup

Put `RadioDetectableTarget` on the monster root GameObject.

Example:

```text
Monster_01
├── RadioDetectableTarget
├── AI
├── Animator
└── Body
    └── Collider
```

### RadioDetectableTarget
Set:
- `Target Id` -> a unique, persistent ID.

Examples:
```text
MONSTER_HALLWAY_01
MONSTER_BASEMENT_02
DON_CREATURE_A
```

Do not intentionally reuse the same ID for two different persistent monsters.

The ID should remain stable between sessions if you plan to restore the registry from a future Save System.

If no ID is assigned, the component can generate a runtime-only fallback ID, but that fallback is not suitable for persistent save/load restoration.

### Monster Collider Layer
The collider detected by the radio must be on a layer included in:

```text
RadioMonsterDetector -> Detectable Layers
```

Example:
```text
Monster Collider Layer = Monster
Detectable Layers       = Monster
```

If the collider is on a child GameObject, that child's layer must still be included in the detector mask.

The detector finds `RadioDetectableTarget` with `GetComponentInParent`, so the marker can remain on the monster root while colliders live on children.

---

---

## 5. Keyboard Power Toggle

Keyboard support is provided by an optional adapter so the Radio core remains independent from the project's input architecture.

Add this component to the `Radio` GameObject:

```text
Radio
├── RadioController
├── RadioPower
├── RadioMonsterDetector
├── RadioMonsterRegistry
├── RadioSignalAudio
├── RadioCallReceiver
└── RadioKeyboardInput   <- Optional
```

### Direct Keyboard Mode

In `RadioKeyboardInput`:

```text
Radio                         -> RadioController on the same GameObject
Enable Direct Keyboard Shortcut -> ON
Toggle Key                    -> R (or any KeyCode you choose)
```

Default key:

```text
R
```

At runtime:

```text
Press R
   ↓
RadioKeyboardInput
   ↓
RadioController.TogglePower()
   ↓
RadioPower
   ↓
ON / OFF
```

Direct keyboard polling works when Unity's:

```text
Project Settings
-> Player
-> Active Input Handling
```

is set to either:

```text
Input Manager (Old)
```

or:

```text
Both
```

### New Input System Only

If the project uses only the New Input System, keep:

```text
Enable Direct Keyboard Shortcut = OFF
```

Create an Input Action such as:

```text
RadioToggle
Binding: <Keyboard>/r
```

Then connect the action / `PlayerInput` UnityEvent to:

```text
RadioKeyboardInput.ToggleRadio()
```

The input adapter also exposes:

```csharp
radioKeyboardInput.ToggleRadio();
radioKeyboardInput.PowerOn();
radioKeyboardInput.PowerOff();
```

This means the same Radio package can be driven by:
- Direct keyboard input
- Unity New Input System
- Existing PlayerInputReader scripts
- UI buttons
- Debug tools
- Any external gameplay script

The input component only requests power changes. It does not contain radio state or detection logic.

---

## 7. Player / Input Integration

The radio package does not depend on Unity's old Input Manager or the new Input System.

Your existing player input code should call the public `RadioController` API.

Example:

```csharp
using UnityEngine;
using HorrorGame.RadioSystem.Core;

public sealed class PlayerRadioInput : MonoBehaviour
{
    [SerializeField] private RadioController radio;

    public void OnRadioButtonPressed()
    {
        radio.TogglePower();
    }
}
```

You can also explicitly control the state:

```csharp
radio.PowerOn();
radio.PowerOff();
```

Recommended rule:
- External gameplay systems talk to `RadioController`.
- Access lower-level components directly only when the responsibility genuinely belongs to that subsystem, such as Save/Load restoring the registry.

---

## 7. Creating a Don Call Event Asset

Create a call token from:

```text
Project
-> Create
-> Horror Game
-> Radio
-> Call Event
```

Example asset:

```text
Call Id:      DON_BUNKER_ENTRY_01
Display Name: Don - Bunker Entry
Note:         Starts the bunker conversation in the Dialogue System.
```

`RadioCallData` intentionally contains no:
- AudioClip
- Dialogue lines
- Subtitle text
- Player choices

Those belong to the external Dialogue / Story System.

---

## 8. Triggering a Call from an External Script

The preferred external entry point is:

```csharp
radioController.ReceiveCall(callData);
```

Example:

```csharp
using UnityEngine;
using HorrorGame.RadioSystem.Core;
using HorrorGame.RadioSystem.Calls;

public sealed class BunkerStoryEvent : MonoBehaviour
{
    [SerializeField] private RadioController radio;
    [SerializeField] private RadioCallData bunkerCall;

    public void TriggerBunkerEvent()
    {
        radio.ReceiveCall(bunkerCall);
    }
}
```

This can be called by:
- Story logic
- Quest logic
- Timeline
- Animation Events
- Puzzle completion
- Door events
- Custom interaction systems

---

## 9. Triggering a Call from a UnityEvent

Use `RadioCallTrigger` when you want a no-argument method that is easy to connect from the Inspector.

Put `RadioCallTrigger` on any event GameObject and assign:
- `Radio` -> the player's `RadioController`.
- `Call` -> the desired `RadioCallData`.
- `Trigger Once` -> enable if the event should only fire once.

Then connect any UnityEvent to:

```text
RadioCallTrigger -> TriggerCall()
```

Example:

```text
Door.Opened
    ↓
RadioCallTrigger.TriggerCall()
    ↓
RadioController.ReceiveCall(...)
    ↓
RadioCallReceiver
    ↓
On Call Received
```

---

## 10. Triggering a Call from an Enter Zone

Create a GameObject such as:

```text
DonCallZone_Bunker
├── Collider
└── RadioCallTrigger
```

Collider:
- `Is Trigger = true`

RadioCallTrigger:
- `Radio` -> player's `RadioController`
- `Call` -> the desired `RadioCallData`
- `Trigger Once = true`
- `Trigger On Enter = true`
- `Entering Layers = Player`

Data flow:

```text
Player enters zone
        ↓
RadioCallTrigger
        ↓
RadioController
        ↓
RadioCallReceiver
        ↓
On Call Received (RadioCallData)
        ↓
External Dialogue System
```

---

## 11. Receiving Calls in a Future Dialogue System — Inspector Event

Create a public method on your external Dialogue System:

```csharp
using UnityEngine;
using HorrorGame.RadioSystem.Calls;

public sealed class DialogueSystem : MonoBehaviour
{
    public void StartRadioDialogue(RadioCallData call)
    {
        Debug.Log($"Start radio dialogue: {call.CallId}");

        // Example:
        // Find your dialogue asset / conversation by call.CallId.
        // Start subtitles, voice playback, choices, story progression, etc.
    }
}
```

Then in:

```text
RadioCallReceiver
-> Event Output
-> On Call Received
```

connect the Dialogue System method:

```text
DialogueSystem.StartRadioDialogue(RadioCallData)
```

The Dialogue System owns all dialogue behavior. The radio only forwards the call token.

---

## 12. Receiving Calls in a Future Dialogue System — C# Event

You can also subscribe in code:

```csharp
using UnityEngine;
using HorrorGame.RadioSystem.Calls;

public sealed class RadioDialogueBridge : MonoBehaviour
{
    [SerializeField] private RadioCallReceiver receiver;

    private void OnEnable()
    {
        receiver.CallReceived += HandleCallReceived;
    }

    private void OnDisable()
    {
        receiver.CallReceived -= HandleCallReceived;
    }

    private void HandleCallReceived(RadioCallData call)
    {
        Debug.Log($"Received radio call: {call.CallId}");

        // Forward call.CallId to your real Dialogue / Story System.
    }
}
```

This is useful when the dialogue system is code-driven instead of Inspector-driven.

---

## 13. Future Save System Integration

The Radio System contains no Save System dependency.

A future global Save System can read the radio state and restore it through public APIs.

Recommended radio save data:

```csharp
[System.Serializable]
public sealed class RadioSaveData
{
    public bool poweredOn;
    public string[] registeredMonsterIds;
}
```

### Capture

```csharp
using HorrorGame.RadioSystem.Core;
using HorrorGame.RadioSystem.Detection;

public RadioSaveData CaptureRadio(
    RadioPower radioPower,
    RadioMonsterRegistry registry)
{
    return new RadioSaveData
    {
        poweredOn = radioPower.IsPoweredOn,
        registeredMonsterIds = registry.GetRegisteredIdsSnapshot()
    };
}
```

### Restore

```csharp
public void RestoreRadio(
    RadioSaveData data,
    RadioPower radioPower,
    RadioMonsterRegistry registry)
{
    if (data == null)
        return;

    radioPower.SetPoweredOn(data.poweredOn);
    registry.RestoreRegisteredIds(data.registeredMonsterIds);
}
```

The important dependency direction is:

```text
Global Save System
      ↓
Reads / restores Radio public state
      ↓
RadioPower + RadioMonsterRegistry
```

NOT:

```text
Radio
      ↓
Depends on a specific Save System
```

This keeps the Radio System reusable and independent.

---

## 14. Save Integration Example as a Bridge Component

If your Save System works with dedicated adapters / participants, create an external bridge:

```csharp
using UnityEngine;
using HorrorGame.RadioSystem.Core;
using HorrorGame.RadioSystem.Detection;

public sealed class RadioSaveBridge : MonoBehaviour
{
    [SerializeField] private RadioPower power;
    [SerializeField] private RadioMonsterRegistry registry;

    public RadioSaveData Capture()
    {
        return new RadioSaveData
        {
            poweredOn = power.IsPoweredOn,
            registeredMonsterIds = registry.GetRegisteredIdsSnapshot()
        };
    }

    public void Restore(RadioSaveData data)
    {
        if (data == null)
            return;

        power.SetPoweredOn(data.poweredOn);
        registry.RestoreRegisteredIds(data.registeredMonsterIds);
    }
}
```

This bridge belongs to your Save System layer, not to the Radio core package.

---

## 15. What Should Story Progress Save?

The Radio System stores monster registration state, but it does not decide whether a Don call has already happened in the story.

For example:

```text
DON_BUNKER_ENTRY_01 already completed
DON_GENERATOR_WARNING_01 already completed
```

That is Story / Quest / Dialogue progression and should be saved by the system that owns story progression.

`RadioCallReceiver` only receives and forwards incoming call events.

---

## 16. Useful Public Commands Reference

### RadioController
```csharp
radioController.TogglePower();
radioController.PowerOn();
radioController.PowerOff();
radioController.ReceiveCall(callData);

bool isOn = radioController.IsPoweredOn;
RadioPower power = radioController.Power;
RadioCallReceiver receiver = radioController.CallReceiver;
```

### RadioPower
```csharp
bool isOn = radioPower.IsPoweredOn;

radioPower.TogglePower();
radioPower.PowerOn();
radioPower.PowerOff();
radioPower.SetPoweredOn(true);
```

C# event:
```csharp
radioPower.PowerChanged += OnPowerChanged;
radioPower.PowerChanged -= OnPowerChanged;
```

### RadioMonsterRegistry
```csharp
bool exists = registry.IsRegistered("MONSTER_01");

bool added = registry.Register("MONSTER_01");
bool removed = registry.Unregister("MONSTER_01");

string[] snapshot = registry.GetRegisteredIdsSnapshot();
registry.RestoreRegisteredIds(snapshot);
registry.ClearRegistry();
```

C# event:
```csharp
registry.RegistryChanged += OnRegistryChanged;
registry.RegistryChanged -= OnRegistryChanged;
```

### RadioMonsterDetector
Read-only runtime state:
```csharp
var target = detector.CurrentTarget;
float distance = detector.CurrentDistance;
var zone = detector.CurrentZone;
float normalizedStrength = detector.CurrentStrength;
```

C# events:
```csharp
detector.ZoneChanged += OnZoneChanged;
detector.TargetRegistered += OnTargetRegistered;
detector.SignalLost += OnSignalLost;
```

### RadioCallReceiver
```csharp
receiver.ReceiveCall(callData);
receiver.FlushQueuedCalls();
receiver.ClearQueuedCalls();

int queuedCount = receiver.QueuedCallCount;
```

C# events:
```csharp
receiver.CallReceived += OnCallReceived;
receiver.CallQueued += OnCallQueued;
receiver.CallIgnored += OnCallIgnored;
```

### RadioCallTrigger
```csharp
callTrigger.TriggerCall();
callTrigger.ResetTrigger();

bool fired = callTrigger.HasTriggered;
```

---

## 17. Recommended Dependency Rules

Keep these rules as the project grows:

```text
Player/Input
    ↓
RadioController
```

```text
Story / Quest / Timeline
    ↓
RadioController.ReceiveCall(...)
or
RadioCallTrigger.TriggerCall()
```

```text
RadioCallReceiver
    ↓ event only
Dialogue / Story System
```

```text
Global Save System
    ↓
RadioPower + RadioMonsterRegistry public restore API
```

Avoid making:
- Radio depend on Save System
- Radio depend on Dialogue System
- Dialogue System modify detector internals
- Player Input directly manage every radio subsystem

This keeps responsibilities clear and makes future systems much easier to replace or expand.

---

## 18. Quick Final Checklist

### Radio
- [ ] `RadioController`
- [ ] `RadioPower`
- [ ] `RadioMonsterDetector`
- [ ] `RadioMonsterRegistry`
- [ ] `RadioSignalAudio`
- [ ] `RadioCallReceiver`
- [ ] `BeepAudio` child with `AudioSource`
- [ ] `StaticAudio` child with `AudioSource`
- [ ] Beep and Static references assigned
- [ ] Detectable Layers configured
- [ ] Gizmos enabled if needed

### Every Detectable Monster
- [ ] `RadioDetectableTarget`
- [ ] Unique persistent `Target Id`
- [ ] Collider
- [ ] Collider layer included in `Detectable Layers`

### Optional Don Call Trigger
- [ ] `RadioCallTrigger`
- [ ] `RadioController` assigned
- [ ] `RadioCallData` assigned
- [ ] Trigger settings configured if using a physical zone

### Future Dialogue Integration
- [ ] Listen to `On Call Received` or `CallReceived`
- [ ] Use `RadioCallData.CallId` to select the real conversation

### Future Save Integration
- [ ] Save `RadioPower.IsPoweredOn`
- [ ] Save `RadioMonsterRegistry.GetRegisteredIdsSnapshot()`
- [ ] Restore with `SetPoweredOn(...)`
- [ ] Restore with `RestoreRegisteredIds(...)`
