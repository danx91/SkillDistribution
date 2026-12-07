using SPTarkov.Server.Core.DI;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SkillDistribution.Features.Config
{
    public class ConfigRegistration : IOnDIConstruct
    {
        internal static readonly string ConfigFilePath = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? throw new InvalidOperationException(), "config.json");

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            Converters =
            {
                new JsonStringEnumConverter(allowIntegerValues: false)
            }
        };

        public static async Task OnDIConstructAsync(IServiceCollection services, CancellationToken cancellationToken)
        {
            SkillDistributionConfig config = await LoadConfigFromDiskAsync(cancellationToken);
            services.AddSingleton(config);
        }

        internal static async Task<SkillDistributionConfig> LoadConfigFromDiskAsync(CancellationToken cancellationToken)
        {
            if (!File.Exists(ConfigFilePath))
            {
                return await CreateDefaultConfigAsync(cancellationToken);
            }

            try
            {
                var config = await ReadConfigFileAsync(cancellationToken);
                if (config is not null)
                {
                    return config;
                }
            }
            catch (Exception ex) when (ex is JsonException or InvalidDataException)
            {
                Console.Error.WriteLine($"[Skill Distribution] Invalid config at '{ConfigFilePath}': {ex.Message} Using defaults for this session. The file was preserved.");
                return new SkillDistributionConfig();
            }

            Console.Error.WriteLine($"[Skill Distribution] Config at '{ConfigFilePath}' contains JSON null. Writing a new default config.");
            return await CreateDefaultConfigAsync(cancellationToken);
        }

        internal static async Task<SkillDistributionConfig?> ReadConfigFileAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await using FileStream stream = File.Open(ConfigFilePath, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            var config = await JsonSerializer.DeserializeAsync<SkillDistributionConfig>(stream, _jsonOptions, cancellationToken);

            if (config is not null)
            {
                ValidateConfig(config);
            }

            return config;
        }

        internal static async Task SaveConfigToDiskAsync(SkillDistributionConfig config, CancellationToken cancellationToken)
        {
            ValidateConfig(config);

            string tempPath = $"{ConfigFilePath}.{Guid.NewGuid():N}.tmp";
            try
            {
                await using (FileStream stream = File.Create(tempPath))
                {
                    await JsonSerializer.SerializeAsync(stream, config, _jsonOptions, cancellationToken);
                }

                cancellationToken.ThrowIfCancellationRequested();
                File.Move(tempPath, ConfigFilePath, overwrite: true);
            }
            finally
            {
                File.Delete(tempPath);
            }
        }

        private static async Task<SkillDistributionConfig> CreateDefaultConfigAsync(CancellationToken cancellationToken)
        {
            SkillDistributionConfig defaultConfig = new();
            await SaveConfigToDiskAsync(defaultConfig, cancellationToken);
            return defaultConfig;
        }

        internal static void ValidateConfig(SkillDistributionConfig config)
        {
            if (!Enum.IsDefined(config.DistributionMode))
            {
                throw new InvalidDataException($"Unknown distribution_mode: {config.DistributionMode}.");
            }

            if (!Enum.IsDefined(config.SameCategory))
            {
                throw new InvalidDataException($"Unknown same_category: {config.SameCategory}.");
            }

            if (config.SkillsCount < 1)
            {
                throw new InvalidDataException($"skills_count must be at least 1 (got {config.SkillsCount}).");
            }

            ValidateMultiplier("xp_multiplier", config.XpMultiplier);
            ValidateMultiplier("gym_multiplier", config.GymMultiplier);
            ValidateSkillMultipliers("skill_source_multipliers", config.SkillSourceMultipliers);
            ValidateSkillMultipliers("skill_destination_multipliers", config.SkillDestinationMultipliers);
        }

        private static void ValidateSkillMultipliers(string field, Dictionary<string, float>? multipliers)
        {
            if (multipliers is null)
            {
                throw new InvalidDataException($"{field} must be an object.");
            }

            var skillIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (skillId, multiplier) in multipliers)
            {
                if (string.IsNullOrWhiteSpace(skillId))
                {
                    throw new InvalidDataException($"{field} contains an empty skill ID.");
                }

                if (!skillIds.Add(skillId))
                {
                    throw new InvalidDataException($"{field} contains a duplicate skill ID: '{skillId}'.");
                }

                ValidateMultiplier($"{field}.{skillId}", multiplier);
            }
        }

        private static void ValidateMultiplier(string field, float value)
        {
            if (!float.IsFinite(value) || value < 0f)
            {
                throw new InvalidDataException($"{field} must be a finite, non-negative number (got {value}).");
            }
        }
    }
}
