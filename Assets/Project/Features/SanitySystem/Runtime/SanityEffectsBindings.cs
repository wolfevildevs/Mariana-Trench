using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Game.Sanity.Effects
{
    [Serializable]
    public sealed class SanityEventBinding
    {
        public string id;
        public UnityEvent onInvoke;
    }

    [Serializable]
    public sealed class SanityAudioSourceBinding
    {
        public string id;
        public AudioSource source;
    }




    [Serializable]
    public sealed class SanityTransformGroupBinding
    {
        public string id;
        public List<Transform> transforms = new List<Transform>();
    }
}
