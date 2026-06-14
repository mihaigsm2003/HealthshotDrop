using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Timers;
using CounterStrikeSharp.API.Modules.Utils;
using Microsoft.Extensions.Logging;
using System;

namespace HealthshotDrop;

public class HealthshotDrop : BasePlugin
{
    public override string ModuleName => "Healthshot Drop";
    public override string ModuleVersion => "1.0.0";
    public override string ModuleAuthor => "GSM-RO";

    public override void Load(bool hotReload)
    {
        Logger.LogInformation("[HealthshotDrop] Plugin loaded successfully!");
       
        // Pentru tasta G + !drop în chat
        AddCommandListener("drop", OnDrop, HookMode.Pre);
        AddCommandListener("drop", OnDropPost, HookMode.Post);
        
        // Comanda css_drop
        AddCommand("css_drop", "Drop healthshot", CommandDropHealthshot);
    }

    private HookResult OnDrop(CCSPlayerController? player, CommandInfo info)
    {
        return CheckAndDropHealthshot(player);
    }

    private HookResult OnDropPost(CCSPlayerController? player, CommandInfo info)
    {
        return CheckAndDropHealthshot(player);
    }

    [CommandHelper(whoCanExecute: CommandUsage.CLIENT_AND_SERVER)]
    private void CommandDropHealthshot(CCSPlayerController? player, CommandInfo info)
    {
        CheckAndDropHealthshot(player);
    }

    private HookResult CheckAndDropHealthshot(CCSPlayerController? player)
    {
        if (player == null || !player.IsValid || !player.PawnIsAlive)
            return HookResult.Continue;

        var pawn = player.PlayerPawn?.Value;
        if (pawn == null || !pawn.IsValid)
            return HookResult.Continue;

        var activeWeapon = pawn.WeaponServices?.ActiveWeapon?.Value;
        if (activeWeapon == null || !activeWeapon.IsValid || activeWeapon.DesignerName != "weapon_healthshot")
        {
            player.PrintToChat($" {ChatColors.Red}[Healthshot] {ChatColors.White}You must be holding the Healthshot to drop it!");
            return HookResult.Continue;
        }

        player.DropActiveWeapon();

        AddTimer(0.04f, () => AdjustDroppedHealthshot(pawn));

        player.PrintToChat($" {ChatColors.Green}[Healthshot] {ChatColors.Gold}You have successfully dropped the Healthshot!");

        return HookResult.Handled;
    }

    private void AdjustDroppedHealthshot(CCSPlayerPawn pawn)
    {
        if (!pawn.IsValid) return;

        var weapons = Utilities.FindAllEntitiesByDesignerName<CBasePlayerWeapon>("weapon_healthshot");

        foreach (var weapon in weapons)
        {
            if (!weapon.IsValid) continue;

            var weaponOrigin = weapon.AbsOrigin ?? Vector.Zero;
            var playerOrigin = pawn.AbsOrigin ?? Vector.Zero;

            if ((weaponOrigin - playerOrigin).Length() < 150)
            {
                var angles = pawn.AbsRotation ?? new QAngle(0, 0, 0);

                double yaw = angles.Y * Math.PI / 180.0;
                var forward = new Vector(
                    (float)(Math.Cos(yaw) * 30),
                    (float)(Math.Sin(yaw) * 30),
                    0
                );

                var newPos = playerOrigin + new Vector(0, 0, 24) + forward;
                var velocity = forward * 4.8f + new Vector(0, 0, 110);

                weapon.Teleport(newPos, angles, velocity);
                break;
            }
        }
    }
}