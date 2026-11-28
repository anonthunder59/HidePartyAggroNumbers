using System;
using Dalamud.Configuration;
using Dalamud.Plugin;

namespace HidePartyAggroNumbers;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    /// <summary>
    /// Master switch for the plugin.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Hides the aggro priority rank text (A, 2, 3, ..., 8) on party list job icons.
    /// </summary>
    public bool HideAggroNumbers { get; set; } = true;

    /// <summary>
    /// Optionally also hides the enmity gauge bar beneath each party member's job icon.
    /// </summary>
    public bool HideEnmityBar { get; set; } = false;

    /// <summary>
    /// Also hides aggro numbers on Trust/Duty Support, Chocobo, and Pet rows.
    /// </summary>
    public bool IncludeTrustAndPets { get; set; } = true;

    /// <summary>
    /// Always hides the bottom-left job icon text node on active rows instead of only when enmity is active.
    /// </summary>
    public bool AlwaysHideBottomLeftText { get; set; } = false;

    [NonSerialized]
    private IDalamudPluginInterface? pluginInterface;

    public void Initialize(IDalamudPluginInterface pluginInterface)
    {
        this.pluginInterface = pluginInterface;
    }

    public void Save()
    {
        pluginInterface?.SavePluginConfig(this);
    }
}
