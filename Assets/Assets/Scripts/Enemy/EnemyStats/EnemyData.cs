using UnityEngine;

[CreateAssetMenu(menuName="Enemy/EnemyData")]
public class EnemyData : ScriptableObject
{
    public string DisplayName;
    public float MaxHP;
    public float AwakenMaxHP;
    public bool UseGuardianHealthPhases;
    public bool UpgradeEarthAttacksBelowHalfHealth;
    [Min(0f)] public float AttackDelayOnDetection;
    [Min(0.1f)] public float AttackCadenceMultiplier = 1f;
    [Min(0f)] public float GuardianCalmAttackInterval = 5f;
    public float MoveSpeed;
    public bool canRespawn = true;
    public float RespawnCooldown;
    public float WeaponExperience;
}
