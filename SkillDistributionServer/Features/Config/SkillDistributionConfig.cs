#if NETSTANDARD2_1
using JsonPropertyName = Newtonsoft.Json.JsonPropertyAttribute;
#else
using JsonPropertyName = System.Text.Json.Serialization.JsonPropertyNameAttribute;
#endif

namespace SkillDistribution.Features.Config
{
    internal class SkillDistributionConfig
    {
        [JsonPropertyName("allow_override")]
        public bool? AllowOverride { get; set; }

        [JsonPropertyName("distribution_mode")]
        public string? DistributionMode { get; set; }

        [JsonPropertyName("skills_count")]
        public int? SkillsCount { get; set; }

        [JsonPropertyName("allow_gym")]
        public bool? AllowGym { get; set; }

        [JsonPropertyName("same_category")]
        public string? SameCategory { get; set; }

        [JsonPropertyName("use_bonuses")]
        public bool? UseBonuses { get; set; }

        [JsonPropertyName("use_effectiveness")]
        public bool? UseEffectiveness { get; set; }

        [JsonPropertyName("cause_fatigue")]
        public bool? CauseFatigue { get; set; }

        [JsonPropertyName("xp_multiplier")]
        public float? XpMultiplier { get; set; }

        [JsonPropertyName("gym_multiplier")]
        public float? GymMultiplier { get; set; }

        [JsonPropertyName("enable_multipliers")]
        public bool? EnableMultipliers { get; set; }

        [JsonPropertyName("skill_multipliers")]
        public Dictionary<string, float>? SkillMultipliers { get; set; }
    }
}
