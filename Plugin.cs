using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace HidePartyAggroNumbers;

public sealed class Plugin : IDalamudPlugin
{
    private const string CommandName = "/hideaggro";

    private readonly IDalamudPluginInterface pluginInterface;
    private readonly ICommandManager commandManager;
    private readonly IChatGui chatGui;
    private readonly Configuration config;
    private readonly PartyListAggroHider hider;
    private readonly WindowSystem windowSystem = new("HidePartyAggroNumbers");
    private readonly ConfigWindow configWindow;

    public Plugin(
        IDalamudPluginInterface pluginInterface,
        IAddonLifecycle addonLifecycle,
        ICommandManager commandManager,
        IGameGui gameGui,
        IChatGui chatGui,
        IPluginLog log)
    {
        this.pluginInterface = pluginInterface;
        this.commandManager = commandManager;
        this.chatGui = chatGui;

        config = pluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        config.Initialize(pluginInterface);

        hider = new PartyListAggroHider(addonLifecycle, gameGui, log, config);
        configWindow = new ConfigWindow(config, hider);
        windowSystem.AddWindow(configWindow);

        this.commandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "Opens Hide Party Aggro Numbers settings. Use '/hideaggro toggle' to quickly toggle on/off."
        });

        this.pluginInterface.UiBuilder.Draw += windowSystem.Draw;
        this.pluginInterface.UiBuilder.OpenConfigUi += ToggleConfigUi;
        this.pluginInterface.UiBuilder.OpenMainUi += ToggleConfigUi;
    }

    private void OnCommand(string command, string args)
    {
        if (args.Trim().Equals("toggle", System.StringComparison.OrdinalIgnoreCase))
        {
            config.Enabled = !config.Enabled;
            config.Save();
            hider.ApplyNow();
            chatGui.Print($"[Hide Party Aggro Numbers] {(config.Enabled ? "Enabled" : "Disabled")}.");
            return;
        }

        ToggleConfigUi();
    }

    private void ToggleConfigUi()
    {
        configWindow.Toggle();
    }

    public void Dispose()
    {
        pluginInterface.UiBuilder.Draw -= windowSystem.Draw;
        pluginInterface.UiBuilder.OpenConfigUi -= ToggleConfigUi;
        pluginInterface.UiBuilder.OpenMainUi -= ToggleConfigUi;

        commandManager.RemoveHandler(CommandName);

        windowSystem.RemoveAllWindows();
        hider.Dispose();
    }
}
