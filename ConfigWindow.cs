using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace HidePartyAggroNumbers;

public sealed class ConfigWindow : Window
{
    private readonly Configuration config;
    private readonly PartyListAggroHider hider;

    public ConfigWindow(Configuration config, PartyListAggroHider hider)
        : base("Hide Party Aggro Numbers###HidePartyAggroNumbersConfig", ImGuiWindowFlags.AlwaysAutoResize)
    {
        this.config = config;
        this.hider = hider;

        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(320, 0),
            MaximumSize = new Vector2(520, float.MaxValue),
        };
    }

    public override void Draw()
    {
        var changed = false;

        var enabled = config.Enabled;
        if (ImGui.Checkbox("Enable plugin", ref enabled))
        {
            config.Enabled = enabled;
            changed = true;
        }

        ImGui.Separator();

        ImGui.BeginDisabled(!config.Enabled);

        var hideAggroNumbers = config.HideAggroNumbers;
        if (ImGui.Checkbox("Hide aggro priority numbers (A, 2, 3, ...)", ref hideAggroNumbers))
        {
            config.HideAggroNumbers = hideAggroNumbers;
            changed = true;
        }

        var hideEnmityBar = config.HideEnmityBar;
        if (ImGui.Checkbox("Also hide enmity gauge bar", ref hideEnmityBar))
        {
            config.HideEnmityBar = hideEnmityBar;
            changed = true;
        }

        var includeTrustAndPets = config.IncludeTrustAndPets;
        if (ImGui.Checkbox("Apply to Trust / Duty Support, Chocobo, and Pet rows", ref includeTrustAndPets))
        {
            config.IncludeTrustAndPets = includeTrustAndPets;
            changed = true;
        }

        var alwaysHideBottomLeftText = config.AlwaysHideBottomLeftText;
        if (ImGui.Checkbox("Always hide job icon bottom-left text", ref alwaysHideBottomLeftText))
        {
            config.AlwaysHideBottomLeftText = alwaysHideBottomLeftText;
            changed = true;
        }
        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip("Fallback option: hides the bottom-left icon text node unconditionally rather than only when enmity is active.");
        }

        ImGui.EndDisabled();

        if (changed)
        {
            config.Save();
            hider.ApplyNow();
        }
    }
}
