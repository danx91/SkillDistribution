using BepInEx.Configuration;
using SkillDistribution.Helpers;
using UnityEngine;
using ZGFueDkx.ZGCLib.Config;

namespace SkillDistribution.Config
{
    internal static class ClientSettings
    {
        public static ConfigEntry<bool>? ShowDebug;

        public static void Init(ConfigFile config)
        {
            ConfigCategory general = config.MakeCategory(1, "General config");
            ConfigCategory debug = config.MakeCategory(9, "Debug");

            config.Bind(
                general.Name,
                "Information",
                string.Empty,
                new ConfigDescription(
                    string.Empty,
                    null,
                    new ConfigurationManagerAttributes
                    {
                        Order = general.GetNextOrder(),
                        HideSettingName = true,
                        HideDefaultButton = true,
                        CustomDrawer = _ =>
                        {
                            GUILayout.Label(
                                "Since version 2.0.0 config is permanetly moved to the server. Please use the server config panel to modify settings. "
                                    + "Config panel is available through web browser at https://127.0.0.1:6969/skilldistribution/ (if you are using Fika, use configured IP and port instead)",
                                GUILayout.ExpandWidth(true)
                            );
                        }
                    }
                )
            );

            general.BindButton("Reload server config", "Reload", "Pull settings from server and apply them", () =>
            {
                Plugin.LogDebug("Reloading server config");
                bool result = ServerSettings.Load();
                if (result)
                {
                    NotificationHelper.ShowNotification("Reloaded server settings", EFT.Communications.ENotificationIconType.Default);
                }
                else
                {
                    NotificationHelper.ShowNotification("Failed to reload server settings", EFT.Communications.ENotificationIconType.Alert);
                }
            });

            ShowDebug = debug.BindConfig(
               "Debug logs",
               false,
               "Log debug info to Player.log"
            );
        }
    }
}
