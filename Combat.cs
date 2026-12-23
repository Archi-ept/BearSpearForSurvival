using System;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;
using UnityEngine;

namespace BearSpearForSurvival
{
    internal static class Combat
    {
        
        static bool reported;
        internal static void Error(Exception e)
        {
            if (!reported) MelonLogger.Error(e.ToString());
            reported = true;
        }
        internal static void Report(string msg)
        {
            if (msg != null && (msg.Contains("failed:") || msg.Contains("stopped:") || msg.Contains("unavailable:")))
                MelonLogger.Warning("[BearSpearForSurvival] " + msg);
        }
    }

    [HarmonyPatch(typeof(PlayerStruggle), "RetrieveBearHuntReduxSettings")]
    static class Settings
    {
        static BearHuntReduxSettings fallback;
        static void Postfix(PlayerStruggle __instance, ref BearHuntReduxSettings __result)
        {
            try
            {
                if (__result || !__instance.m_BearSpearItem || GameManager.IsStoryMode()) return;
                var bear = __instance.m_PartnerBaseAi;
                if (!bear || bear.m_AiSubType != AiSubType.Bear) return;
                if (!fallback)
                {
                    var s = ScriptableObject.CreateInstance<BearHuntReduxSettings>();
                    s.m_StruggleLengthMaxSeconds = 8;
                    s.m_SpearStruggleDamagePerSecondToPlayer = 2;
                    s.m_StruggleStartDamageAfterSeconds = 1;
                    s.m_SpearStruggleSecondsPerAttackMin = 1;
                    s.m_SpearStruggleSecondsPerAttackMax = 2;
                    s.m_StruggleTapStrengthScale = 1;
                    s.m_StrugglePlayerDamageReceivedIntervalScale = 1;
                    s.m_StrugglePlayerDamageReceivedScale = 1;
                    s.m_StrugglePlayerClothingDamageScale = 1;
                    s.m_PlayerConditionLossPercentAfterMauling = __instance.m_PlayerConditionLossPercentAfterBearAttack;
                    s.m_PlayerStunnnedDuration = __instance.m_LayStunnedAfterBearAttackSeconds;
                    s.m_MinDistanceForSpearDrop = 1;
                    s.m_MaxDistanceForSpearDrop = 3;
                    fallback = s;
                }
                __result = fallback;
                
            }
            catch (Exception e) { Combat.Error(e); }
        }
    }

    [HarmonyPatch(typeof(BaseAi), "ProcessAttack")]
    static class Attack
    {
        static bool Prefix(BaseAi __instance)
        {
            var bear = __instance;
            try
            {
                if (bear.m_AiSubType != AiSubType.Bear ||
                    bear.m_CurrentMode != AiMode.Attack || bear.m_SpearRaisedTooLate ||
                    GameManager.IsStoryMode() || GameManager.m_IsPaused) return true;
                var target = bear.m_CurrentTarget;
                if (!target || !target.IsPlayer()) return true;
                var pm = GameManager.GetPlayerManagerComponent();
                var gear = pm ? pm.m_ItemInHands : null;
                var spear = gear ? gear.m_BearSpearItem : null;
                if (!spear || !spear.IsRaised() || pm.PlayerIsInvisibleToAi() || target.IsDead()) return true;
                var fight = GameManager.GetPlayerStruggleComponent();
                if (!fight || fight.InStruggle() || !fight.CanStruggle()) return true;
                var player = GameManager.GetPlayerTransform();
                var delta = bear.transform.position - player.position;
                float reach = Mathf.Clamp(spear.m_DistanceForDamageMeters + 1f, 2.5f, 4f);
                if (delta.sqrMagnitude > reach * reach ||
                    Vector3.Angle(player.forward, delta) > 45f) return true;

                // Let the native hit test choose the damage zone first.
                spear.UpdateCollision(bear);
                if (fight.InStruggle() || bear.m_CurrentMode != AiMode.Attack) return false;
                if (!spear.IsRaised() || delta.sqrMagnitude > 2.5f * 2.5f) return true;
                if (Physics.Linecast(player.position + Vector3.up, bear.transform.position + Vector3.up,
                    bear.GetAttackLineOfSightLayerMask(), QueryTriggerInteraction.Ignore)) return true;
                var zone = bear.GetComponentInChildren<LocalizedDamage>();
                if (!zone) return true;
                spear.OnAiCollidedWithSpear(bear, player.forward, zone);
                return !fight.InStruggle() && bear.m_CurrentMode == AiMode.Attack;
            }
            catch (Exception e) { Combat.Error(e); return bear.m_CurrentMode == AiMode.Attack; }
        }
    }

}
