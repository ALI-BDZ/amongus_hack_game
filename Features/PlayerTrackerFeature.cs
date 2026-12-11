using System;
using System.Collections.Generic;
using ImposterPeek.Utilities;
using UnityEngine;

namespace ImposterPeek.Features;

/// <summary>
/// Lists every other player by name and draws a world-space tracer from the local
/// player to every selected player, with a live distance readout per target.
/// </summary>
public sealed class PlayerTrackerFeature : IFeature, ISelectableFeature
{
    public static readonly PlayerTrackerFeature Instance = new();

    const float ScanInterval = 0.5f;
    const string TracerPrefix = "ImposterPeekPlayerTracer_";

    static readonly Color TracerColor = new(0.25f, 0.9f, 1f, 1f);

    readonly struct Selection
    {
        public readonly byte Id;
        public readonly string Name;

        public Selection(byte id, string name)
        {
            Id = id;
            Name = name;
        }
    }

    readonly List<Selection> _selected = new();
    readonly List<string> _lines = new();
    readonly List<string> _options = new();
    readonly List<string> _names = new();
    readonly List<byte> _ids = new();

    float _nextScan;
    bool _errorLogged;
    bool _tracerErrorLogged;

    PlayerTrackerFeature() { }

    public string Label => Enabled
        ? $"Player tracker: ON{(_selected.Count > 0 ? $" ({_selected.Count})" : "")}"
        : "Player tracker: OFF";

    public bool Enabled { get; set; }

    public IReadOnlyList<string> Lines => _lines;
    public IReadOnlyList<string> Options => _options;

    public void OnEnabled()
    {
        _nextScan = 0f;
        ScanPlayers();
    }

    public void OnDisabled()
    {
        ClearSelections();
        _lines.Clear();
    }

    public void Tick() { }

    public void LateTick()
    {
        if (!Enabled) return;

        if (Time.time >= _nextScan)
        {
            _nextScan = Time.time + ScanInterval;
            ScanPlayers();
        }

        UpdateStatusAndTracers(PlayerControl.LocalPlayer);
    }

    public bool IsSelected(int index)
    {
        if (index < 0 || index >= _ids.Count) return false;
        return FindSelection(_ids[index], _names[index]) >= 0;
    }

    public void Select(int index)
    {
        if (index < 0 || index >= _ids.Count) return;

        byte id = _ids[index];
        string name = _names[index];

        int existing = FindSelection(id, name);
        if (existing >= 0)
        {
            _selected.RemoveAt(existing);
            HideTracer(id);
            return;
        }

        _selected.Add(new Selection(id, name));
    }

    void ScanPlayers()
    {
        _options.Clear();
        _names.Clear();
        _ids.Clear();

        try
        {
            var local = PlayerControl.LocalPlayer;
            Vector3 origin = local != null ? local.transform.position : new Vector3(0f, 0f, 0f);

            var all = PlayerControl.AllPlayerControls;
            if (all != null)
            {
                foreach (var player in all)
                {
                    if (player == null) continue;

                    var data = player.Data;
                    if (data == null) continue;
                    if (local != null && player.PlayerId == local.PlayerId) continue;

                    string name = data.PlayerName ?? "";
                    _names.Add(name);
                    _ids.Add(player.PlayerId);
                    _options.Add(local != null
                        ? $"{name}  ({GameMath.Distance(origin, player.transform.position):0}m)"
                        : name);
                }
            }
            else
            {
                var gameData = GameData.Instance;
                if (gameData?.AllPlayers != null)
                {
                    foreach (var info in gameData.AllPlayers)
                    {
                        if (info == null || info.Disconnected) continue;
                        if (local != null && info.PlayerId == local.PlayerId) continue;

                        string name = info.PlayerName ?? "";
                        _names.Add(name);
                        _ids.Add(info.PlayerId);
                        _options.Add(name);
                    }
                }
            }

            // Drop selections whose player left or was replaced between rounds.
            for (int i = _selected.Count - 1; i >= 0; i--)
            {
                var selection = _selected[i];
                if (FindOption(selection.Id, selection.Name) >= 0) continue;

                _selected.RemoveAt(i);
                HideTracer(selection.Id);
            }

            _errorLogged = false;
        }
        catch (Exception e)
        {
            if (_errorLogged) return;
            _errorLogged = true;
            Debug.LogError($"[ImposterPeek] Player scan failed: {e}");
        }
    }

    void UpdateStatusAndTracers(PlayerControl local)
    {
        _lines.Clear();

        if (local == null || _selected.Count == 0)
        {
            _lines.Add(_options.Count == 0 ? "No players found." : "Target: none (click a name)");
            return;
        }

        Vector3 origin = local.transform.position;

        for (int i = 0; i < _selected.Count; i++)
        {
            var selection = _selected[i];
            var target = Resolve(selection);
            if (target == null) continue;

            Vector3 to = target.transform.position;
            _lines.Add(
                $"Target: {selection.Name} - {GameMath.Distance(origin, to):0}m " +
                GameMath.CompassDirection(origin, to));

            try
            {
                var line = TracerLine.GetOrCreate(local.gameObject, TracerPrefix + selection.Id);
                if (line != null) TracerLine.Set(line, origin, to, TracerColor);
            }
            catch (Exception e)
            {
                LogTracerError(e);
            }
        }

        if (_lines.Count == 0)
            _lines.Add("Target: none (click a name)");
    }

    static PlayerControl Resolve(Selection selection)
    {
        var all = PlayerControl.AllPlayerControls;
        if (all == null) return null;

        foreach (var player in all)
        {
            if (player == null || player.PlayerId != selection.Id) continue;

            var data = player.Data;
            if (data != null && data.PlayerName == selection.Name) return player;
        }

        return null;
    }

    int FindSelection(byte id, string name)
    {
        for (int i = 0; i < _selected.Count; i++)
            if (_selected[i].Id == id && _selected[i].Name == name) return i;

        return -1;
    }

    int FindOption(byte id, string name)
    {
        for (int i = 0; i < _ids.Count; i++)
            if (_ids[i] == id && _names[i] == name) return i;

        return -1;
    }

    void ClearSelections()
    {
        for (int i = 0; i < _selected.Count; i++)
            HideTracer(_selected[i].Id);

        _selected.Clear();
    }

    void HideTracer(byte id)
    {
        try
        {
            var local = PlayerControl.LocalPlayer;
            if (local != null) TracerLine.Hide(local.gameObject, TracerPrefix + id);
        }
        catch (Exception e)
        {
            LogTracerError(e);
        }
    }

    void LogTracerError(Exception e)
    {
        if (_tracerErrorLogged) return;
        _tracerErrorLogged = true;
        Debug.LogError($"[ImposterPeek] Player tracer failed: {e}");
    }
}
