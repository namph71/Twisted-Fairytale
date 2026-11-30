using UnityEngine;

public enum WeaponSound { NormalAttack, HeavyTransform, HeavyAttack, Ultimate }

[CreateAssetMenu(menuName = "Combat/WeaponData")]
public class PlayerWeaponData : ScriptableObject
{
    public WeaponType Type;
    public PlayerAttackData NormalAttack;
    public PlayerAttackData HeavyAttack;
    public PlayerAttackData Ultimate;
    public float UltimateCooldown;
    public float UltimateAOELifespan;
    public int MaxLevel;

    [Header("Sound")]
    public AudioClip NormalAttackSound;
    public AudioClip HeavyTransformSound; // lúc bắt đầu vung heavy
    public AudioClip HeavyAttackSound;    // lúc heavy đánh trúng
    public AudioClip UltimateSound;

    public AudioClip GetSound(WeaponSound sound) => sound switch
    {
        WeaponSound.NormalAttack => NormalAttackSound,
        WeaponSound.HeavyTransform => HeavyTransformSound,
        WeaponSound.HeavyAttack => HeavyAttackSound,
        WeaponSound.Ultimate => UltimateSound,
        _ => null
    };
}