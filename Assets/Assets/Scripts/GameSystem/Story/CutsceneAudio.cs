using UnityEngine;

internal sealed class CutsceneAudio : MonoBehaviour
{
    private SoundManager soundManager;

    internal void Begin(SoundManager manager)
    {
        soundManager = manager;
        if (soundManager != null) soundManager.BeginCutsceneAudio();
    }

    private void OnDestroy()
    {
        if (soundManager != null) soundManager.EndCutsceneAudio();
    }
}
