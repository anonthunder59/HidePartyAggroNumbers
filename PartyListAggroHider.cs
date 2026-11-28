using System;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Arrays;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace HidePartyAggroNumbers;

public sealed unsafe class PartyListAggroHider : IDisposable
{
    private const string AddonName = "_PartyList";
    private const int PartyMemberSlots = 8;
    private const int TrustMemberSlots = 8;
    private const int TotalTrackedSlots = PartyMemberSlots + TrustMemberSlots + 3; // + Chocobo, Pet, SpecialPet

    private readonly IAddonLifecycle addonLifecycle;
    private readonly IGameGui gameGui;
    private readonly IPluginLog log;
    private readonly Configuration config;

    // Tracks which slots currently have their nodes hidden by this plugin so we can cleanly restore them.
    private readonly bool[] hiddenTextSlots = new bool[TotalTrackedSlots];
    private readonly bool[] hiddenBarSlots = new bool[TotalTrackedSlots];

    public PartyListAggroHider(
        IAddonLifecycle addonLifecycle,
        IGameGui gameGui,
        IPluginLog log,
        Configuration config)
    {
        this.addonLifecycle = addonLifecycle;
        this.gameGui = gameGui;
        this.log = log;
        this.config = config;

        this.addonLifecycle.RegisterListener(AddonEvent.PostSetup, AddonName, OnPartyListEvent);
        this.addonLifecycle.RegisterListener(AddonEvent.PostUpdate, AddonName, OnPartyListEvent);
        this.addonLifecycle.RegisterListener(AddonEvent.PostRequestedUpdate, AddonName, OnPartyListEvent);

        ApplyNow();
    }

    public void ApplyNow()
    {
        var addonPtr = gameGui.GetAddonByName(AddonName, 1);
        if (addonPtr.IsNull)
            return;

        ProcessAddon((AddonPartyList*)addonPtr.Address);
    }

    public void RestoreAll()
    {
        var addonPtr = gameGui.GetAddonByName(AddonName, 1);
        if (addonPtr.IsNull)
        {
            Array.Clear(hiddenTextSlots);
            Array.Clear(hiddenBarSlots);
            return;
        }

        RestoreAddon((AddonPartyList*)addonPtr.Address);
    }

    private void OnPartyListEvent(AddonEvent type, AddonArgs args)
    {
        if (args.Addon.IsNull)
            return;

        ProcessAddon((AddonPartyList*)args.Addon.Address);
    }

    private void ProcessAddon(AddonPartyList* addon)
    {
        if (addon == null)
            return;

        if (!config.Enabled)
        {
            RestoreAddon(addon);
            return;
        }

        var numberArray = PartyListNumberArray.Instance();

        for (var i = 0; i < PartyMemberSlots; i++)
        {
            var hasEnmityFromArray = numberArray != null &&
                                     (numberArray->PartyMembers[i].EnmityLevel > 0 ||
                                      numberArray->PartyMembers[i].EnmityPercent > 0);
            ProcessMember(ref addon->PartyMembers[i], i, hasEnmityFromArray, applyHiding: true);
        }

        var includeExtra = config.IncludeTrustAndPets;

        for (var i = 0; i < TrustMemberSlots; i++)
        {
            var hasEnmityFromArray = numberArray != null &&
                                     i < numberArray->TrustMembers.Length &&
                                     (numberArray->TrustMembers[i].EnmityLevel > 0 ||
                                      numberArray->TrustMembers[i].EnmityPercent > 0);
            ProcessMember(ref addon->TrustMembers[i], PartyMemberSlots + i, hasEnmityFromArray, includeExtra);
        }

        var chocoboHasEnmity = numberArray != null &&
                               numberArray->ChocoboCount > 0 &&
                               (numberArray->Pets[0].EnmityLevel > 0 ||
                                numberArray->Pets[0].EnmityPercent > 0);
        ProcessMember(ref addon->Chocobo, PartyMemberSlots + TrustMemberSlots, chocoboHasEnmity, includeExtra);

        var petIndex = numberArray != null && numberArray->ChocoboCount > 0 ? 1 : 0;
        var petHasEnmity = numberArray != null &&
                           numberArray->PetCount > 0 &&
                           (numberArray->Pets[petIndex].EnmityLevel > 0 ||
                            numberArray->Pets[petIndex].EnmityPercent > 0);
        ProcessMember(ref addon->Pet, PartyMemberSlots + TrustMemberSlots + 1, petHasEnmity, includeExtra);
        ProcessMember(ref addon->SpecialPet, PartyMemberSlots + TrustMemberSlots + 2, petHasEnmity, includeExtra);
    }

    private void ProcessMember(
        ref AddonPartyList.PartyListMemberStruct member,
        int slotIndex,
        bool hasEnmityFromArray,
        bool applyHiding)
    {
        var textNode = member.IconBottomLeftText;
        var barNode = member.EmnityBarContainer;

        if (!applyHiding)
        {
            RestoreSlot(textNode, barNode, slotIndex);
            return;
        }

        var enmityActive = hasEnmityFromArray
                           || member.EmnityByte != 0xFF
                           || (!hiddenBarSlots[slotIndex] && barNode != null && barNode->IsVisible());

        // Handle aggro priority number (A, 2, 3, ..., 8)
        if (textNode != null)
        {
            var shouldHideText = config.HideAggroNumbers && (config.AlwaysHideBottomLeftText || enmityActive);
            if (shouldHideText)
            {
                if (textNode->AtkResNode.IsVisible())
                {
                    textNode->AtkResNode.ToggleVisibility(false);
                    hiddenTextSlots[slotIndex] = true;
                }
            }
            else if (hiddenTextSlots[slotIndex])
            {
                // Only re-show if enmity is still active; otherwise let the game keep it hidden out of combat.
                if (enmityActive)
                    textNode->AtkResNode.ToggleVisibility(true);
                hiddenTextSlots[slotIndex] = false;
            }
        }

        // Handle optional enmity bar hiding
        if (barNode != null)
        {
            var shouldHideBar = config.HideEnmityBar && enmityActive;
            if (shouldHideBar)
            {
                if (barNode->IsVisible())
                {
                    barNode->ToggleVisibility(false);
                    hiddenBarSlots[slotIndex] = true;
                }
            }
            else if (hiddenBarSlots[slotIndex])
            {
                if (enmityActive)
                    barNode->ToggleVisibility(true);
                hiddenBarSlots[slotIndex] = false;
            }
        }
    }

    private void RestoreAddon(AddonPartyList* addon)
    {
        for (var i = 0; i < PartyMemberSlots; i++)
        {
            RestoreSlot(addon->PartyMembers[i].IconBottomLeftText, addon->PartyMembers[i].EmnityBarContainer, i);
        }

        for (var i = 0; i < TrustMemberSlots; i++)
        {
            RestoreSlot(addon->TrustMembers[i].IconBottomLeftText, addon->TrustMembers[i].EmnityBarContainer, PartyMemberSlots + i);
        }

        RestoreSlot(addon->Chocobo.IconBottomLeftText, addon->Chocobo.EmnityBarContainer, PartyMemberSlots + TrustMemberSlots);
        RestoreSlot(addon->Pet.IconBottomLeftText, addon->Pet.EmnityBarContainer, PartyMemberSlots + TrustMemberSlots + 1);
        RestoreSlot(addon->SpecialPet.IconBottomLeftText, addon->SpecialPet.EmnityBarContainer, PartyMemberSlots + TrustMemberSlots + 2);
    }

    private void RestoreSlot(AtkTextNode* textNode, AtkResNode* barNode, int slotIndex)
    {
        if (hiddenTextSlots[slotIndex])
        {
            if (textNode != null)
                textNode->AtkResNode.ToggleVisibility(true);
            hiddenTextSlots[slotIndex] = false;
        }

        if (hiddenBarSlots[slotIndex])
        {
            if (barNode != null)
                barNode->ToggleVisibility(true);
            hiddenBarSlots[slotIndex] = false;
        }
    }

    public void Dispose()
    {
        addonLifecycle.UnregisterListener(AddonEvent.PostSetup, AddonName, OnPartyListEvent);
        addonLifecycle.UnregisterListener(AddonEvent.PostUpdate, AddonName, OnPartyListEvent);
        addonLifecycle.UnregisterListener(AddonEvent.PostRequestedUpdate, AddonName, OnPartyListEvent);

        try
        {
            RestoreAll();
        }
        catch (Exception ex)
        {
            log.Warning(ex, "Failed to restore party list visibility on dispose.");
        }
    }
}
