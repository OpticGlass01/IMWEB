using UnityEngine;

// ============================================================================
// BUILD-SHELL COPY — flattened to MonoBehaviour, same as CESuitResource.cs.
//
// The real class in the game DLL is
//     CEBattleWeaponMissile : CEBattleWeapon : CE
// but CE / eWeaponType / OMIJDCCBBKP / iTween are not in this project, so the
// verbatim decompiled version cannot compile here. It does not need to: an
// AssetBundle stores a MonoBehaviour's script reference as
// (assembly, namespace, class) = (Assembly-CSharp, <none>, CEBattleWeaponMissile)
// and restores fields by NAME. The base chain and method bodies are supplied by
// the game's own Assembly-CSharp.dll at load time.
//
// So: field NAMES below must match the game's exactly. Nothing else matters.
// Do NOT re-add the ': CEBattleWeapon' base or the iTween field.
//
// Dropped on purpose:
//   m_FireInfo  - [HideInInspector] on CEBattleWeapon; CEWeaponFire assigns it
//                 at runtime (…GetComponent<CEBattleWeapon>().m_FireInfo = …,
//                 no null check, CEWeaponFire.cs:318).
//   moveType    - typed iTween.EaseType. Leaving the field out lets the real
//                 class keep its own initialiser, iTween.EaseType.linear.
//   Start/FixedUpdate - runtime behaviour, lives in the DLL. FixedUpdate is what
//                 keeps transform.forward pointing along travel, which is why
//                 the mesh must have its nose down local +Z.
//
// What CEWeaponFire.NIFPLLDGONH does with these (CEWeaponFire.cs:331-390):
//   dir  = (forward + up*rndY + right*rndX).normalized
//   kick = firepoint + dir * m_FireStrength     clamped to [dist/50, dist/2]
//   path = firepoint -> kick -> straight run -> target
//   iTween.MoveTo(speed = m_Speed, path, easetype = moveType,
//                 oncomplete = OnDamageEventMissile)
//
// Values below are the game's originals. For ability 7009 (range 2-4 tiles)
// set these ON THE PREFAB in the Inspector — a component that is already
// attached keeps its serialised values and ignores changes made here:
//   m_Speed            6      (iTween "speed" = world units/sec, not a duration)
//   m_FireCount        3
//   m_FireProceedTime  0.45   (interval = m_FireProceedTime / m_FireCount)
//   m_FireAngleRandomX 0.25   (1.0 is about +-45 deg — far too wide)
//   m_FireAngleRandomY 0.25
//   m_FireStrength     0.5    (0 = no dogleg, dead-straight shot)
// m_FireCount <= 0 aborts the entire fire (CEWeaponFire.cs:399).
// ============================================================================
public class CEBattleWeaponMissile : MonoBehaviour
{
	public int m_FireCount = 1;

	public float m_FireProceedTime = 1f;

	public float m_FireAngleRandomX = 1f;

	public float m_FireAngleRandomY = 1f;

	public float m_Speed = 1f;

	public float m_FireStrength = 1f;
}
