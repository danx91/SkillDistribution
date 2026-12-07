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
        private readonly SemaphoreSlim _updates = new(1, 1);

        internal SkillDistributionConfig GetSnapshot()
        {
            var snapshot = new SkillDistributionConfig();
            lock (config)
            {
                CopySettings(config, snapshot);
            }
            return snapshot;
        }

        internal async Task SaveAndApplyAsync(SkillDistributionConfig edited, CancellationToken cancellationToken)
        {
            await _updates.WaitAsync(cancellationToken);
            try
            {
                await ConfigRegistration.SaveConfigToDiskAsync(edited, cancellationToken);
                ApplyValidated(edited);
            }
            finally
            {
                _updates.Release();
            }
        }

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

        private async ValueTask ApplyToRuntimeAsync(object editedConfig, CancellationToken cancellationToken)
        {
            var edited = (SkillDistributionConfig)editedConfig;
            ConfigRegistration.ValidateConfig(edited);

            await _updates.WaitAsync(cancellationToken);
            try
            {
                ApplyValidated(edited);
            }
            finally
            {
                _updates.Release();
            }
        }

        private void ApplyValidated(SkillDistributionConfig edited)
        {
            lock (config)
            {
                CopySettings(edited, config);
            }
        }

        private static void CopySettings(SkillDistributionConfig source, SkillDistributionConfig destination)
        {
            destination.DistributionMode = source.DistributionMode;
            destination.SkillsCount = source.SkillsCount;
            destination.AllowGym = source.AllowGym;
            destination.SameCategory = source.SameCategory;
            destination.UseBonuses = source.UseBonuses;
            destination.UseEffectiveness = source.UseEffectiveness;
            destination.CauseFatigue = source.CauseFatigue;
            destination.XpMultiplier = source.XpMultiplier;
            destination.GymMultiplier = source.GymMultiplier;
            destination.EnableMultipliers = source.EnableMultipliers;
            destination.SkillSourceMultipliers = new(source.SkillSourceMultipliers, StringComparer.OrdinalIgnoreCase);
            destination.SkillDestinationMultipliers = new(source.SkillDestinationMultipliers, StringComparer.OrdinalIgnoreCase);
        }

        private async ValueTask SaveToDiskAsync(object editedConfig, CancellationToken cancellationToken)
        {
            await _updates.WaitAsync(cancellationToken);
            try
            {
                await ConfigRegistration.SaveConfigToDiskAsync((SkillDistributionConfig)editedConfig, cancellationToken);
            }
            finally
            {
                _updates.Release();
            }
        }
    }
}
