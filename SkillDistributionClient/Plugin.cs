using BepInEx;
using BepInEx.Logging;
using EFT;
using SkillDistribution.Config;
using SPT.Reflection.Patching;

namespace SkillDistribution
{
    [
        BepInPlugin("com.zgfuedkx.skilldistribution", "ZGFueDkx-SkillDistribution", ModInfo.Version),
        BepInDependency("com.SPT.core", "4.1.6"),
    ]
    public class Plugin : BaseUnityPlugin
    {
        public static ManualLogSource? LogSource;
        public static SkillManager? SkillManager;

        public void Awake()
        {
            LogSource = Logger;

            ClientSettings.Init(Config);
            switch (ServerSettings.Load())
            {
                case ConfigLoadResult.EndpointError:
                    LogSource.LogError("SkillDistribution disabled because the server config endpoint failed. No patches were enabled.");
                    return;
                case ConfigLoadResult.InvalidConfig:
                    LogSource.LogWarning("Starting SkillDistribution with the default settings.");
                    break;
            }

            new PatchManager(this, true).EnablePatches();

            LogSource.LogInfo($"SkillDistribution by ZGFueDkx version {Info.Metadata.Version} started");
        }

        public static void LogDebug(string msg)
        {
            if (ClientSettings.ShowDebug!.Value)
            {
                LogSource?.LogDebug(msg);
            }
        }
    }
}
