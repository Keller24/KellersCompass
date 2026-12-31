using System;
using BepInEx;
using BepInEx.Configuration;
using Comfort.Common;
using EFT;
using EFT.CameraControl;
using EFT.UI.Screens;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;

#pragma warning disable CS0618

namespace KellersCompass;

/// <summary>Decides when the compass is visible and which way the player is looking.</summary>
public class CompassHud : MonoBehaviour
{
    private const float RetrySeconds = 1f;

    private CompassStrip _strip;
    private Camera _camera;
    private LevelSettings _level;
    private float _northX, _northZ, _nextLevelSearch, _pausedUntil;
    private bool _hasNorth, _dirty;
    private string _lastError;

    public CompassHud(IntPtr pointer) : base(pointer) { }

    private void Awake()
    {
        Plugin.Show.ConfigFile.SettingChanged += OnSettingChanged;
    }

    private void OnDestroy()
    {
        Plugin.Show.ConfigFile.SettingChanged -= OnSettingChanged;
        _strip?.Destroy();
        _strip = null;
    }

    [HideFromIl2Cpp]
    private void OnSettingChanged(object sender, SettingChangedEventArgs args) => _dirty = true;

    // After the game has moved the camera for this frame.
    private void LateUpdate()
    {
        if (Time.unscaledTime < _pausedUntil) return;
        try
        {
            if (Pressed(Plugin.ToggleKey.Value)) Plugin.Show.Value = !Plugin.Show.Value;
            Refresh();
        }
        catch (Exception ex)
        {
            // A HUD must never flood the log or stop the raid. Hide, wait, and try again.
            _pausedUntil = Time.unscaledTime + 5f;
            if (ex.Message != _lastError) Plugin.Logger.LogError(ex);
            _lastError = ex.Message;
            _strip?.SetVisible(false);
        }
    }

    private void Refresh()
    {
        if (!ShouldShow() || !FindNorth() || !FindCamera())
        {
            _strip?.SetVisible(false);
            return;
        }

        if (_dirty || _strip == null || !_strip.Alive)
        {
            _dirty = false;
            _strip?.Destroy();
            _strip = new CompassStrip();
        }

        Vector3 view = _camera.transform.forward;
        float heading = Heading.Between(_northX, _northZ, view.x, view.z);
        if (!float.IsNaN(heading)) _strip.SetHeading(heading);
        _strip.SetVisible(true);
    }

    private static bool ShouldShow()
    {
        if (!Plugin.Show.Value || !Singleton<GameWorld>.Instantiated) return false;
        GameWorld world = Singleton<GameWorld>.Instance;
        Player player = world == null ? null : world.MainPlayer;
        if (player == null) return false;

        EftScreenManager screens = EftScreenManager.Instance;
        if (screens == null) return false;
        if (player.TryCast<HideoutPlayer>() != null)
            return Plugin.ShowInHideout.Value && screens.CheckCurrentScreen(EEftScreenType.Hideout);

        // The inventory, the map and the pause menu are all screens of their own, so this hides the compass behind them.
        return screens.CheckCurrentScreen(EEftScreenType.BattleUI)
               && !player.IsInventoryOpened
               && player.HealthController is { IsAlive: true };
    }

    private bool FindNorth()
    {
        // Unity's own null check, which is also true for the settings of a map that has been unloaded.
        if (_level != null) return _hasNorth;
        if (Time.unscaledTime < _nextLevelSearch) return false;
        _nextLevelSearch = Time.unscaledTime + RetrySeconds;

        _hasNorth = false;
        _level = Singleton<LevelSettings>.Instantiated ? Singleton<LevelSettings>.Instance : null;
        if (_level == null) _level = FindObjectOfType<LevelSettings>();
        if (_level == null) return false;

        Vector3 north = _level.NorthVector;
        _northX = north.x;
        _northZ = north.z;
        _hasNorth = !float.IsNaN(Heading.Between(_northX, _northZ, 0f, 1f));
        if (_hasNorth) Plugin.Logger.LogInfo($"North on this map: ({north.x:F3}, {north.z:F3}), map setting {_level.NorthDirection:F1}.");
        else Plugin.Logger.LogWarning("This map has no usable north, so the compass stays hidden.");
        return _hasNorth;
    }

    private bool FindCamera()
    {
        if (_camera != null) return true;
        ICameraManager manager = CameraManager.Instance;
        _camera = manager?.Camera;
        return _camera != null;
    }

    // KeyboardShortcut.IsDown ignores the press while any other key is held, such as W when running.
    [HideFromIl2Cpp]
    private static bool Pressed(KeyboardShortcut shortcut)
    {
        if (shortcut.MainKey == KeyCode.None || !UnityInput.Current.GetKeyDown(shortcut.MainKey)) return false;
        foreach (KeyCode key in shortcut.Modifiers)
            if (!UnityInput.Current.GetKey(key)) return false;
        return true;
    }
}
