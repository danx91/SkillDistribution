using Comfort.Common;
using EFT;
using EFT.Communications;
using EFT.Hideout;
using HarmonyLib;
using SkillDistribution.Features;
using SkillDistribution.Features.Config;
using SPT.Reflection.Patching;
using System.Reflection;
using static SkillDistribution.Config.ServerSettings;

namespace SkillDistribution.Patches
{
    class WorkoutCalculateExperiencePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(WorkoutBehaviour), nameof(WorkoutBehaviour.CalculateExperience));
        }

        [PatchPrefix]
        [HarmonyPriority(Priority.Last)]
        private static bool Prefix(WorkoutBehaviour __instance)
        {
            if (WorkoutSession.Current?.Workout != __instance)
            {
                Plugin.LogDebug("Using vanilla workout XP");
                return true;
            }

            SkillManager manager = __instance._playerOwner.HideoutPlayer.Skills;
            QteEffect[] rewards = [.. __instance._qteData.Results[QteData.EQteEffectType.SingleSuccessEffect].Effects
                .Where(effect => effect.Type == QteEffect.EQteRewardType.Skill)];
            QteEffect[] eligible = [.. rewards.Where(__instance.CG_CalculateExperience)];

            if (rewards.Length == 0 || (eligible.Length > 0 && CurrentConfig.GymMultiplier == 1f))
            {
                Plugin.LogDebug("Using vanilla workout XP");
                return true;
            }

            var mode = CurrentConfig.SameCategory;
            if (eligible.Length == 0 && mode != ESameCategoryMode.Disabled)
            {
                var availableClasses = SkillDistributionLogic.GetAvailableSkills(manager).Select(skill => skill.Class).ToHashSet();
                QteEffect[] sameClassRewards = [.. rewards.Where(effect => availableClasses.Contains(manager.GetSkill(effect.Skill).Class))];

                if (sameClassRewards.Length > 0)
                {
                    rewards = sameClassRewards;
                }
                else if (mode == ESameCategoryMode.Strict)
                {
                    Plugin.LogDebug("No workout recipients in reward classes");
                    return false;
                }
            }

            Skill[]? skills = GetWorkoutSkills(rewards, eligible, manager,
                out float xpMult, out QteEffect.SkillExperienceMultiplierData[]? multipliers);

            if (skills is null)
            {
                Plugin.LogDebug("No workout XP to distribute");
                return false;
            }

            Plugin.LogDebug(eligible.Length > 0 ? "Applying workout XP multiplier" : "Distributing workout XP");
            float effectiveness = (__instance._offlineHealthController.HasSevereMusclePainEffect() ?
                __instance._offlineHealthController.GetSevereMusclePainSettings().GymEffectivity : (__instance._offlineHealthController.HasMildMusclePainEffect() ?
                __instance._offlineHealthController.GetMildMusclePainSettings().GymEffectivity : 0f));

            Plugin.LogDebug($"Workout skills: {skills.Length}, xpMult: {xpMult}, effectiveness: {effectiveness}");

            xpMult *= CurrentConfig.GymMultiplier;

            int awardedSkills = 0;
            foreach (Skill skill in skills)
            {
                float recipientMultiplier = xpMult;
                if (eligible.Length == 0)
                {
                    recipientMultiplier *= SkillDistributionLogic.GetSkillMultiplier(skill, CurrentConfig.SkillDestinationMultipliers);
                    if (recipientMultiplier <= 0f)
                    {
                        continue;
                    }
                }

                float skillMultiplier = 0f;
                foreach (QteEffect.SkillExperienceMultiplierData multiplierData in multipliers!)
                {
                    if (skill.Level >= multiplierData.level)
                    {
                        skillMultiplier = multiplierData.value;
                    }
                }

                float factor = manager.SkillProgress.Factor(skillMultiplier - skillMultiplier * effectiveness, true).FactorValue * recipientMultiplier;
                float xp = (skill.Level > 9 ? factor : skill.CalculateExpOnFirstLevels(factor));

                skill.SetCurrent(skill.Current + xp, true);
                skill.AddPointsEarnedForWorkout(xp);
                awardedSkills++;
                Plugin.LogDebug($"\tGym - skill: {skill.Id}, xp: {xp}, skillMult: {skillMultiplier}, factor: {factor}, userMult: {CurrentConfig.GymMultiplier}");

                if (skills.Length <= 3)
                {
                    NotificationManager.DisplayNotification(new CustomNotification(
                        string.Format(
                            "Skill '{0}' increased by {1}".Localized(null),
                            skill.Id.ToString().Localized(null),
                            Math.Round((double)factor, 2)
                        ),
                        ENotificationDurationType.Default,
                        ENotificationIconType.Default,
                        null));
                }
            }

            if (skills.Length > 3 && awardedSkills > 0)
            {
                NotificationManager.DisplayNotification(new CustomNotification(
                    $"Total of {awardedSkills} skills increased during workout",
                    ENotificationDurationType.Default,
                    ENotificationIconType.Default,
                    null));
            }

            return false;
        }

        private static Skill[]? GetWorkoutSkills(QteEffect[] qteAllEffects, QteEffect[] qteEffects, SkillManager manager,
            out float xpMult, out QteEffect.SkillExperienceMultiplierData[]? multipliers)
        {
            if (qteEffects.Length > 0)
            {
                QteEffect qteEffect = qteEffects[qteEffects.Length == 1 ? 0 : Singleton<HideoutRepresentation>.Instance.QteRandomNext(0, qteEffects.Length)];

                xpMult = 1.0f;
                multipliers = qteEffect.SkillExpMultiplierData;
                return
                [
                    manager.GetSkill(qteEffect.Skill)
                ];
            }

            xpMult = 1.0f;
            QteEffect source = qteAllEffects[qteAllEffects.Length == 1 ? 0 : UnityEngine.Random.Range(0, qteAllEffects.Length)];
            List<Skill>? skills = SkillDistributionLogic.SelectSkills(manager, manager.GetSkill(source.Skill), ref xpMult);
            if (skills is null)
            {
                Plugin.LogDebug("Gym distribution failed!");

                xpMult = 1.0f;
                multipliers = null;
                return null;
            }

            multipliers = source.SkillExpMultiplierData;
            return [.. skills];
        }
    }
}
