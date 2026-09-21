using System.Collections.Generic;
using UnityEngine;

namespace Game.Sanity.Effects
{
    internal sealed class SanityHallucinationEffectRuntime : SanityEffectRuntimeBase
    {
        private readonly SanityHallucinationEffectSettings _settings;
        private GameObject _instance;
        private GameObject _sourcePrefab;
        private float _lookTimer;

        public SanityHallucinationEffectRuntime(SanityEffectsDirector director, SanityHallucinationEffectSettings settings)
            : base(director, settings)
        {
            _settings = settings;
        }

        protected override float OnBeginEffect()
        {
            ReleaseInstance();
            _lookTimer = 0f;

            GameObject prefab = PickPrefab();
            if (prefab == null) return 0.01f;

            Vector3 position;
            Quaternion rotation;
            ResolveSpawn(out position, out rotation);

            _sourcePrefab = prefab;
            _instance = director.SpawnPooledHallucination(prefab, position, rotation);
            if (_instance == null) return 0.01f;

            if (_settings.HasHallucinationAddon(SanityHallucinationAddon.FacePlayer) && director.PlayerTransform != null)
            {
                Vector3 look = director.PlayerTransform.position - _instance.transform.position;
                look.y = 0f;
                if (look.sqrMagnitude > 0.001f)
                {
                    _instance.transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
                }
            }

            return Mathf.Max(0.1f, _settings.instanceLifetime);
        }

        protected override void OnTickEffect(float deltaTime, float fadeMultiplier)
        {
            if (_instance == null || !_settings.HasHallucinationAddon(SanityHallucinationAddon.DisappearWhenLookedAt))
            {
                return;
            }

            Camera cam = director.ViewCamera;
            if (cam == null) return;

            Vector3 toTarget = _instance.transform.position - cam.transform.position;
            float angle = Vector3.Angle(cam.transform.forward, toTarget);
            bool lookedAt = angle <= _settings.lookAngle;

            if (lookedAt && _settings.requireLineOfSight)
            {
                RaycastHit hit;
                if (Physics.Raycast(cam.transform.position, toTarget.normalized, out hit, toTarget.magnitude + 0.25f,
                    _settings.lineOfSightMask, QueryTriggerInteraction.Ignore))
                {
                    lookedAt = hit.transform == _instance.transform || hit.transform.IsChildOf(_instance.transform);
                }
                else
                {
                    lookedAt = false;
                }
            }

            if (lookedAt)
            {
                _lookTimer += deltaTime;
                if (_lookTimer >= _settings.lookHoldSeconds)
                {
                    CompleteCurrentCycleEarly();
                }
            }
            else
            {
                _lookTimer = 0f;
            }
        }

        protected override void OnEndEffect(bool naturalCompletion)
        {
            if (_instance == null) return;

            bool keepAlive = _settings.HasHallucinationAddon(SanityHallucinationAddon.KeepAliveOnStateExit);

            if (naturalCompletion || !keepAlive)
            {
                ReleaseInstance();
                return;
            }

            director.ReleasePooledHallucinationAfter(_sourcePrefab, _instance, _settings.instanceLifetime);
            _instance = null;
            _sourcePrefab = null;
        }

        private GameObject PickPrefab()
        {
            if (_settings.prefabs == null || _settings.prefabs.Count == 0) return null;

            for (int i = 0; i < 5; i++)
            {
                GameObject prefab = _settings.prefabs[Random.Range(0, _settings.prefabs.Count)];
                if (prefab != null) return prefab;
            }

            for (int i = 0; i < _settings.prefabs.Count; i++)
            {
                if (_settings.prefabs[i] != null) return _settings.prefabs[i];
            }

            return null;
        }

        private void ResolveSpawn(out Vector3 position, out Quaternion rotation)
        {
            position = director.PlayerTransform != null ? director.PlayerTransform.position : director.transform.position;
            rotation = Quaternion.identity;

            if (_settings.spawnMode == SanityHallucinationSpawnMode.AtRandomAnchor)
            {
                string groupId = _settings.HasHallucinationAddon(SanityHallucinationAddon.AnchorGroup)
                    ? _settings.anchorGroupId
                    : string.Empty;

                IList<Transform> anchors = director.ResolveTransformGroup(groupId);
                if (anchors != null && anchors.Count > 0)
                {
                    Transform anchor = null;
                    for (int i = 0; i < 5; i++)
                    {
                        anchor = anchors[Random.Range(0, anchors.Count)];
                        if (anchor != null) break;
                    }

                    if (anchor != null)
                    {
                        position = anchor.position;
                        rotation = anchor.rotation;
                    }
                }
                else
                {
                    ResolveAroundPlayer(ref position);
                }
            }
            else
            {
                ResolveAroundPlayer(ref position);
            }

            float verticalOffset = _settings.HasHallucinationAddon(SanityHallucinationAddon.VerticalOffset)
                ? _settings.verticalOffset
                : 0f;

            if (_settings.HasHallucinationAddon(SanityHallucinationAddon.AlignToGround))
            {
                Vector3 rayStart = position + Vector3.up * _settings.groundRayHeight;
                RaycastHit hit;
                if (Physics.Raycast(rayStart, Vector3.down, out hit,
                    _settings.groundRayDistance, _settings.groundMask, QueryTriggerInteraction.Ignore))
                {
                    position = hit.point + Vector3.up * verticalOffset;
                }
            }
            else
            {
                position += Vector3.up * verticalOffset;
            }
        }

        private void ResolveAroundPlayer(ref Vector3 position)
        {
            float min = Mathf.Max(0f, _settings.minRadius);
            float max = Mathf.Max(min, _settings.maxRadius);
            Vector2 circle = Random.insideUnitCircle;
            if (circle.sqrMagnitude > 0.0001f) circle.Normalize();

            circle *= Random.Range(min, max);
            position += new Vector3(circle.x, 0f, circle.y);
        }

        private void ReleaseInstance()
        {
            if (_instance != null)
            {
                director.ReleasePooledHallucination(_sourcePrefab, _instance);
                _instance = null;
                _sourcePrefab = null;
            }
        }
    }
}
