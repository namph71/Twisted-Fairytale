using System;
using System.Collections.Generic;
using UnityEngine;

public enum WeaponType { Sword, Greatsword, Spear }

[Serializable]
public class WeaponLevel
{
    public int Level;
    public float Experience;
    public WeaponType Type;
}

[Serializable]
public class UserData
{
    public List<Star> StarsCollected = new List<Star>();
    public List<WeaponLevel> WeaponLevels = new List<WeaponLevel>();
    public int CurrentWeaponIndex;
    public float CurrentHealth;
    public float CurrentStamina;
    public int CurrentHealthPotion;
    public int CurrentStaminaPotion;
    public bool HasPlayerState; // true khi đã từng lưu trạng thái player
    public int HalfStarsLeft;
    public bool HasStarDrop;
    public Vector2 StarDropPosition;
    public List<Star> DroppedStars = new List<Star>();
    public int DroppedHalfStarsLeft;
    public List<string> CompletedPuzzles = new List<string>(); // Luu puzzlename
    public int StoryPhase; // 0: góc nhìn bóp méo, 1: góc nhìn thật, 2: đã xong game
    public bool ReachedFinalArena;
    public List<string> FreedGuardians = new List<string>(); // ID của enemy đã giải thoát
    public List<string> unlocked = new List<string>();
    public List<string> OwnedCards = new List<string>(); // id CardData đã mua ở Marginalia
}
