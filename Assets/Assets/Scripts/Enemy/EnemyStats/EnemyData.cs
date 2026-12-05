using UnityEngine;

[CreateAssetMenu(menuName="Enemy/EnemyData")]
public class EnemyData : ScriptableObject
{
    public string DisplayName;
    public float MaxHP;
    public float AwakenMaxHP;
    public bool UseGuardianHealthPhases;
    public float MoveSpeed;
    public bool canRespawn = true;
    public float RespawnCooldown;
    public float WeaponExperience;
}
