using UnityEngine;

internal sealed class CutsceneVoice : ScriptableObject
{
    [SerializeField] private AudioClip[] clips;

    internal AudioClip FindClip(Texture2D frame)
    {
        foreach (AudioClip clip in clips)
        {
            if (clip != null && clip.name == frame.name) return clip;
        }

        return null;
    }
}
