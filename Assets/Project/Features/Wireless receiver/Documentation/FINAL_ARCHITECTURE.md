# Radio System v1.5 — Final Core Architecture

This version contains only the Radio System core.

It intentionally has:
- No Save System dependency
- No Checkpoint System
- No built-in Dialogue System
- No Don voice playback system

The radio exposes small public APIs and events so those systems can integrate from the outside.

---

## 1. Radio GameObject

Put these components on the same `Radio` GameObject:

```text
RadioController
RadioPower
RadioMonsterDetector
RadioMonsterRegistry
RadioSignalAudio
RadioCallReceiver
```

Audio children:

```text
Radio
├── BeepAudio
│   └── AudioSource
└── StaticAudio
    └── AudioSource
```

There is no `DonVoiceAudio` in this version.

---

## 2. Monster

Each detectable monster needs:

```text
Monster
├── RadioDetectableTarget
└── Collider
```

The detected collider must be on a layer included in:

```text
RadioMonsterDetector -> Detectable Layers
```

`RadioDetectableTarget.TargetId` should be unique and stable if future save/load restoration will be used.

---

## 3. Monster Detection Data Flow

```text
Monster Collider
        ↓
RadioMonsterDetector
        ↓
RadioMonsterRegistry
"Has this Target ID already been registered?"
        ↓
Signal Zone
Weak / Medium / Strong
        ↓
RadioSignalAudio
        ↓
Beep + Static
```

The Registration Radius is separate from the three signal zones.

Once a monster enters the Registration Radius:
- Its Target ID is added to `RadioMonsterRegistry`.
- It stops being a valid future signal target.
- Leaving and re-entering the detection range does not make it signal again unless the registry is cleared or restored without that ID.

---

## 4. Detection Ownership

`RadioMonsterDetector` is the single source of truth for:
- Detection Radius
- Weak / Medium boundary
- Medium / Strong boundary
- Registration Radius
- Detectable Layers
- Scan settings
- Stability / hysteresis
- Detection Gizmos
- Current tracked monster
- Current signal zone

`RadioSignalAudio` owns only audio behavior for the zone selected by the detector.

---

## 5. Don Call Event Data Flow

A call can originate from any external gameplay source:

```text
Story Event
Trigger Zone
Timeline
Quest
Puzzle
Door Event
Custom Script
        ↓
RadioCallTrigger.TriggerCall()
or
RadioController.ReceiveCall(callData)
        ↓
RadioCallReceiver
        ↓
On Call Received (RadioCallData)
        ↓
External Dialogue / Story System
```

The radio does not know:
- Dialogue lines
- Voice clips
- Subtitle content
- Player choices
- Branching logic

It only forwards a call token.

---

## 6. RadioController as the External Facade

Normal gameplay code should prefer:

```csharp
radioController.TogglePower();
radioController.PowerOn();
radioController.PowerOff();
radioController.ReceiveCall(callData);
```

This keeps external systems from becoming coupled to every internal radio component.

---

## 7. Future Save Integration

The radio has no Save System dependency.

A future global Save System can capture:

### RadioPower
```csharp
bool poweredOn = radioPower.IsPoweredOn;
```

and restore:

```csharp
radioPower.SetPoweredOn(poweredOn);
```

### RadioMonsterRegistry
Capture:

```csharp
string[] ids = registry.GetRegisteredIdsSnapshot();
```

Restore:

```csharp
registry.RestoreRegisteredIds(ids);
```

Dependency direction:

```text
Global Save System
        ↓
Radio public state / restore API
```

The Radio System never needs to know which save implementation is being used.

---

## 8. Story Progress Is Not Radio State

Whether a Don call has already happened, whether a conversation was completed, or which dialogue choice was selected belongs to the Story / Dialogue / Quest layer.

For example:

```text
DON_BUNKER_ENTRY_01 = completed
```

is not `RadioCallReceiver` state.

This separation keeps future Save, Dialogue, and Story systems independent and correctly scoped.

---

## 9. High-Level Dependency Map

```text
Player / Input
      ↓
RadioController
      ↓
RadioPower
```

```text
Monster Collider
      ↓
RadioMonsterDetector
      ↓
RadioMonsterRegistry
      ↓
RadioSignalAudio
```

```text
Story / Quest / Trigger / Timeline
      ↓
RadioController / RadioCallTrigger
      ↓
RadioCallReceiver
      ↓ event
External Dialogue System
```

```text
Future Global Save System
      ↓
RadioPower + RadioMonsterRegistry public API
```

The key rule is simple:

**The radio owns radio behavior. External systems integrate through public methods and events, without becoming dependencies of the radio core.**


---

## Optional Input Adapter

`RadioKeyboardInput` is an optional adapter and is not part of the Radio core state.

Dependency direction:

```text
Keyboard / Input Action / PlayerInput
            ↓
RadioKeyboardInput
            ↓
RadioController
            ↓
RadioPower
```

This preserves the rule that input requests radio actions, while radio logic does not depend on a specific input implementation.
