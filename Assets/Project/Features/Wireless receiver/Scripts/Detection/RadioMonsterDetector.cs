using System;
using System.Collections.Generic;
using UnityEngine;
using HorrorGame.RadioSystem.Core;
using HorrorGame.RadioSystem.Signal;

namespace HorrorGame.RadioSystem.Detection
{
    /// <summary>
    /// The single source of truth for monster scanning and signal-zone ranges.
    ///
    /// From outside to inside:
    /// Detection Radius -> Weak -> Medium -> Strong -> Registration Radius.
    /// Registration is NOT an audio zone.
    /// </summary>
    [RequireComponent(typeof(RadioPower))]
    [RequireComponent(typeof(RadioMonsterRegistry))]
    public sealed class RadioMonsterDetector : MonoBehaviour
    {
        [Header("Required References")]
        [SerializeField] private RadioPower power;
        [SerializeField] private RadioMonsterRegistry registry;
        [Tooltip("Center point used for all radio ranges. Leave this as the Radio transform in most cases.")]
        [SerializeField] private Transform detectionOrigin;

        [Header("Detection & Zone Ranges")]
        [Tooltip("Maximum range at which an unregistered monster can produce a radio signal.")]
        [SerializeField, Min(0.1f)] private float detectionRadius = 20f;

        [Tooltip("Boundary between WEAK and MEDIUM. Weak = Detection Radius down to this radius.")]
        [SerializeField, Min(0.1f)] private float weakMediumBoundary = 14f;

        [Tooltip("Boundary between MEDIUM and STRONG. Medium = Weak/Medium Boundary down to this radius.")]
        [SerializeField, Min(0.1f)] private float mediumStrongBoundary = 9f;

        [Tooltip("Separate inner range that permanently registers the monster. Strong = Medium/Strong Boundary down to this radius.")]
        [SerializeField, Min(0.05f)] private float registrationRadius = 6f;

        [Header("Detection Filter")]
        [Tooltip("Only colliders on these layers can be detected.")]
        [SerializeField] private LayerMask detectableLayers = ~0;

        [Tooltip("How often the radio scans for monsters, in seconds.")]
        [SerializeField, Min(0.02f)] private float scanIntervalSeconds = 0.10f;

        [SerializeField, Range(8, 256)] private int colliderBufferSize = 64;
        [SerializeField] private QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Collide;

        [Header("Stability")]
        [Tooltip("Extra outer distance allowed for the currently tracked target before the signal is dropped. Prevents flicker on the Detection Radius edge.")]
        [SerializeField, Min(0f)] private float detectionExitPadding = 1f;

        [Tooltip("Prevents rapid Weak/Medium/Strong switching when a monster sits exactly on a zone boundary.")]
        [SerializeField, Min(0f)] private float zoneHysteresis = 0.35f;

        [Header("Scene Gizmos")]
        [SerializeField] private bool drawGizmos = true;
        [Tooltip("If enabled, the four range circles are only visible while the Radio is selected.")]
        [SerializeField] private bool drawOnlyWhenSelected = false;
        [Tooltip("Shows zone labels while the Radio is selected.")]
        [SerializeField] private bool drawLabelsWhenSelected = true;
        [Tooltip("During Play Mode, draws a line to the currently tracked monster.")]
        [SerializeField] private bool drawCurrentTargetLine = true;

        private static readonly Color DetectionColor = new Color(1f, 0.82f, 0.15f, 0.95f);
        private static readonly Color MediumColor = new Color(1f, 0.48f, 0.08f, 0.95f);
        private static readonly Color StrongColor = new Color(1f, 0.14f, 0.08f, 0.95f);
        private static readonly Color RegistrationColor = new Color(0.85f, 0.08f, 0.85f, 0.95f);
        private static readonly Color TargetLineColor = new Color(0.2f, 1f, 0.35f, 1f);

        private Collider[] _colliders;
        private float _nextScanTime;
        private RadioDetectableTarget _currentTarget;
        private float _currentDistance = float.PositiveInfinity;
        private RadioSignalZone _currentZone = RadioSignalZone.None;

        public RadioDetectableTarget CurrentTarget => _currentTarget;
        public float CurrentDistance => _currentDistance;
        public RadioSignalZone CurrentZone => _currentZone;

        public float DetectionRadius => detectionRadius;
        public float WeakMediumBoundary => weakMediumBoundary;
        public float MediumStrongBoundary => mediumStrongBoundary;
        public float RegistrationRadius => registrationRadius;
        public Transform DetectionOrigin => detectionOrigin;

        /// <summary>Compatibility value: None=0, Weak=.33, Medium=.66, Strong=1.</summary>
        public float CurrentStrength => (int)_currentZone / 3f;

        /// <summary>
        /// Compatibility event for other systems that only need target/distance/normalized strength.
        /// </summary>
        public event Action<RadioDetectableTarget, float, float> SignalChanged;

        /// <summary>previous zone, new zone, current target distance.</summary>
        public event Action<RadioSignalZone, RadioSignalZone, float> ZoneChanged;
        public event Action<RadioDetectableTarget> TargetRegistered;
        public event Action SignalLost;

        private void Awake()
        {
            AutoAssignReferences();
            EnsureBuffer();
            ValidateSettings();
        }

        private void OnEnable()
        {
            if (power != null)
                power.PowerChanged += HandlePowerChanged;
        }

        private void OnDisable()
        {
            if (power != null)
                power.PowerChanged -= HandlePowerChanged;

            ClearSignal();
        }

        private void Update()
        {
            if (power == null || !power.IsPoweredOn)
                return;

            if (Time.unscaledTime < _nextScanTime)
                return;

            _nextScanTime = Time.unscaledTime + scanIntervalSeconds;
            Scan();
        }

        private void Scan()
        {
            EnsureBuffer();

            Transform origin = detectionOrigin != null ? detectionOrigin : transform;
            Vector3 originPosition = origin.position;
            float scanRadius = detectionRadius + detectionExitPadding;

            int hitCount = Physics.OverlapSphereNonAlloc(
                originPosition,
                scanRadius,
                _colliders,
                detectableLayers,
                triggerInteraction);

            HashSet<RadioDetectableTarget> uniqueTargets = new HashSet<RadioDetectableTarget>();
            RadioDetectableTarget bestTarget = null;
            float bestDistance = float.PositiveInfinity;

            for (int i = 0; i < hitCount; i++)
            {
                Collider hit = _colliders[i];
                if (hit == null)
                    continue;

                RadioDetectableTarget target = hit.GetComponentInParent<RadioDetectableTarget>();
                if (target == null || !uniqueTargets.Add(target))
                    continue;

                if (registry != null && registry.IsRegistered(target))
                    continue;

                float distance = Vector3.Distance(originPosition, target.transform.position);

                // Registration is separate from the three audio zones.
                if (distance <= registrationRadius)
                {
                    if (registry != null && registry.Register(target))
                        TargetRegistered?.Invoke(target);
                    continue;
                }

                bool isCurrentTarget = target == _currentTarget;
                float allowedRadius = isCurrentTarget
                    ? detectionRadius + detectionExitPadding
                    : detectionRadius;

                if (distance > allowedRadius)
                    continue;

                if (distance < bestDistance)
                {
                    bestTarget = target;
                    bestDistance = distance;
                }
            }

            if (bestTarget == null)
            {
                ClearSignal();
                return;
            }

            SetSignal(bestTarget, bestDistance);
        }

        private void SetSignal(RadioDetectableTarget target, float distance)
        {
            _currentTarget = target;
            _currentDistance = distance;

            RadioSignalZone nextZone = ResolveZoneWithHysteresis(distance);
            SetZone(nextZone, distance);

            SignalChanged?.Invoke(target, distance, CurrentStrength);
        }

        private RadioSignalZone ResolveZoneWithHysteresis(float distance)
        {
            // Registration never becomes an audio zone.
            if (distance <= registrationRadius)
                return RadioSignalZone.None;

            if (_currentZone == RadioSignalZone.None)
                return ResolveRawZone(distance);

            float h = zoneHysteresis;

            switch (_currentZone)
            {
                case RadioSignalZone.Weak:
                    if (distance <= mediumStrongBoundary - h)
                        return RadioSignalZone.Strong;
                    if (distance <= weakMediumBoundary - h)
                        return RadioSignalZone.Medium;
                    return RadioSignalZone.Weak;

                case RadioSignalZone.Medium:
                    if (distance <= mediumStrongBoundary - h)
                        return RadioSignalZone.Strong;
                    if (distance > weakMediumBoundary + h)
                        return RadioSignalZone.Weak;
                    return RadioSignalZone.Medium;

                case RadioSignalZone.Strong:
                    if (distance > weakMediumBoundary + h)
                        return RadioSignalZone.Weak;
                    if (distance > mediumStrongBoundary + h)
                        return RadioSignalZone.Medium;
                    return RadioSignalZone.Strong;

                default:
                    return ResolveRawZone(distance);
            }
        }

        private RadioSignalZone ResolveRawZone(float distance)
        {
            if (distance > detectionRadius || distance <= registrationRadius)
                return RadioSignalZone.None;

            if (distance > weakMediumBoundary)
                return RadioSignalZone.Weak;

            if (distance > mediumStrongBoundary)
                return RadioSignalZone.Medium;

            return RadioSignalZone.Strong;
        }

        private void SetZone(RadioSignalZone newZone, float distance)
        {
            if (_currentZone == newZone)
                return;

            RadioSignalZone previous = _currentZone;
            _currentZone = newZone;
            ZoneChanged?.Invoke(previous, newZone, distance);
        }

        private void ClearSignal()
        {
            bool hadSignal = _currentTarget != null || _currentZone != RadioSignalZone.None;
            RadioSignalZone previousZone = _currentZone;

            _currentTarget = null;
            _currentDistance = float.PositiveInfinity;
            _currentZone = RadioSignalZone.None;

            if (!hadSignal)
                return;

            if (previousZone != RadioSignalZone.None)
                ZoneChanged?.Invoke(previousZone, RadioSignalZone.None, float.PositiveInfinity);

            SignalChanged?.Invoke(null, float.PositiveInfinity, 0f);
            SignalLost?.Invoke();
        }

        private void HandlePowerChanged(bool poweredOn)
        {
            if (!poweredOn)
                ClearSignal();
            else
                _nextScanTime = 0f;
        }

        private void EnsureBuffer()
        {
            int wantedSize = Mathf.Clamp(colliderBufferSize, 8, 256);
            if (_colliders == null || _colliders.Length != wantedSize)
                _colliders = new Collider[wantedSize];
        }

        private void AutoAssignReferences()
        {
            if (power == null)
                power = GetComponent<RadioPower>();
            if (registry == null)
                registry = GetComponent<RadioMonsterRegistry>();
            if (detectionOrigin == null)
                detectionOrigin = transform;
        }

        private void ValidateSettings()
        {
            const float gap = 0.05f;

            detectionRadius = Mathf.Max(0.25f, detectionRadius);
            registrationRadius = Mathf.Clamp(registrationRadius, 0.05f, detectionRadius - gap * 3f);

            weakMediumBoundary = Mathf.Clamp(
                weakMediumBoundary,
                registrationRadius + gap * 2f,
                detectionRadius - gap);

            mediumStrongBoundary = Mathf.Clamp(
                mediumStrongBoundary,
                registrationRadius + gap,
                weakMediumBoundary - gap);

            detectionExitPadding = Mathf.Max(0f, detectionExitPadding);
            scanIntervalSeconds = Mathf.Max(0.02f, scanIntervalSeconds);
            colliderBufferSize = Mathf.Clamp(colliderBufferSize, 8, 256);

            float maxHysteresis = Mathf.Min(
                (detectionRadius - weakMediumBoundary) * 0.45f,
                (weakMediumBoundary - mediumStrongBoundary) * 0.45f,
                (mediumStrongBoundary - registrationRadius) * 0.45f);

            zoneHysteresis = Mathf.Clamp(zoneHysteresis, 0f, Mathf.Max(0f, maxHysteresis));
        }

        private void Reset()
        {
            AutoAssignReferences();

            detectionRadius = 20f;
            weakMediumBoundary = 14f;
            mediumStrongBoundary = 9f;
            registrationRadius = 6f;
            detectionExitPadding = 1f;
            zoneHysteresis = 0.35f;
            scanIntervalSeconds = 0.10f;
            colliderBufferSize = 64;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            AutoAssignReferences();
            ValidateSettings();
        }
#endif

        private void OnDrawGizmos()
        {
            if (!drawGizmos || drawOnlyWhenSelected)
                return;

            DrawRangeGizmos();
        }

        private void OnDrawGizmosSelected()
        {
            if (!drawGizmos)
                return;

            if (drawOnlyWhenSelected)
                DrawRangeGizmos();

#if UNITY_EDITOR
            if (drawLabelsWhenSelected)
                DrawRangeLabels();
#endif
        }

        private void DrawRangeGizmos()
        {
            Transform origin = detectionOrigin != null ? detectionOrigin : transform;
            Vector3 p = origin.position;

            // Four clean boundaries only. Exit padding is intentionally not drawn.
            Gizmos.color = DetectionColor;
            Gizmos.DrawWireSphere(p, detectionRadius);

            Gizmos.color = MediumColor;
            Gizmos.DrawWireSphere(p, weakMediumBoundary);

            Gizmos.color = StrongColor;
            Gizmos.DrawWireSphere(p, mediumStrongBoundary);

            Gizmos.color = RegistrationColor;
            Gizmos.DrawWireSphere(p, registrationRadius);

            if (Application.isPlaying && drawCurrentTargetLine && _currentTarget != null)
            {
                Gizmos.color = TargetLineColor;
                Gizmos.DrawLine(p, _currentTarget.transform.position);
                Gizmos.DrawWireSphere(_currentTarget.transform.position, 0.3f);
            }

        }

#if UNITY_EDITOR
        private void DrawRangeLabels()
        {
            Transform origin = detectionOrigin != null ? detectionOrigin : transform;
            Vector3 p = origin.position;

            UnityEditor.Handles.color = DetectionColor;
            UnityEditor.Handles.Label(
                p + Vector3.forward * detectionRadius + Vector3.up * 0.25f,
                $"Detection / Weak: {detectionRadius:0.##}m");

            UnityEditor.Handles.color = MediumColor;
            UnityEditor.Handles.Label(
                p + Vector3.forward * weakMediumBoundary + Vector3.up * 0.25f,
                $"Medium: {weakMediumBoundary:0.##}m");

            UnityEditor.Handles.color = StrongColor;
            UnityEditor.Handles.Label(
                p + Vector3.forward * mediumStrongBoundary + Vector3.up * 0.25f,
                $"Strong: {mediumStrongBoundary:0.##}m");

            UnityEditor.Handles.color = RegistrationColor;
            UnityEditor.Handles.Label(
                p + Vector3.forward * registrationRadius + Vector3.up * 0.25f,
                $"Registration: {registrationRadius:0.##}m");

            if (Application.isPlaying && _currentTarget != null)
            {
                UnityEditor.Handles.color = TargetLineColor;
                UnityEditor.Handles.Label(
                    _currentTarget.transform.position + Vector3.up * 0.75f,
                    $"{_currentTarget.TargetId} | {_currentZone} | {_currentDistance:0.0}m");
            }
        }
#endif
    }
}
