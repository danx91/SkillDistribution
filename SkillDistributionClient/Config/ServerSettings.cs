using Newtonsoft.Json.Linq;
using SkillDistribution.Features.Config;
using SPT.Common.Http;

namespace SkillDistribution.Config
{
    internal enum ConfigLoadResult
    {
        Success,
        EndpointError,
        InvalidConfig
    }

    internal static class ServerSettings
    {
        private static SkillDistributionConfig _config = new();

        public static SkillDistributionConfig CurrentConfig => _config;

        public static ConfigLoadResult Load()
        {
            Plugin.LogSource?.LogInfo("Loading settings from server");
            string response;
            try
            {
                response = RequestHandler.GetJson("/skill-distribution/config");
            }
            catch (Exception e)
            {
                Plugin.LogSource?.LogError($"Failed to fetch server config: {e}");
                return ConfigLoadResult.EndpointError;
            }

            if (string.IsNullOrWhiteSpace(response))
            {
                Plugin.LogSource?.LogError("The server config endpoint returned an empty response.");
                return ConfigLoadResult.EndpointError;
            }

            Plugin.LogDebug(response);
            try
            {
                var payload = JToken.Parse(response);
                // SPT reports missing routes as HTTP 200 with a nonzero backend error code.
                if (payload is JObject body && body.TryGetValue("err", out var error) && error.ToString() != "0")
                {
                    Plugin.LogSource?.LogError($"Server config request failed ({error}): {body["errmsg"]}");
                    return ConfigLoadResult.EndpointError;
                }

                var config = payload.ToObject<SkillDistributionConfig>();
                if (config is null)
                {
                    Plugin.LogSource?.LogError("The server config endpoint returned null.");
                    return ConfigLoadResult.EndpointError;
                }

                config.SkillSourceMultipliers = new(config.SkillSourceMultipliers, StringComparer.OrdinalIgnoreCase);
                config.SkillDestinationMultipliers = new(config.SkillDestinationMultipliers, StringComparer.OrdinalIgnoreCase);

                _config = config;
                return ConfigLoadResult.Success;
            }
            catch (Exception e)
            {
                Plugin.LogSource?.LogError($"Failed to parse server config: {e}");
                return ConfigLoadResult.InvalidConfig;
            }
        }
    }
}
