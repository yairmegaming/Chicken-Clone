using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public partial class GameUIController
{
    private void BuildSettingsPage()
    {
        settingsContent = CreatePage("Settings", "Settings");

        BuildTrialSettings(settingsContent);

        GameObject audioCard = CreateCard(settingsContent, "Audio");
        CreateTextElement(
            audioCard.transform,
            "Audio Description",
            "Master volume affects all game audio",
            16,
            MutedTextColor,
            TextAnchor.MiddleLeft,
            32f);

        audioVolumeSlider = CreateSlider(audioCard.transform);
        audioVolumeSlider.value = savedAudioVolume;
        audioVolumeSlider.onValueChanged.AddListener(SetAudioVolume);

        muteButton = CreateButton(
            audioCard.transform,
            "Mute Audio",
            "Mute",
            ToggleAudioMute,
            SecondaryColor,
            50f);

        CreateButton(
            settingsContent,
            "Open Lifetime Stats",
            "View Lifetime Stats",
            delegate
            {
                lifetimeStatsOverlay.SetActive(true);
                RefreshLifetimeStats();
            },
            AccentColor,
            56f);

        GameObject accountCard = CreateCard(settingsContent, "Account and Cloud Saves");
        accountStatusText = CreateTextElement(
            accountCard.transform,
            "Account Status",
            GetAccountStatus(),
            16,
            MutedTextColor,
            TextAnchor.MiddleLeft,
            42f);
        CreateTextElement(
            accountCard.transform,
            "Cloud Save Guidance",
            "Cloud saves are private to your PlayFab account. Choose explicitly before replacing this device's save.",
            14,
            MutedTextColor,
            TextAnchor.MiddleLeft,
            48f);
        signInSteamButton = CreateButton(
            accountCard.transform,
            "Sign In With Steam",
            "Sign in with Steam",
            delegate
            {
                accountService.BeginSteamSignIn(OnAccountRequestCompleted);
            },
            SecondaryColor,
            48f);
        signInGoogleButton = CreateButton(
            accountCard.transform,
            "Sign In With Google",
            "Sign in with Google",
            delegate
            {
                accountService.BeginGoogleSignIn(OnAccountRequestCompleted);
            },
            SecondaryColor,
            48f);
        signOutButton = CreateButton(
            accountCard.transform,
            "Sign Out",
            "Sign out on this device",
            delegate
            {
                accountService.SignOut(OnAccountRequestCompleted);
            },
            SecondaryColor,
            48f);
        linkSteamButton = CreateButton(
            accountCard.transform,
            "Link Steam Account",
            "Link Steam to this account",
            delegate
            {
                accountService.BeginSteamLink(OnAccountRequestCompleted);
            },
            SecondaryColor,
            48f);
        linkGoogleButton = CreateButton(
            accountCard.transform,
            "Link Google Account",
            "Link Google to this account",
            delegate
            {
                accountService.BeginGoogleLink(OnAccountRequestCompleted);
            },
            SecondaryColor,
            48f);
        refreshCloudButton = CreateButton(
            accountCard.transform,
            "Refresh Cloud Save",
            "Check cloud save",
            delegate
            {
                accountService.RefreshCloudSave(OnAccountRequestCompleted);
            },
            SecondaryColor,
            48f);
        loadCloudButton = CreateButton(
            accountCard.transform,
            "Load Cloud Save",
            "Load cloud save on this device",
            delegate
            {
                accountService.LoadCloudSave(gameManagerBehaviour.main_game_manager, OnAccountRequestCompleted);
            },
            AccentColor,
            48f);
        uploadCloudButton = CreateButton(
            accountCard.transform,
            "Upload Local Save",
            "Replace cloud save with this device",
            delegate
            {
                accountService.UploadLocalSave(gameManagerBehaviour.main_game_manager, OnAccountRequestCompleted);
            },
            AccentColor,
            48f);
    }

    private void BuildLifetimeStatsOverlay(Transform parent)
    {
        lifetimeStatsOverlay = CreatePanel(
            parent,
            "Lifetime Stats Overlay",
            new Color(0.02f, 0.03f, 0.025f, 0.90f),
            Vector2.zero,
            Vector2.one,
            Vector2.zero,
            Vector2.zero);

        GameObject card = CreatePanel(
            lifetimeStatsOverlay.transform,
            "Lifetime Stats Card",
            PanelColor,
            new Vector2(0.18f, 0.14f),
            new Vector2(0.82f, 0.86f),
            Vector2.zero,
            Vector2.zero);
        VerticalLayoutGroup layout = card.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(24, 24, 20, 20);
        layout.spacing = 12f;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;

        CreateTextElement(
            card.transform,
            "Lifetime Stats Title",
            "Lifetime Stats",
            28,
            AccentColor,
            TextAnchor.MiddleCenter,
            48f);
        lifetimeStatsText = CreateTextElement(
            card.transform,
            "Lifetime Stats Values",
            string.Empty,
            19,
            TextColor,
            TextAnchor.UpperLeft,
            250f);
        CreateButton(
            card.transform,
            "Close Lifetime Stats",
            "Close",
            delegate { lifetimeStatsOverlay.SetActive(false); },
            SecondaryColor,
            50f);

        lifetimeStatsOverlay.SetActive(false);
    }

    private string GetAccountStatus()
    {
        return accountService == null
            ? "Account service is unavailable."
            : accountService.AccountStatus;
    }

    private void OnAccountRequestCompleted(bool success, string message)
    {
        if (accountStatusText != null)
        {
            accountStatusText.text = GetAccountStatus();
        }

        ShowStatusMessage(message);
        RefreshAccountControls();
    }

    private void RefreshAccountControls()
    {
        if (accountService == null)
        {
            return;
        }

        if (accountStatusText != null)
        {
            accountStatusText.text = accountService.AccountStatus;
        }

        bool signedIn = accountService.IsSignedIn;
        bool ready = signedIn && !accountService.IsBusy;
        if (signInSteamButton != null)
        {
            signInSteamButton.interactable = !signedIn && !accountService.IsBusy;
        }

        if (signInGoogleButton != null)
        {
            signInGoogleButton.interactable = !signedIn && !accountService.IsBusy;
        }

        if (signOutButton != null)
        {
            signOutButton.interactable = signedIn && !accountService.IsBusy;
        }

        if (linkSteamButton != null)
        {
            linkSteamButton.interactable = ready;
        }

        if (linkGoogleButton != null)
        {
            linkGoogleButton.interactable = ready;
        }

        if (refreshCloudButton != null)
        {
            refreshCloudButton.interactable = ready;
        }

        if (loadCloudButton != null)
        {
            loadCloudButton.interactable = ready && accountService.HasCloudSave;
        }

        if (uploadCloudButton != null)
        {
            uploadCloudButton.interactable = ready;
        }
    }

    private void RefreshLifetimeStats()
    {
        if (lifetimeStatsText == null || lifetimeStatsOverlay == null || !lifetimeStatsOverlay.activeSelf)
        {
            return;
        }

        lifetimeStatsText.text =
            "Lifetime earnings: " + FormatCurrency(Game.lifetime_earnings)
            + "\nLifetime Spirit Essence delivered: " + FormatNumber(Game.lifetime_essence_delivered)
            + "\nLifetime spirits summoned: " + FormatNumber(Game.lifetime_spirits_summoned)
            + "\nLifetime academy spending: " + FormatCurrency(Game.lifetime_academy_spending)
            + "\nAscensions: " + FormatNumber(Game.lifetime_ascensions)
            + "\nAwakening Sigils: " + FormatNumber(Game.awakening_sigil_count)
            + "\nHighest essence tier: " + Game.maximum_essence_tier_reached
            + "\nAcademy Marks: " + Game.academy_marks
            + "\nResonance Shards: " + Game.resonance_shards
            + "\nTime played: " + FormatDuration(Game.lifetime_playtime_seconds);
    }

    private void SetAudioVolume(float volume)
    {
        savedAudioVolume = volume;
        PlayerPrefs.SetFloat("SpiritAcademy.AudioVolume", savedAudioVolume);
        if (!audioMuted)
        {
            AudioListener.volume = volume;
        }

        PlayerPrefs.Save();
    }

    private void ToggleAudioMute()
    {
        audioMuted = !audioMuted;
        PlayerPrefs.SetInt("SpiritAcademy.AudioMuted", audioMuted ? 1 : 0);
        AudioListener.volume = audioMuted ? 0f : audioVolumeSlider.value;
        SetButtonText(muteButton, audioMuted ? "Unmute Audio" : "Mute Audio");
        PlayerPrefs.Save();
    }
}
