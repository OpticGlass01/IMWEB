using UnityEngine;

// ============================================================================
// BUILD-SHELL COPY - flattened to MonoBehaviour, same as CEBattleWeaponMissile.cs.
//
// The real class in the game DLL is
//     CEBattleWeaponBullet : CEBattleWeapon : CE      (m_WeaponType = Bullet)
// An AssetBundle stores a MonoBehaviour's script reference as
// (Assembly-CSharp, <none>, CEBattleWeaponBullet) and restores fields by NAME;
// base chain and FixedUpdate (turns the round along its travel) come from the
// game's own Assembly-CSharp.dll at load time. Field NAMES must match exactly.
//
// Why it exists: without this script the shell cannot resolve the original
// 784_bullet_attack_projectile's weapon component, so every effects build
// shipped it as an empty 32-byte MonoBehaviour (no script, no values) - the
// runtime then logs "W Not Attach" and throws at Unit.cs:113. That is why
// ability 7001 fell back to offline_melee.
//
// .meta GUID d6ce45b2a7176adc2e152cedc2fd6252 = the original script's GUID in
// the AssetRipper export, so the exported prefab binds to this file as-is.
//
// Dropped on purpose (same as the missile stub):
//   moveType - typed iTween.EaseType, not in this project; the real class keeps
//              its own initialiser (linear; the original prefab stores 21 = linear).
//
// Original 784 values (on the prefab): m_FireCount 10, m_FireProceedTime 1.5,
// m_FireThickness 0, m_Speed 40.
// ============================================================================
public class CEBattleWeaponBullet : MonoBehaviour
{
	public int m_FireCount = 1;

	public float m_FireProceedTime = 1f;

	public float m_FireThickness = 1f;

	public float m_Speed = 10f;
}
