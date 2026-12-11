using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImposterPeek.Features;

/// <summary>
/// Lists every impostor in the lobby. Refreshed when enabled and whenever
/// RoleManager.SetRole / PlayerControl.RpcSetRole run (see Patches/RolePatches).
/// </summary>
public sealed class ImposterListFeature : IFeature
{
    public static readonly ImposterListFeature Instance = new();

    static readonly string[] NoImpostorsLine = { "No impostors found." };

    readonly List<string> _lines = new();
    bool _errorLogged;

    ImposterListFeature() { }

    public string Label => $"Imposter list: {(Enabled ? "ON" : "OFF")}";
    public bool Enabled { get; set; }
    public IReadOnlyList<string> Lines => _lines.Count > 0 ? _lines : NoImpostorsLine;

    public void OnEnabled() => Capture();

    public void OnDisabled() => _lines.Clear();

    public void Tick() { }

    public void LateTick() { }

    public void Capture()
    {
        _lines.Clear();

        try
        {
            var all = PlayerControl.AllPlayerControls;
            if (all != null)
            {
                foreach (var player in all)
                {
                    if (player == null) continue;

                    var info = player.Data;
                    if (info == null) continue;

                    var role = info.Role;
                    bool isImpostor = (role != null && role.IsImpostor)
                                      || RoleManager.IsImpostorRole(info.RoleType);
                    if (isImpostor)
                        _lines.Add($"{info.PlayerName}  [{role?.Role.ToString() ?? info.RoleType.ToString()}]");
                }

                _errorLogged = false;
                return;
            }

            var gameData = GameData.Instance;
            if (gameData?.AllPlayers == null) return;

            foreach (var player in gameData.AllPlayers)
            {
                if (player == null) continue;
                if (RoleManager.IsImpostorRole(player.RoleType))
                    _lines.Add(player.PlayerName);
            }

            _errorLogged = false;
        }
        catch (Exception e)
        {
            if (_errorLogged) return;
            _errorLogged = true;
            Debug.LogError($"[ImposterPeek] Impostor capture failed: {e}");
        }
    }
}
