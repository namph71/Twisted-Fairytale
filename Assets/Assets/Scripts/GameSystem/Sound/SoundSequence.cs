using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SoundSequence : MonoBehaviour
{
    [Serializable]
    public class Step
    {
        public AudioClip clip;
        public float delay;            // chờ bao lâu (giây) kể từ tiếng trước rồi mới phát tiếng này
        [Range(0f, 1f)] public float volume = 1f;
    }

    public Step[] steps;
    public bool playOnEnable = true;

    private AudioSource source;

    private void Awake() => source = GetComponent<AudioSource>();

    private void OnEnable()
    {
        if (playOnEnable) Play();
    }

    public void Play()
    {
        StopAllCoroutines();
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        foreach (Step s in steps)
        {
            if (s.delay > 0f) yield return new WaitForSeconds(s.delay);
            if (s.clip != null) source.PlayOneShot(s.clip, s.volume);
        }
    }
}