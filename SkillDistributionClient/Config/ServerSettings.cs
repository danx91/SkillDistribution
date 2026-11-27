using Newtonsoft.Json;
using SkillDistribution.Features.Config;
using SPT.Common.Http;
using ZGFueDkx.ZGCLib.Helpers;

namespace SkillDistribution.Config
{
    internal static class ServerSettings
    {
        private static SkillDistributionConfig _config = new();

        public static SkillDistributionConfig CurrentConfig => _config;

        public static bool Load()
        {
            try
            {
                Plugin.LogSource?.LogInfo("Loading settings from server");

                string response = RequestHandler.GetJson("/skill-distribution/config");

                SkillDistributionConfig? config = JsonConvert.DeserializeObject<SkillDistributionConfig>(response);

                Plugin.LogDebug(response);

                if (config is null)
                {
                    Plugin.LogSource?.LogError("Failed to parse server config! Keeping previous config...");
                    Plugin.LogSource?.LogError(response);
                    return false;
                }

                config.SkillSourceMultipliers = new(config.SkillSourceMultipliers, StringComparer.OrdinalIgnoreCase);
                config.SkillDestinationMultipliers = new(config.SkillDestinationMultipliers, StringComparer.OrdinalIgnoreCase);

                _config = config;
                return true;
            }
            catch (Exception e)
            {
                Plugin.LogSource?.LogError($"Failed to load server config! Keeping previous config...");
                Plugin.LogSource?.LogError(e);
                return false;
            }
        }
    }
}
