using UnityEngine;

namespace Game.Sanity.Effects
{
    internal sealed class SanityAudioEffectRuntime : SanityEffectRuntimeBase
    {
        private readonly SanityAudioEffectSettings _settings;
        private AudioSource _source;
        private GameObject _ownedObject;
        private AudioClip _currentClip;
        private float _baseVolume;
        private float _basePitch;
        private float _originalVolume;
        private float _originalPitch;
        private bool _originalLoop;
        private float _originalSpatialBlend;
        private AudioClip _originalClip;
        private bool _usingBoundSource;

        public SanityAudioEffectRuntime(SanityEffectsDirector director, SanityAudioEffectSettings settings)
            : base(director, settings)
        {
            _settings = settings;
        }

        protected override float OnBeginEffect()
        {
            EnsureSource();

            if (_source == null || _settings.clips == null || _settings.clips.Count == 0)
            {
                return 0.01f;
            }

            _currentClip = PickRandomClip();
            if (_currentClip == null)
            {
                return 0.01f;
            }

            _baseVolume = _settings.HasAudioAddon(SanityAudioAddon.RandomVolume)
                ? Random.Range(Mathf.Min(_settings.minVolume, _settings.maxVolume), Mathf.Max(_settings.minVolume, _settings.maxVolume))
                : _settings.volume;

            if (_settings.HasAudioAddon(SanityAudioAddon.RandomPitch))
            {
                _basePitch = Random.Range(Mathf.Min(_settings.minPitch, _settings.maxPitch), Mathf.Max(_settings.minPitch, _settings.maxPitch));
            }
            else if (_settings.HasAudioAddon(SanityAudioAddon.Pitch))
            {
                _basePitch = _settings.pitch;
            }
            else
            {
                _basePitch = 1f;
            }

            PositionSource();

            _source.clip = _currentClip;
            _source.loop = _settings.playbackMode == SanityEffectPlaybackMode.Loop;
            _source.spatialBlend = _settings.HasAudioAddon(SanityAudioAddon.SpatialBlend)
                ? _settings.spatialBlend
                : 0f;
            _source.volume = 0f;
            _source.pitch = Mathf.Approximately(_basePitch, 0f) ? 0.01f : _basePitch;
            _source.Play();

            return _currentClip.length / Mathf.Max(0.01f, Mathf.Abs(_basePitch));
        }

        protected override void OnTickEffect(float deltaTime, float fadeMultiplier)
        {
            if (_source == null) return;

            float volume = _settings.HasAudioAddon(SanityAudioAddon.VolumeCurve)
                ? EvaluateCurve(_settings.volumeCurve, _baseVolume)
                : _baseVolume;

            float pitch = _settings.HasAudioAddon(SanityAudioAddon.PitchCurve)
                ? EvaluateCurve(_settings.pitchCurve, _basePitch)
                : _basePitch;

            _source.volume = Mathf.Clamp01(volume * fadeMultiplier);
            _source.pitch = Mathf.Clamp(pitch, -3f, 3f);
        }

        protected override void OnEndEffect(bool naturalCompletion)
        {
            if (_source == null) return;

            _source.Stop();

            if (_usingBoundSource)
            {
                _source.volume = _originalVolume;
                _source.pitch = _originalPitch;
                _source.loop = _originalLoop;
                _source.spatialBlend = _originalSpatialBlend;
                _source.clip = _originalClip;
            }

            if (_ownedObject != null)
            {
                Object.Destroy(_ownedObject);
                _ownedObject = null;
                _source = null;
            }
        }

        private void EnsureSource()
        {
            if (_source != null) return;

            // Never move a bound scene AudioSource when using random spatial positions.
            // A binding may live on PlayerRoot; moving it would move the player itself.
            bool needsOwnedSpatialSource = _settings.HasAudioAddon(SanityAudioAddon.RandomPosition);

            if (!needsOwnedSpatialSource && _settings.HasAudioAddon(SanityAudioAddon.AudioSourceBinding))
            {
                AudioSource bound = director.ResolveAudioSource(_settings.audioSourceBindingId);
                if (bound != null)
                {
                    _source = bound;
                    _usingBoundSource = true;
                    _originalVolume = _source.volume;
                    _originalPitch = _source.pitch;
                    _originalLoop = _source.loop;
                    _originalSpatialBlend = _source.spatialBlend;
                    _originalClip = _source.clip;
                    return;
                }
            }

            _ownedObject = new GameObject("SanityAudio_" + _settings.displayName);
            _ownedObject.transform.SetParent(director.transform, false);
            _source = _ownedObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _usingBoundSource = false;
        }

        private AudioClip PickRandomClip()
        {
            if (_settings.clips == null || _settings.clips.Count == 0) return null;

            for (int i = 0; i < 5; i++)
            {
                AudioClip clip = _settings.clips[Random.Range(0, _settings.clips.Count)];
                if (clip != null) return clip;
            }

            for (int i = 0; i < _settings.clips.Count; i++)
            {
                if (_settings.clips[i] != null) return _settings.clips[i];
            }

            return null;
        }

        private void PositionSource()
        {
            if (_source == null) return;

            Transform t = _source.transform;
            Transform player = director.PlayerTransform;

            if (_settings.HasAudioAddon(SanityAudioAddon.RandomPosition) && player != null)
            {
                Vector2 circle = Random.insideUnitCircle;
                if (circle.sqrMagnitude > 0.0001f) circle.Normalize();

                circle *= Random.Range(0f, Mathf.Max(0f, _settings.randomPositionRadius));
                Vector3 offset = _settings.HasAudioAddon(SanityAudioAddon.LocalPositionOffset)
                    ? _settings.localPositionOffset
                    : Vector3.zero;

                t.position = player.position + new Vector3(circle.x, 0f, circle.y) + offset;
            }
            else if (!_usingBoundSource)
            {
                t.localPosition = _settings.HasAudioAddon(SanityAudioAddon.LocalPositionOffset)
                    ? _settings.localPositionOffset
                    : Vector3.zero;
            }
        }
    }
}
