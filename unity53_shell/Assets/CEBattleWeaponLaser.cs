using UnityEngine;

// ============================================================================
// BUILD-SHELL STUB — flattened to MonoBehaviour (same pattern as
// CEBattleWeaponMissile.cs / CESuitResource.cs). NOT for the APK.
//
// Real class in the game DLL:  CEBattleWeaponLaser : CEBattleWeapon : CE.
// The bundle stores this component's script ref as
//   (assembly, namespace, class) = (Assembly-CSharp, <none>, CEBattleWeaponLaser)
// and restores fields BY NAME at load; the real class supplies the base chain,
// the constructor (m_WeaponType = eWeaponType.Laser), Start/Update state machine,
// and PlayAnimation. So only the public field NAMES below must match.
//
// Dropped on purpose:
//   moveType-less; m_FireInfo lives on CEBattleWeapon ([HideInInspector], set at
//   runtime by CEWeaponFire.DKEIJBGAGBO). Private runtime fields (m_ProceedType,
//   m_Time, m_Distance, m_TempVector, m_MessageReceive) are not serialized.
//
// What the real Update() does with these (CEBattleWeaponLaser.cs, decompiled):
//   Start:   localScale = (m_StartThickness, m_StartThickness, 0)
//   Reach:   over m_TimeReach, grow Z 0 -> m_ScaleRate*m_Distance/m_BaseDistance
//   Scale:   over m_TimeScale, grow thickness m_StartThickness -> 1
//   Proceed: hold m_TimeProceed, tick OnDamageActionEventLaser every 0.1s,
//            then SendMessage OnDamageEventLaser
//   UnActive: over m_TimeUnActive, shrink thickness -> 0, Destroy
//   noise = Random.Range(m_NoiseMin, m_NoiseMax) jitters thickness each frame
//
//   QUIRK 1: PlayAnimation hardcodes m_Distance = 10 (ignores real target dist)
//            => beam LENGTH is fixed = m_ScaleRate * 10 / m_BaseDistance.
//            For a 4-unit beam: m_ScaleRate=4, m_BaseDistance=10.
//   QUIRK 2: CEWeaponFire snaps forward to the larger of X/Z => grid-axis only.
//
// Set these ON THE PREFAB in the Inspector (defaults below match the game).
// ============================================================================
public class CEBattleWeaponLaser : MonoBehaviour
{
	public float m_BaseDistance = 1f;

	public float m_ScaleRate = 1f;

	public float m_StartThickness = 0.2f;

	public float m_NoiseMin = 0f;

	public float m_NoiseMax = 0f;

	public float m_TimeDelay = 0f;

	public float m_TimeReach = 0.1f;

	public float m_TimeScale = 0.5f;

	public float m_TimeProceed = 1f;

	public float m_TimeUnActive = 0.5f;
}
