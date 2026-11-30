using System;
using UnityEngine;

public class GiveStar : MonoBehaviour
{
    [Tooltip("Số sao rơi ra: Guardian 1, Boss 2")]
    [SerializeField] private int Amount = 1;

    public static event Action<StatType> GiveStatStar;

    private static readonly StatType[] StatPool = { StatType.Health, StatType.Stamina, StatType.Damage };
    private static bool isQuitting;

    private void Awake()
    {
        Application.quitting += () => isQuitting = true;
    }

    private void OnDisable()
    {
        // OnDisable còn chạy khi thoát game hoặc đổi scene: không phải boss chết, không cho sao
        if (isQuitting || !gameObject.scene.isLoaded) return;

        // Bị tắt khi còn máu (StoryManager ẩn boss, spawner reset...): không phải chết, không cho sao
        if (TryGetComponent(out IHealth health) && health.CurrentHealth > 0f) return;

        for (int i = 0; i < Amount; i++)
        {
            if (StarManager.Instance != null && StarManager.Instance.IsStarsFull) return;

            StatType type = StatPool[UnityEngine.Random.Range(0, StatPool.Length)];
            int added = StarManager.Instance != null ? StarManager.Instance.AddStar(type) : 1;
            if (added > 0) GiveStatStar?.Invoke(type);
        }
    }
}