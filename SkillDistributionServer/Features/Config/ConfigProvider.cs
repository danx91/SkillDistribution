using SPTarkov.DI.Annotations;
using SPTarkov.Server.Web.Models.Configs;
using SPTarkov.Server.Web.Services;
using System.Text.Json;

namespace SkillDistribution.Features.Config
{
    [Injectable(InjectionType.Singleton)]
    public class ConfigProvider(
        SkillDistributionConfig config
    ) : IConfigEditorConfigProvider
    {
        public IEnumerable<ConfigEditorConfigRegistration> GetConfigs()
        {
            var metadata = new SkillDistributionMetadata();
            yield return ConfigEditorConfigRegistration.Create(
                metadata.ModGuid,
                metadata.Name,
                config,
                ConfigRegistration.ConfigFilePath
            ) with
            {
                LoadFromDiskAsync = LoadFromDiskAsync,
                ApplyToRuntimeAsync = ApplyToRuntimeAsync,
                SaveToDiskAsync = SaveToDiskAsync,
            };
        }

        private static async ValueTask<object?> LoadFromDiskAsync(CancellationToken cancellationToken)
        {
            SkillDistributionConfig? savedConfig;
            try
            {
                savedConfig = await ConfigRegistration.ReadConfigFileAsync(cancellationToken);
            }
            catch (Exception ex) when (ex is JsonException or InvalidDataException)
            {
                throw new InvalidDataException($"Invalid configuration in '{ConfigRegistration.ConfigFilePath}'.", ex);
            }

            return savedConfig ?? throw new InvalidDataException($"Config at '{ConfigRegistration.ConfigFilePath}' contains JSON null.");
        }

        private ValueTask ApplyToRuntimeAsync(object editedConfig, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var edited = (SkillDistributionConfig)editedConfig;
            ConfigRegistration.ValidateConfig(edited);

            lock (config)
            {
                config.DistributionMode = edited.DistributionMode;
                config.SkillsCount = edited.SkillsCount;
                config.AllowGym = edited.AllowGym;
                config.SameCategory = edited.SameCategory;
                config.UseBonuses = edited.UseBonuses;
                config.UseEffectiveness = edited.UseEffectiveness;
                config.CauseFatigue = edited.CauseFatigue;
                config.XpMultiplier = edited.XpMultiplier;
                config.GymMultiplier = edited.GymMultiplier;
                config.EnableMultipliers = edited.EnableMultipliers;
                config.SkillSourceMultipliers = new(edited.SkillSourceMultipliers, StringComparer.OrdinalIgnoreCase);
                config.SkillDestinationMultipliers = new(edited.SkillDestinationMultipliers, StringComparer.OrdinalIgnoreCase);
            }

            return ValueTask.CompletedTask;
        }

        private static ValueTask SaveToDiskAsync(object editedConfig, CancellationToken cancellationToken)
        {
            return new ValueTask(ConfigRegistration.SaveConfigToDiskAsync((SkillDistributionConfig)editedConfig, cancellationToken));
        }
    }
}
