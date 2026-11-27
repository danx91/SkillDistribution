using Comfort.Common;
using EFT;
using SkillDistribution.Features.Config;
using UnityEngine;
using static SkillDistribution.Config.ServerSettings;
using static SkillDistribution.Features.DistributionModes;

namespace SkillDistribution.Features
{
    internal static class SkillDistributionLogic
    {
        public enum ECompareMode
        {
            Min,
            Max,
        }

        public static readonly float MIN_XP = 1E-4f;
        public static readonly float ELITE_LEVEL = 5100f;

        private static bool _inDistribute = false;

        public static void DistributeSkillExperience(SkillManager manager, float xp, Skill source)
        {
            if (_inDistribute)
            {
                Plugin.LogDebug("Already in distribute. Abort...");
                return;
            }

            _inDistribute = true;

            try
            {
                float origXp = xp;
                xp *= CurrentConfig.XpMultiplier;

                float postGlobal = xp;
                if (CurrentConfig.EnableMultipliers)
                {
                    if (CurrentConfig.SkillSourceMultipliers.TryGetValue(source.Id.ToString(), out float mult))
                    {
                        xp *= mult;
                    }
                    else
                    {
                        Plugin.LogDebug($"Failed to get multiplier for skill {source.Id}");
                    }
                }

                Plugin.LogDebug($"Distribute XP - final: {xp}, post global: {postGlobal}, orig: {origXp}");

                if (xp <= MIN_XP)
                {
                    Plugin.LogDebug($"XP too low. Abort...");
                    return;
                }

                List<Skill>? selectedSkills = SelectSkills(manager, source.Class, ref xp);
                if (selectedSkills is null || selectedSkills.Count == 0)
                {
                    Plugin.LogDebug("Failed to distribute skill XP - no skills selected! Abort...");
                    return;
                }

                foreach (Skill skill in selectedSkills)
                {
                    ApplySkillExperience(skill, xp);
                }
            }
            catch (Exception e)
            {
                Plugin.LogSource?.LogError($"Error while distributing XP");
                Plugin.LogSource?.LogError(e.ToString());
            }
            finally
            {
                _inDistribute = false;
            }
        }

        public static List<Skill>? SelectSkills(SkillManager manager, ESkillClass skillClass, ref float xp)
        {
            List<Skill> skills = GetApplicableSkills(manager, skillClass, out bool restrictToClass);
            if (skills.Count == 0)
            {
                Plugin.LogDebug("Failed to distribute skill XP - no non-elite skills found! Abort...");
                return null;
            }

            int skillsCount = CurrentConfig.SkillsCount;

            switch (CurrentConfig.DistributionMode)
            {
                case EDistributionMode.Equal:
                    return EqualDistribution(skills, ref xp);
                case EDistributionMode.RoundRobin:
                    return RoundRobinDistribution(skills, xp, restrictToClass ? skillClass : null);
                case EDistributionMode.Random:
                    return RandomDistribution(skills, ref xp, skillsCount);
                case EDistributionMode.WeightedRandomMin:
                    return WeightedRandomDistribution(skills, ref xp, skillsCount, ECompareMode.Min);
                case EDistributionMode.WeightedRandomMax:
                    return WeightedRandomDistribution(skills, ref xp, skillsCount, ECompareMode.Max);
                case EDistributionMode.Min:
                    return EdgeDistribution(skills, ref xp, skillsCount, ECompareMode.Min);
                case EDistributionMode.Max:
                    return EdgeDistribution(skills, ref xp, skillsCount, ECompareMode.Max);
                default:
                    Plugin.LogSource?.LogError("Unknown distribution mode. Abort...");
                    return null;
            }
        }

        public static IEnumerable<Skill> GetAvailableSkills(SkillManager manager)
        {
            return manager.DisplayList.Where(skill => !skill.Locked && skill.Current < ELITE_LEVEL);
        }

        private static List<Skill> GetApplicableSkills(SkillManager manager, ESkillClass skillClass, out bool restrictToClass)
        {
            List<Skill> skills = [.. GetAvailableSkills(manager)];

            restrictToClass = CurrentConfig.SameCategory == ESameCategoryMode.Strict ||
                (CurrentConfig.SameCategory == ESameCategoryMode.Loose && skills.Exists(skill => skill.Class == skillClass));

            if (restrictToClass)
            {
                skills.RemoveAll(skill => skill.Class != skillClass);
            }

            return skills;
        }

        public static void ApplySkillExperience(Skill skill, float xp)
        {
            float origXp = xp;
            float xpPre = skill.Current;

            skill.SkillManager.SkillProgress.Complete(skill, xp);

            if (CurrentConfig.UseEffectiveness)
            {
                xp = skill.UseEffectiveness(xp);
            }
            else if (CurrentConfig.CauseFatigue)
            {
                if (Time.time > skill._fatigueTimer)
                {
                    skill._effectiveness = 1f;
                    skill._pointsEarned = Mathf.Min(skill.PointsEarned, Singleton<GlobalConfiguration>.Instance.SkillFreshPoints);
                }

                skill._pointsEarned += xp;
                skill._effectiveness = skill.SkillManager.GetEffectiveness((int)skill.PointsEarned);

                if (skill.Effectiveness <= 1.0f)
                {
                    skill._fatigueTimer = Time.time + Singleton<GlobalConfiguration>.Instance.SkillFatigueReset;
                }
            }

            float postFatigue = xp;

            if (CurrentConfig.UseBonuses)
            {
                xp = (float)skill.SkillManager.BonusController.Calculate(skill, (double)xp);
            }

            float postBonus = xp;

            if (skill.Level < 9)
            {
                xp = skill.CalculateExpOnFirstLevels(xp);
            }

            skill.SetCurrent(skill.Current + xp, true);
            skill.LastCall = DateTimeExtensions.UtcNow;

            Plugin.LogDebug($"\tskill: {skill.Id}, xp: {origXp}, effectiveness: {postFatigue}, bonus: {postBonus}, lvlCorr: {xp}; pre: {xpPre}, final: {skill.Current}");
        }
    }
}
