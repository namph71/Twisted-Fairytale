using System;
using UnityEngine;

public class PuzzleObserver : MonoBehaviour
{
    [field: SerializeField] public PuzzleData puzzle { get; private set; }
    public int CurrentAmount { get; private set; }
    public bool IsCompleted => CurrentAmount >= puzzle.CollectingAmount;
    public event Action<string> OnCompleted;

    private void OnEnable() => PuzzleObject.AnyCollected += OnCollectionChanged;
    private void OnDisable() => PuzzleObject.AnyCollected -= OnCollectionChanged;

    private void OnCollectionChanged(string objectWord)
    {
        if (puzzle.CollectingKeyword != objectWord || IsCompleted) return; // xong rồi thì không đếm tiếp

        CurrentAmount++;
        string action = string.IsNullOrEmpty(puzzle.ActionName) ? "Collected" : puzzle.ActionName;
        string items = $"{puzzle.CollectingKeyword}s";

        Announce($"{action} {CurrentAmount}/{puzzle.CollectingAmount} {items}.");
        SoundManager.Instance.PlayUI(SoundManager.Instance.PuzzleProgress_Sound);
        if (IsCompleted)
        {
            StoryManager.Instance?.CompletePuzzle(puzzle);  // lưu vào save
            OnCompleted?.Invoke(puzzle.PuzzleName);
            SoundManager.Instance.PlayUI(SoundManager.Instance.PuzzleComplete_Sound);
            Announce($"{action} all {puzzle.CollectingAmount} {items}! A new page unlocked.");          
        }
    }

    private static void Announce(string text) => StarAnnouncement.Instance?.SpawnAny(text);
}