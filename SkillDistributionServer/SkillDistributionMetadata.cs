using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Web;

namespace SkillDistribution
{
    public record SkillDistributionMetadata : IModMetadata, IModBlazorMetadata
    {
        public string ModGuid { get; init; } = "com.zgfuedkx.skilldistribution";
        public string Name { get; init; } = "Skill Distribution";
        public string Author { get; init; } = "ZGFueDkx";
        public List<string>? Contributors { get; init; }
        public SemanticVersioning.Version Version { get; init; } = new(ModInfo.Version);
        public SemanticVersioning.Range SptVersion { get; init; } = new("~4.1.6");
        public bool HasPrepatcher { get; init; } = false;
        public List<string>? Incompatibilities { get; init; }
        public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
        public string? Url { get; init; } = "https://github.com/danx91/SkillDistribution";
        public string License { get; init; } = "GNU GPLv3";
        string? IModBlazorMetadata.WWWRootUrl { get; init; } = "skilldistribution";
        string? IModBlazorMetadata.HomePage { get; init; } = "/skilldistribution";
        string? IModBlazorMetadata.HomePageDescription { get; init; } = "Configure skill XP distribution and per-skill multipliers.";
    }
}
