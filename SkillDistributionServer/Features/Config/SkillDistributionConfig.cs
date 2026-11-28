#if NETSTANDARD2_1
using JsonPropertyName = Newtonsoft.Json.JsonPropertyAttribute;
#else
using JsonPropertyName = System.Text.Json.Serialization.JsonPropertyNameAttribute;
#endif

namespace SkillDistribution.Features.Config
{
    public enum EDistributionMode
    {
        Equal,
        RoundRobin,
        Random,
        WeightedRandomMin,
        WeightedRandomMax,
        Min,
        Max,
    }

    public enum ESameCategoryMode
    {
        Disabled,
        Strict,
        Loose
    }

    public class SkillDistributionConfig
    {
        [JsonPropertyName("distribution_mode")]
        public EDistributionMode DistributionMode { get; set; } = EDistributionMode.WeightedRandomMax;

        [JsonPropertyName("skills_count")]
        public int SkillsCount { get; set; } = 3;

        [JsonPropertyName("allow_gym")]
        public bool AllowGym { get; set; } = true;

        [JsonPropertyName("same_category")]
        public ESameCategoryMode SameCategory { get; set; } = ESameCategoryMode.Disabled;

        [JsonPropertyName("use_bonuses")]
        public bool UseBonuses { get; set; } = true;

        [JsonPropertyName("use_effectiveness")]
        public bool UseEffectiveness { get; set; } = true;

        [JsonPropertyName("cause_fatigue")]
        public bool CauseFatigue { get; set; } = true;

        [JsonPropertyName("xp_multiplier")]
        public float XpMultiplier { get; set; } = 1f;

        [JsonPropertyName("gym_multiplier")]
        public float GymMultiplier { get; set; } = 1f;

        [JsonPropertyName("enable_multipliers")]
        public bool EnableMultipliers { get; set; } = false;

        [JsonPropertyName("skill_source_multipliers")]
        public Dictionary<string, float> SkillSourceMultipliers { get; set; } = [];

        [JsonPropertyName("skill_destination_multipliers")]
        public Dictionary<string, float> SkillDestinationMultipliers { get; set; } = [];
    }
}
