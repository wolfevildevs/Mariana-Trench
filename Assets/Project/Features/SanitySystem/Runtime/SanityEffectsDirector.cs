using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Game.Sanity;

namespace Game.Sanity.Effects
{
    [DefaultExecutionOrder(10000)]
    public sealed class SanityEffectsDirector : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private SanityController sanityController;
        [SerializeField] private PhobiaController phobiaController;
        [SerializeField] private Transform playerTransform;
        [Tooltip("Optional and read-only. Used only to detect whether the player is looking at a hallucination. This system never changes camera position, rotation, FOV, or controller state.")]
        [SerializeField] private Camera viewCamera;

        [Header("Volume / Post Processing Scene Target")]
        [Tooltip("Drag the Volume/PostProcessVolume Component from the scene. The actual profile asset lives inside each ScriptableObject profile.")]
        [SerializeField] private Component volumeComponent;


        [Header("State Profile Assets")]
        [SerializeField] private SanityEffectsProfile stableProfile;
        [SerializeField] private SanityEffectsProfile distortedProfile;
        [SerializeField] private SanityEffectsProfile panicProfile;
        [SerializeField] private SanityEffectsProfile criticalProfile;

        [Header("Overlay Profile Assets")]
        [SerializeField] private bool enableInstantChangeEffects = true;
        [SerializeField] private SanityEffectsProfile instantDrainProfile;
        [SerializeField] private SanityEffectsProfile instantRecoveryProfile;
        [SerializeField] private bool enablePhobiaEffects = true;
        [SerializeField] private SanityEffectsProfile phobiaAttackProfile;
        [SerializeField] private SanityEffectsProfile phobiaRecoveryProfile;

        [Header("Default Hallucination Anchors")]
        [SerializeField] private List<Transform> defaultHallucinationAnchors = new List<Transform>();

        [Header("Scene Event Bindings")]
        [Tooltip("Profiles store event names. Bind those names here to scene UnityEvents.")]
        [SerializeField] private List<SanityEventBinding> eventBindings = new List<SanityEventBinding>();

        [Header("Optional Scene Bindings")]
        [SerializeField] private List<SanityAudioSourceBinding> audioSourceBindings = new List<SanityAudioSourceBinding>();
        [SerializeField] private List<SanityTransformGroupBinding> transformGroupBindings = new List<SanityTransformGroupBinding>();

        private readonly List<StateSession> _sessions = new List<StateSession>();
        private readonly Dictionary<GameObject, Queue<GameObject>> _hallucinationPools = new Dictionary<GameObject, Queue<GameObject>>();
        private readonly Dictionary<string, SanityEffectRuntimeBase> _exclusiveGroups = new Dictionary<string, SanityEffectRuntimeBase>();
        private readonly HashSet<string> _warnedMissingEventBindings = new HashSet<string>();
        private Transform _poolRoot;
        private StateSession _currentSession;
        private StateSession _phobiaSession;
        private StateSession _phobiaRecoverySession;
        private bool _subscribed;


        public SanityController Controller { get { return sanityController; } }
        public Transform PlayerTransform { get { return playerTransform != null ? playerTransform : transform; } }
        public Camera ViewCamera { get { return viewCamera; } }
        public Component VolumeComponent { get { return volumeComponent; } }
        public float NormalizedSanity { get { return sanityController != null ? sanityController.NormalizedSanity : 1f; } }

        private sealed class StateSession
        {
            public SanityEffectsProfile profile;
            public readonly List<SanityEffectRuntimeBase> runtimes = new List<SanityEffectRuntimeBase>();
            public float elapsed;
            public bool active;
            public bool fullyActiveFired;
            public bool autoDeactivateWhenEmpty;
        }

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void Start()
        {
            if (sanityController != null && _currentSession == null)
            {
                EnterState(sanityController.CurrentLevel);
            }
        }

        private void OnDisable()
        {
            Unsubscribe();
            StopAllEffectsImmediate();
        }

        private void Update()
        {

            float deltaTime = Time.deltaTime;

            for (int i = _sessions.Count - 1; i >= 0; i--)
            {
                StateSession session = _sessions[i];
                session.elapsed += deltaTime;

                if (session.active && session.profile != null &&
                    session.profile.HasProfileAddon(SanityProfileAddon.AutoStopDuration) &&
                    session.elapsed >= Mathf.Max(0.01f, session.profile.profileDuration))
                {
                    EndSession(session);
                }

                if (session.active && session.profile != null &&
                    session.profile.HasProfileAddon(SanityProfileAddon.FullyActiveEvents) &&
                    !session.fullyActiveFired &&
                    session.elapsed >= Mathf.Max(0f, session.profile.fullyActiveDelay))
                {
                    session.fullyActiveFired = true;
                    InvokeEventKeys(session.profile.onFullyActiveEvents);
                }

                for (int r = session.runtimes.Count - 1; r >= 0; r--)
                {
                    SanityEffectRuntimeBase runtime = session.runtimes[r];
                    runtime.Tick(deltaTime);
                    if (runtime.IsFinished)
                    {
                        session.runtimes.RemoveAt(r);
                    }
                }

                if (session.active && session.autoDeactivateWhenEmpty && session.runtimes.Count == 0)
                {
                    EndSession(session);
                }

                if (!session.active && session.runtimes.Count == 0)
                {
                    if (_phobiaSession == session) _phobiaSession = null;
                    if (_phobiaRecoverySession == session) _phobiaRecoverySession = null;
                    _sessions.RemoveAt(i);
                }
            }
        }


        public void ForceStateForEffects(SanityLevel state)
        {
            ExitCurrentState();
            EnterState(state);
        }

        public void StopAllEffectsImmediate()
        {
            for (int i = 0; i < _sessions.Count; i++)
            {
                StateSession session = _sessions[i];

                if (session.active && session.profile != null &&
                    session.profile.HasProfileAddon(SanityProfileAddon.OnExitEvents))
                {
                    InvokeEventKeys(session.profile.onExitEvents);
                }

                session.active = false;
                for (int r = 0; r < session.runtimes.Count; r++)
                {
                    session.runtimes[r].ForceStopImmediate();
                }
            }

            _sessions.Clear();
            _exclusiveGroups.Clear();
            _currentSession = null;
            _phobiaSession = null;
            _phobiaRecoverySession = null;
        }

        internal void InvokeEventKeys(IList<string> keys)
        {
            if (keys == null)
            {
                return;
            }

            for (int k = 0; k < keys.Count; k++)
            {
                string key = keys[k];
                if (string.IsNullOrWhiteSpace(key))
                {
                    continue;
                }

                key = key.Trim();
                bool found = false;

                for (int i = 0; i < eventBindings.Count; i++)
                {
                    SanityEventBinding binding = eventBindings[i];
                    if (binding != null && string.Equals(binding.id, key, System.StringComparison.Ordinal))
                    {
                        found = true;
                        if (binding.onInvoke != null)
                        {
                            binding.onInvoke.Invoke();
                        }
                    }
                }

                if (!found && _warnedMissingEventBindings.Add(key))
                {
                    Debug.LogWarning("SanityEffectsDirector: No Event Binding found for key '" + key + "'.", this);
                }
            }
        }

        internal AudioSource ResolveAudioSource(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            for (int i = 0; i < audioSourceBindings.Count; i++)
            {
                SanityAudioSourceBinding b = audioSourceBindings[i];
                if (b != null && string.Equals(b.id, id.Trim(), System.StringComparison.Ordinal)) return b.source;
            }
            return null;
        }




        internal IList<Transform> ResolveTransformGroup(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return defaultHallucinationAnchors;
            for (int i = 0; i < transformGroupBindings.Count; i++)
            {
                SanityTransformGroupBinding b = transformGroupBindings[i];
                if (b != null && string.Equals(b.id, id.Trim(), System.StringComparison.Ordinal)) return b.transforms;
            }
            return defaultHallucinationAnchors;
        }

        internal GameObject SpawnPooledHallucination(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (prefab == null) return null;

            Queue<GameObject> pool;
            if (!_hallucinationPools.TryGetValue(prefab, out pool))
            {
                pool = new Queue<GameObject>();
                _hallucinationPools.Add(prefab, pool);
            }

            GameObject instance = null;
            while (pool.Count > 0 && instance == null)
            {
                instance = pool.Dequeue();
            }

            if (instance == null)
            {
                instance = Instantiate(prefab);
            }

            instance.transform.SetParent(null);
            instance.transform.SetPositionAndRotation(position, rotation);
            instance.SetActive(true);
            return instance;
        }

        internal void ReleasePooledHallucinationAfter(GameObject prefab, GameObject instance, float delay)
        {
            if (instance != null)
            {
                StartCoroutine(ReleaseHallucinationRoutine(prefab, instance, Mathf.Max(0f, delay)));
            }
        }

        private IEnumerator ReleaseHallucinationRoutine(GameObject prefab, GameObject instance, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            if (instance != null) ReleasePooledHallucination(prefab, instance);
        }

        internal void ReleasePooledHallucination(GameObject prefab, GameObject instance)
        {
            if (instance == null) return;
            if (prefab == null)
            {
                Destroy(instance);
                return;
            }

            if (_poolRoot == null)
            {
                GameObject root = new GameObject("SanityHallucinationPool");
                root.transform.SetParent(transform, false);
                _poolRoot = root.transform;
            }

            Queue<GameObject> pool;
            if (!_hallucinationPools.TryGetValue(prefab, out pool))
            {
                pool = new Queue<GameObject>();
                _hallucinationPools.Add(prefab, pool);
            }

            instance.SetActive(false);
            instance.transform.SetParent(_poolRoot, false);
            pool.Enqueue(instance);
        }

        internal bool TryAcquireExclusiveGroup(SanityEffectRuntimeBase runtime, SanityEffectCommonSettings effectSettings)
        {
            if (runtime == null || effectSettings == null) return true;

            string group = effectSettings.EffectiveExclusiveGroup;
            if (string.IsNullOrEmpty(group)) return true;
            SanityEffectRuntimeBase existing;

            if (!_exclusiveGroups.TryGetValue(group, out existing) || existing == null || existing.IsFinished)
            {
                _exclusiveGroups[group] = runtime;
                return true;
            }

            if (existing == runtime) return true;

            if (effectSettings.EffectivePriority >= existing.Priority)
            {
                existing.ForceStopImmediate();
                _exclusiveGroups[group] = runtime;
                return true;
            }

            return false;
        }

        internal void ReleaseExclusiveGroup(SanityEffectRuntimeBase runtime, SanityEffectCommonSettings effectSettings)
        {
            if (runtime == null || effectSettings == null) return;

            string group = effectSettings.EffectiveExclusiveGroup;
            if (string.IsNullOrEmpty(group)) return;
            SanityEffectRuntimeBase current;
            if (_exclusiveGroups.TryGetValue(group, out current) && current == runtime)
            {
                _exclusiveGroups.Remove(group);
            }
        }


        private void ResolveReferences()
        {
            if (sanityController == null) sanityController = GetComponentInParent<SanityController>();
            if (phobiaController == null) phobiaController = GetComponentInParent<PhobiaController>();
            if (playerTransform == null && sanityController != null) playerTransform = sanityController.transform;
            if (viewCamera == null) viewCamera = Camera.main;
        }

        private void Subscribe()
        {
            if (_subscribed || sanityController == null) return;

            sanityController.LevelChanged += HandleLevelChanged;
            sanityController.InstantChangeApplied += HandleInstantChange;

            if (phobiaController != null)
            {
                phobiaController.PhobiaAttackStarted += HandlePhobiaStarted;
                phobiaController.PhobiaAttackEnded += HandlePhobiaEnded;
            }

            _subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_subscribed || sanityController == null) return;

            sanityController.LevelChanged -= HandleLevelChanged;
            sanityController.InstantChangeApplied -= HandleInstantChange;

            if (phobiaController != null)
            {
                phobiaController.PhobiaAttackStarted -= HandlePhobiaStarted;
                phobiaController.PhobiaAttackEnded -= HandlePhobiaEnded;
            }

            _subscribed = false;
        }

        private void HandleInstantChange(SanityReason reason, float signedAmount)
        {
            if (!enableInstantChangeEffects || Mathf.Approximately(signedAmount, 0f)) return;
            EnterOverlay(signedAmount < 0f ? instantDrainProfile : instantRecoveryProfile, true);
        }

        private void HandlePhobiaStarted()
        {
            if (!enablePhobiaEffects) return;

            if (_phobiaRecoverySession != null)
            {
                EndSession(_phobiaRecoverySession);
                _phobiaRecoverySession = null;
            }

            if (_phobiaSession != null) EndSession(_phobiaSession);
            _phobiaSession = EnterOverlay(phobiaAttackProfile, false);
        }

        private void HandlePhobiaEnded()
        {
            if (_phobiaSession != null)
            {
                EndSession(_phobiaSession);
                _phobiaSession = null;
            }

            if (enablePhobiaEffects)
            {
                _phobiaRecoverySession = EnterOverlay(phobiaRecoveryProfile, true);
            }
        }

        private void HandleLevelChanged(SanityLevel previous, SanityLevel current)
        {
            SanityEffectsProfile desired = FindProfile(current);
            if (_currentSession != null && _currentSession.profile == desired) return;

            ExitCurrentState();
            EnterState(current);
        }

        private void ExitCurrentState()
        {
            if (_currentSession == null) return;
            EndSession(_currentSession);
            _currentSession = null;
        }

        private void EnterState(SanityLevel level)
        {
            SanityEffectsProfile profile = FindProfile(level);
            if (profile == null || !profile.enabled) return;

            StateSession session = CreateSession(profile, false);
            _currentSession = session;
        }

        private StateSession EnterOverlay(SanityEffectsProfile profile, bool autoDeactivateWhenEmpty)
        {
            if (profile == null || !profile.enabled) return null;
            return CreateSession(profile, autoDeactivateWhenEmpty);
        }

        private StateSession CreateSession(SanityEffectsProfile profile, bool autoDeactivateWhenEmpty)
        {
            StateSession session = new StateSession();
            session.profile = profile;
            session.active = true;
            session.elapsed = 0f;
            session.fullyActiveFired = false;
            session.autoDeactivateWhenEmpty = autoDeactivateWhenEmpty;

            BuildRuntimes(profile, session.runtimes);
            _sessions.Add(session);

            if (profile.HasProfileAddon(SanityProfileAddon.OnEnterEvents))
            {
                InvokeEventKeys(profile.onEnterEvents);
            }

            if (profile.HasProfileAddon(SanityProfileAddon.FullyActiveEvents) && profile.fullyActiveDelay <= 0f)
            {
                session.fullyActiveFired = true;
                InvokeEventKeys(profile.onFullyActiveEvents);
            }

            return session;
        }

        private void EndSession(StateSession session)
        {
            if (session == null || !session.active) return;

            session.active = false;
            if (session.profile != null && session.profile.HasProfileAddon(SanityProfileAddon.OnExitEvents))
            {
                InvokeEventKeys(session.profile.onExitEvents);
            }

            for (int i = 0; i < session.runtimes.Count; i++)
            {
                session.runtimes[i].NotifyStateExit();
            }
        }

        private void BuildRuntimes(SanityEffectsProfile profile, List<SanityEffectRuntimeBase> list)
        {
            if (profile.volume != null && profile.volume.enabled)
            {
                list.Add(new SanityVolumeEffectRuntime(this, profile.volume));
            }

            if (profile.audio != null && profile.audio.enabled)
            {
                for (int i = 0; i < profile.audio.effects.Count; i++)
                {
                    SanityAudioEffectSettings s = profile.audio.effects[i];
                    if (s != null && s.enabled) list.Add(new SanityAudioEffectRuntime(this, s));
                }
            }


            if (profile.hallucinations != null && profile.hallucinations.enabled)
            {
                for (int i = 0; i < profile.hallucinations.effects.Count; i++)
                {
                    SanityHallucinationEffectSettings s = profile.hallucinations.effects[i];
                    if (s != null && s.enabled) list.Add(new SanityHallucinationEffectRuntime(this, s));
                }
            }

        }

        private SanityEffectsProfile FindProfile(SanityLevel level)
        {
            switch (level)
            {
                case SanityLevel.Stable: return stableProfile;
                case SanityLevel.Distorted: return distortedProfile;
                case SanityLevel.Panic: return panicProfile;
                case SanityLevel.Critical: return criticalProfile;
                default: return null;
            }
        }

    }
}
