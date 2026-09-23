using UnityEngine;

namespace HorrorGame.RadioSystem.Calls
{
    /// <summary>
    /// Pure event token describing an incoming radio call/story beat.
    /// It intentionally contains no dialogue lines and no voice AudioClip.
    /// The external Dialogue System can map CallId to its own conversation/dialogue data.
    /// </summary>
    [CreateAssetMenu(menuName = "Horror Game/Radio/Call Event", fileName = "RadioCall_")]
    public sealed class RadioCallData : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string callId;
        [SerializeField] private string displayName = "Don Call";

        [Header("Developer Note")]
        [TextArea(2, 6)]
        [SerializeField] private string note;

        public string CallId => callId;
        public string DisplayName => displayName;
        public string Note => note;
    }
}
