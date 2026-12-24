using UnityEngine;

// ============================================================================
// BUILD-SHELL COPY - flattened to MonoBehaviour, same as CEBattleWeaponMissile.
//
// The real class in the game DLL is
//     CEBattleWeaponBuff : CEBattleWeapon : CE
// Only the field NAMES matter: an AssetBundle stores the script reference as
// (Assembly-CSharp, <none>, CEBattleWeaponBuff) and restores fields by name.
// Behaviour comes from the game's own Assembly-CSharp.dll at load time.
//
// WHY THIS COMPONENT EXISTS ON hand_charge:
//   CEBattleSkillShower reads the wind-up length straight off the prefab -
//
//     line 49  attackEffect = selectUnit.OPAAAMKOCAO(Effect_Projectile)
//     line 50  buffData     = attackEffect.GetComponent<CEBattleWeaponBuff>()
//     line 54  victimTime   = buffData.m_ApplyTime
//     line 68  yield return new WaitForSeconds(victimTime)
//
//   so m_ApplyTime is a pure DATA knob for "how long before the hand lands".
//
//   Note line 50 calls GetComponent BEFORE the null check on line 58, so
//   effect_projectile must never be empty for an ATTACK_SHOWER_* ability -
//   an empty string returns null and throws there.
//
//   Shower never calls StartAnimation(), so Update() stays inert and the buff
//   does not self-destruct; CreateEffect_Pos(..., time = -1f) cleans the
//   object up after 10s instead.
//
// Dropped on purpose:
//   m_FireInfo - [HideInInspector] on CEBattleWeapon, assigned at runtime.
//   m_WeaponType - set by the real constructor (eWeaponType.Buff); the enum
//                  does not exist here and re-declaring it would overwrite
//                  the real value with 0.
// ============================================================================
public class CEBattleWeaponBuff : MonoBehaviour
{
    // seconds from cast until the hit effect spawns on the target tile
    public float m_ApplyTime = 0.5f;

    public bool m_VictimTarget = false;
}
