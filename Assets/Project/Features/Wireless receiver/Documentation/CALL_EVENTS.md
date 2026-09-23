# Don Calls as Events

The Radio System treats Don calls as incoming event tokens.

The radio does not own:
- Dialogue lines
- Voice clips
- Subtitles
- Choices
- Conversation branching
- Story progression

Those responsibilities belong to an external Dialogue / Story System.

---

## 1. Create a Call Asset

In the Project window:

```text
Create
-> Horror Game
-> Radio
-> Call Event
```

Example:

```text
Call Id:      DON_BUNKER_ENTRY_01
Display Name: Don - Bunker Entry
Note:         Starts the bunker conversation in the Dialogue System.
```

`RadioCallData` intentionally contains no `AudioClip` and no dialogue text.

The important integration value is:

```csharp
callData.CallId
```

The external Dialogue System can use this ID to select its own conversation data.

---

## 2. Trigger a Call Directly from Code

The preferred external entry point is:

```csharp
radioController.ReceiveCall(donCallData);
```

Example:

```csharp
using UnityEngine;
using HorrorGame.RadioSystem.Core;
using HorrorGame.RadioSystem.Calls;

public sealed class StoryEventExample : MonoBehaviour
{
    [SerializeField] private RadioController radioController;
    [SerializeField] private RadioCallData donCallData;

    public void FireStoryEvent()
    {
        radioController.ReceiveCall(donCallData);
    }
}
```

Data flow:

```text
Story Event
    ↓
RadioController.ReceiveCall(...)
    ↓
RadioCallReceiver
    ↓
On Call Received
    ↓
External Dialogue System
```

---

## 3. Trigger a Call from Any UnityEvent

Use `RadioCallTrigger` when an external UnityEvent needs a simple no-argument method.

Setup:
- Put `RadioCallTrigger` on the event GameObject.
- Assign the player's `RadioController`.
- Assign the desired `RadioCallData`.
- From any UnityEvent, call `RadioCallTrigger.TriggerCall()`.

Example sources:
- Door opened
- Puzzle completed
- Item collected
- Quest state changed
- Timeline Signal
- Animation Event bridge
- Custom interaction event

---

## 4. Trigger a Call from an Enter Zone

Create a GameObject with:
- `Collider`
- `RadioCallTrigger`

Collider:
```text
Is Trigger = true
```

RadioCallTrigger:
```text
Trigger On Enter = true
Entering Layers = Player
Trigger Once = true
```

Also assign:
- `Radio` -> player's `RadioController`
- `Call` -> desired `RadioCallData`

Data flow:

```text
Player enters trigger
        ↓
RadioCallTrigger
        ↓
RadioController
        ↓
RadioCallReceiver
        ↓
On Call Received
```

---

## 5. Connect to a Future Dialogue System through the Inspector

`RadioCallReceiver` exposes:

```text
Event Output
-> On Call Received (RadioCallData)
```

Your external Dialogue System can expose a method such as:

```csharp
public void StartRadioDialogue(RadioCallData data)
{
    StartConversationById(data.CallId);
}
```

Connect that method to `On Call Received` in the Inspector.

The Dialogue System can then use:

```csharp
data.CallId
```

to start:
- Voice playback
- Subtitle text
- Dialogue choices
- Conversation branching
- Story progression

None of those features need to exist inside the Radio System.

---

## 6. Connect to a Future Dialogue System through C# Events

`RadioCallReceiver` also exposes standard C# events:

```csharp
CallReceived
CallQueued
CallIgnored
```

Example:

```csharp
using UnityEngine;
using HorrorGame.RadioSystem.Calls;

public sealed class DialogueRadioBridge : MonoBehaviour
{
    [SerializeField] private RadioCallReceiver receiver;

    private void OnEnable()
    {
        receiver.CallReceived += HandleCall;
    }

    private void OnDisable()
    {
        receiver.CallReceived -= HandleCall;
    }

    private void HandleCall(RadioCallData data)
    {
        Debug.Log($"Start conversation for: {data.CallId}");

        // Forward data.CallId to the real Dialogue System.
    }
}
```

---

## 7. Powered-Off Policy

`RadioCallReceiver` supports three policies.

### Queue Until Powered On
If a call arrives while the radio is off:
- Store the call.
- Fire `CallQueued` / `On Call Queued`.
- Automatically dispatch queued calls when the radio is powered on.

This is the default policy.

### Ignore While Powered Off
If a call arrives while the radio is off:
- Do not dispatch it.
- Fire `CallIgnored` / `On Call Ignored`.

### Receive Even While Powered Off
Dispatch the incoming call event even when the radio is off.

---

## 8. Queue Control

You can manually flush queued calls:

```csharp
radioCallReceiver.FlushQueuedCalls();
```

You can clear queued calls:

```csharp
radioCallReceiver.ClearQueuedCalls();
```

You can check how many calls are waiting:

```csharp
int count = radioCallReceiver.QueuedCallCount;
```

---

## 9. Important Story Progress Rule

The Radio System does not decide whether a call has already been completed in the story.

For example, remembering that:

```text
DON_BUNKER_ENTRY_01 was already completed
```

belongs to the future Story / Dialogue / Quest progression system.

The Radio System only:
1. Receives a `RadioCallData` token.
2. Applies the powered-off policy.
3. Emits an event to external systems.
