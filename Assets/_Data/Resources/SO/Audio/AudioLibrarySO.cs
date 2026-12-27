using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Kho âm thanh: mỗi tiếng có một Id, một hoặc nhiều clip (mỗi lần phát chọn ngẫu nhiên một clip cho đỡ lặp).
/// Muốn thay tiếng thì kéo clip khác vào đây, không phải sửa code.
/// </summary>
[CreateAssetMenu(fileName = "AudioLibrary", menuName = "SO/Audio/Audio Library")]
public class AudioLibrarySO : ScriptableObject
{
    [Serializable]
    public class SoundEntry
    {
        public string Id;
        public List<AudioClip> Clips = new List<AudioClip>();
        [Range(0f, 1f)] public float Volume = 1f;
        [Tooltip("Cao độ ngẫu nhiên trong khoảng này")]
        public Vector2 Pitch = Vector2.one;
    }

    [SerializeField] private List<SoundEntry> _Sounds = new List<SoundEntry>();
    public List<SoundEntry> Sounds => this._Sounds;

    private Dictionary<string, SoundEntry> _Table;

    public SoundEntry Get(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;

        if (this._Table == null || this._Table.Count != this._Sounds.Count)
        {
            this._Table = new Dictionary<string, SoundEntry>();
            foreach (SoundEntry sound in this._Sounds) this._Table[sound.Id] = sound;
        }

        return this._Table.TryGetValue(id, out SoundEntry found) ? found : null;
    }

    private void OnValidate() => this._Table = null;
}
