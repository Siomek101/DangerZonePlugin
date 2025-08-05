using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Entities.Constants;
using CounterStrikeSharp.API.Modules.Utils;

namespace DangerZonePlugin
{
    public partial class DangerZone : BasePlugin
    {
        bool tw = false;
        int tick = 0;
        void Tick()
        {

            // garbage collect
            if(tick%10==0) for (int i = 0; i < players.Count; i++)
            {
                if (players[i] == null || !players[i].IsValid)
                {
                    players.RemoveAt(i);
                    i--;
                }
            }

            tick++;
            tw = !tw;
            int alive = 0;
            if (readyToSpawnBeams && !IsWarmup) BeamSpawn();

            foreach (var item in bump_mines.FindAll((a) => a.TickEnabled))
            {
                item.OnTick();
            }
            foreach (var item in weapon_crates.FindAll((a) => a.TickEnabled))
            {
                item.OnTick();
            }

            List<CCSPlayerController> playerCtrls = Utilities.GetPlayers();
            foreach (var plCtrl in playerCtrls)
            {
                if (plCtrl == null) continue;


                DZPlayer dzPlayer = DZPlayer.FindByPlayerController(plCtrl, players.ToArray());

                if (dzPlayer.SocketIOConnectionCode == "" && dzPlayer.Player!.Team != CsTeam.Spectator)
                {
                    dzPlayer.Player!.ChangeTeam(CsTeam.Spectator);
                    dzPlayer.Player!.PrintToChat("Please get the Connection code first! Go to http://srv.scrooge2025.pl:2060 get the connection code, and paste it into the console.");
                    continue;
                }
                else if (dzPlayer.Player!.Team == CsTeam.Spectator)
                {
                    if (dzPlayer.SocketIOConnectionCode != "")
                    {
                        dzPlayer.Player!.ChangeTeam(CsTeam.Terrorist);
                        Server.NextFrame(() =>
                        {
                            dzPlayer.Player!.ChangeTeam(CsTeam.CounterTerrorist);
                            dzPlayer.Player!.Respawn();
                        });
                    }
                    else
                        continue;
                }

                if (dzPlayer.drone != null && dzPlayer.drone.IsValid && dzPlayer.targetsDrone && dzPlayer.droneHealth > 0)
                {
                    //var diff = new Vector(plCtrl.PlayerPawn.Value!.AbsOrigin.X- dzPlayer.drone.AbsOrigin.X, plCtrl.PlayerPawn.Value!.AbsOrigin.Y - dzPlayer.drone.AbsOrigin.Y, plCtrl.PlayerPawn.Value!.AbsOrigin.Z - dzPlayer.drone.AbsOrigin.Z + 200);
                    var ab = new Vector(dzPlayer.drone.AbsOrigin!.X, dzPlayer.drone.AbsOrigin.Y, dzPlayer.drone.AbsOrigin.Z);
                    var vel = new Vector(0, 0, 0);
                    //ab.Add(diff / 20);

                    plCtrl.PlayerPawn.Value!.Teleport(velocity: Vector.Zero);

                    if (plCtrl.Buttons.HasFlag(PlayerButtons.Forward)) vel = Util.CalculatePositionInFront(ab, plCtrl.PlayerPawn.Value!.V_angle, plCtrl.Buttons.HasFlag(PlayerButtons.Speed) ? 10 : 5, 0);

                    if (plCtrl.Buttons.HasFlag(PlayerButtons.Duck)) vel.Add(new Vector(0, 0, -3));
                    if (plCtrl.Buttons.HasFlag(PlayerButtons.Jump)) vel.Add(new Vector(0, 0, 3));
                    ab.Add(vel);

                    dzPlayer.drone.Teleport(ab, plCtrl.PlayerPawn.Value!.V_angle, vel);


                }

                if (tick % 3 != 0) return;

                if (tw) return;

                bool hasExoJump = dzPlayer.Items.HasFlag(DZPlayer.DZItems.ExoJump);
                bool hasParachute = dzPlayer.Items.HasFlag(DZPlayer.DZItems.Parachute);
                bool hasStartParachute = dzPlayer.Items.HasFlag(DZPlayer.DZItems.StartParachute);

                if (!plCtrl.PawnIsAlive)
                {
                    dzPlayer.Items = DZPlayer.DZItems.None;
                    dzPlayer.StartPerk = DZPlayer.DZPerks.None;
                    continue;
                }

                alive++;

                CCSPlayer_ItemServices services = new CCSPlayer_ItemServices(plCtrl.PlayerPawn.Value!.ItemServices!.Handle);

                var bumpMinesRem = bump_mines.FindAll((a) => !a.IsValid || (a.IsActive && Util.CalculateDistance(a.AbsOrigin, plCtrl.PlayerPawn.Value.AbsOrigin!) < 80));
                foreach (var bumpMine in bumpMinesRem)
                {
                    if (!bumpMine.IsValid)
                    {
                        continue;
                    }

                    // Fake it till you make it
                    Vector pos = (bumpMine.AbsOrigin - new Vector(0, 0, 100));

                    AddTimer(0.4f, () =>
                    {
                        Vector curVel = plCtrl.PlayerPawn.Value.AbsVelocity;
                        Vector diff = plCtrl.PlayerPawn.Value.AbsOrigin! - pos;
                        float len = diff.Length();
                        Vector nAng = diff / len;
                        Vector vel = curVel + nAng * 1000;
                        plCtrl.PlayerPawn.Value.Teleport(null, null, vel);

                    });

                    bumpMine.RealEntity!.EmitSound("Flashbang.Explode");
                    //PlaySound("Flashbang.Explode", bumpMine.AbsOrigin);

                }

                foreach (var bumpMine in bumpMinesRem)
                {
                    bump_mines.Remove(bumpMine);
                    AddTimer(5, () =>
                    {
                        if (bumpMine.IsValid) bumpMine.Remove();
                    });
                }

                int buyID = dzPlayer.buyID;

                if (dzPlayer.StartPerk.HasFlag(DZPlayer.DZPerks.BonusExploreMoney))
                {
                    float exploreDistance = Util.CalculateDistanceNH(plCtrl.PlayerPawn.Value.AbsOrigin!, dzPlayer.lastExplorePos);

                    dzPlayer.exploreDistance += exploreDistance;

                    dzPlayer.lastExplorePos = new Vector(plCtrl.PlayerPawn.Value.AbsOrigin!.X, plCtrl.PlayerPawn.Value.AbsOrigin.Y, plCtrl.PlayerPawn.Value.AbsOrigin.Z);

                    if (dzPlayer.exploreDistance >= 5000)
                    {

                        plCtrl!.InGameMoneyServices!.Account += 200;
                        Utilities.SetStateChanged(plCtrl, "CCSPlayerController", "m_pInGameMoneyServices");
                        plCtrl.PrintToChat($"\x04+$200 \x01- Bonus for exploring");

                        UpdPlayerMoney(dzPlayer, plCtrl.InGameMoneyServices.Account);

                        dzPlayer.exploreDistance = 0;
                    }

                }

                if (plCtrl.Buttons.HasFlag(PlayerButtons.Use) || dzPlayer.perkGetTime.CompareTo(DateTime.Now) >= 0 || dzPlayer.tabletMenuID == 3)
                {
                    dzPlayer.freezeMsg = DateTime.Now.AddMinutes(10);
                    if (plCtrl.Buttons.HasFlag(PlayerButtons.Forward) && !dzPlayer.lastBtns.HasFlag(PlayerButtons.Forward))
                    {
                        DZ_Up(dzPlayer);
                    }
                    else if (plCtrl.Buttons.HasFlag(PlayerButtons.Back) && !dzPlayer.lastBtns.HasFlag(PlayerButtons.Back))
                    {

                        DZ_Down(dzPlayer);
                    }
                    else if (plCtrl.Buttons.HasFlag(PlayerButtons.Moveleft) && !dzPlayer.lastBtns.HasFlag(PlayerButtons.Moveleft))
                    {
                        DZ_Select(dzPlayer);
                    }
                }
                else if (dzPlayer.lastBtns.HasFlag(PlayerButtons.Use))
                {

                    dzPlayer.freezeMsg = DateTime.MinValue;
                }
                dzPlayer.lastBtns = plCtrl.Buttons;

                float distFromDZ = dangerZoneDist - Util.CalculateDistanceNH(new Vector(randomizedpos[0], randomizedpos[1], 0), plCtrl.PlayerPawn.Value.AbsOrigin!);
                if (distFromDZ < 0)
                {

                    if (dzPlayer.dzDamageTime.CompareTo(DateTime.Now) < 0)
                    {
                        plCtrl!.PlayerPawn.Value!.Health -= 3;
                        //PlaySound("sounds/player/player_damagebody_08.vsnd", plCtrl.PlayerPawn.Value.AbsOrigin);
                        plCtrl.ExecuteClientCommand($"play sounds/player/player_damagebody_0{Random.Shared.Next(4, 9)}.vsnd");
                        if (plCtrl!.PlayerPawn.Value!.Health <= 0)
                        {
                            plCtrl.CommitSuicide(true, true);
                        }

                        Utilities.SetStateChanged(plCtrl!.PlayerPawn.Value!, "CBaseEntity", "m_iHealth");
                        dzPlayer.dzDamageTime = DateTime.Now.AddSeconds(0.6);
                    }
                }

                string print = "";
                if (dzPlayer.perkGetTime.CompareTo(DateTime.Now) >= 0)
                {


                    if (!casual_mode) plCtrl.PlayerPawn.Value.Teleport(dzPlayer.SpawnVec, QAngle.Zero, Vector.Zero);

                    var print2 = $"Starting perk - {Math.Ceiling(dzPlayer.perkGetTime.Subtract(DateTime.Now).TotalSeconds)} (W - up, S - down)" +
                            $"<br>{(buyID == 0 ? "> " : "")}Exojump" +
                            $"<br>{(buyID == 1 ? "> " : "")}Parachute" +
                            $"<br>{(buyID == 2 ? "> " : "")}Armor + Kevlar" +
                            $"<br>{(buyID == 3 ? "> " : "")}Medi-Shot" +
                            $"<br>{(buyID == 4 ? "> " : "")}Taser" +
                            $"<br>{(buyID == 5 ? "> " : "")}Bonus Explore $";

                    plCtrl.PrintToCenterHtml(print2);

                    plCtrl!.PlayerPawn.Value!.Health = 100;
                    Utilities.SetStateChanged(plCtrl!.PlayerPawn.Value!, "CBaseEntity", "m_iHealth");

                    print = "";
                }
                else if (!dzPlayer.gotPerks)
                {

                    dzPlayer.StartPerk = dzPlayer.buyID switch
                    {
                        0 => DZPlayer.DZPerks.ExoJump,
                        1 => DZPlayer.DZPerks.Parachute,
                        2 => DZPlayer.DZPerks.KevlarHelmet,
                        3 => DZPlayer.DZPerks.MediShot,
                        4 => DZPlayer.DZPerks.Zeus,
                        5 => DZPlayer.DZPerks.BonusExploreMoney,
                        _ => DZPlayer.DZPerks.ExoJump
                    };
                    switch (dzPlayer.buyID)
                    {
                        case 0:
                            dzPlayer.Items |= DZPlayer.DZItems.ExoJump;
                            break;
                        case 1:
                            dzPlayer.Items |= DZPlayer.DZItems.Parachute;
                            break;
                        case 2:
                            plCtrl.PlayerPawn.Value.ArmorValue = 100;
                            services.HasHelmet = true;
                            Utilities.SetStateChanged(plCtrl.PlayerPawn.Value, "CCSPlayerPawn", "m_ArmorValue");
                            Utilities.SetStateChanged(plCtrl.PlayerPawn.Value, "CBasePlayerPawn", "m_pItemServices");
                            break;
                        case 3:
                            plCtrl.GiveNamedItem(CsItem.Healthshot);
                            break;
                        case 4:
                            plCtrl.GiveNamedItem(CsItem.Zeus);
                            break;
                        case 5:
                            break;
                        default:
                            dzPlayer.Items |= DZPlayer.DZItems.ExoJump;
                            break;
                    }
                    ;

                    if (casual_mode)
                    {
                        plCtrl!.InGameMoneyServices!.Account = 10000;
                        Utilities.SetStateChanged(plCtrl, "CCSPlayerController", "m_pInGameMoneyServices");
                        UpdPlayerMoney(dzPlayer, plCtrl.InGameMoneyServices.Account);
                    }


                    dzPlayer.Items |= DZPlayer.DZItems.StartParachute;



                    dzPlayer.freezeMsg = DateTime.MinValue;

                    dzPlayer.gotPerks = true;

                }
                else if (dzPlayer.freezeMsg.CompareTo(DateTime.Now) < 0)
                {
                    var exojumpTimeout = Math.Max(0, dzPlayer.exojumpNextUse.Subtract(DateTime.Now).TotalMilliseconds / 100);
                    var strq = "|";

                    var eq = exojumpTimeout;
                    while (eq > 0)
                    {
                        strq += "-";
                        eq--;
                    }

                    strq += "|";

                    print = (IsWarmup ? (WarmupTime <= 0 ? "Warmup" : "Warmup: " + Math.Floor(WarmupTime)) + "<br>" : "") +
                            //"<b style=\"color: red;\">Hold USE key to open tablet</b><br>" +
                            (hasExoJump ? $"<img src='https://static.wikia.nocookie.net/cswikia/images/c/c9/Exojump_hudpng.png/revision/latest/scale-to-width-down/30?cb=20220212220103' >" : "") +
                            (hasParachute ? "<img src='https://static.wikia.nocookie.net/cswikia/images/1/18/Parachute.svg/revision/latest?cb=20190509210015'>" : "") +
                            "<br>" +
                            (hasExoJump ? (hasParachute ? $"{strq} __ " : $"{strq}") : "");
                }
                else
                {
                    switch (dzPlayer.tabletMenuID)
                    {
                        case 0:
                            print = $"{(buyID == 1 ? "> " : "")}Drone:" +
                                    $"<br>{(buyID == 2 ? "> " : "")}Tablet is on" +
                                    $"<br>{(buyID == 3 ? "> " : "")}http://srv.scrooge2025.pl:2060/";
                            break;
                        case 1:
                            var mobilityPackagePrice = 600; // 2 bumpmines
                            if (!hasExoJump) mobilityPackagePrice += 1300;
                            if (!hasParachute) mobilityPackagePrice += 1700;

                            print = $"{(buyID == 1 ? "> " : "")}Mobility Package: {mobilityPackagePrice} " +
                                    $"<br>{(buyID == 2 ? "> " : "")}Drone {(dzPlayer.Items.HasFlag(DZPlayer.DZItems.Drone) && dzPlayer.droneHealth >= 75 ? "Bought" : "$1900")}" +
                                    $"<br>{(buyID == 3 ? "> " : "")}Armor: {(plCtrl.PlayerPawn.Value.ArmorValue == 100 ? (services.HasHelmet ? "Bought" : "Helmet $350") : $"{plCtrl.PlayerPawn.Value.ArmorValue}/100 $650")}" +
                                    $"<br>{(buyID == 4 ? "> " : "")}Health Shot: $500" +
                                    $"<br>{(buyID == 5 ? "> " : "")}-- Sold Out --" +
                                    $"<br>{(buyID == 6 ? "> " : "")}Taser: $200";
                            print = $"{(buyID == 1 ? "> " : "")}The buy menu has been replaced! " +
                                    $"<br>{(buyID == 2 ? "> " : "")}Please go to this website:" +
                                    $"<br>{(buyID == 3 ? "> " : "")}http://srv.scrooge2025.pl:2060/" +
                                    $"<br>{(buyID == 4 ? "> " : "")}Get the connection code" +
                                    $"<br>{(buyID == 5 ? "> " : "")}Open the console using the \"`\" key" +
                                    $"<br>{(buyID == 6 ? "> " : "")}And paste the command.";

                            break;
                        case 2:
                            {
                                var str = (Math.Floor(dzPlayer.exploreDistance) / 100).ToString();
                                if (str.Length == 3) str += "0";
                                print = $"{(buyID == 1 ? "> " : "")}---------------" +
                                        "Explore Distance: " + (dzPlayer.StartPerk.HasFlag(DZPlayer.DZPerks.BonusExploreMoney) ? $"{str}m/50m<br>" : "n/a");

                            }
                            break;
                        case 3:
                            {
                                SetCameraTarget(plCtrl, dzPlayer.drone);
                                plCtrl.PlayerPawn.Value.MoveType = MoveType_t.MOVETYPE_NONE;
                                plCtrl.PlayerPawn.Value.ActualMoveType = MoveType_t.MOVETYPE_NONE;
                                Utilities.SetStateChanged(plCtrl.PlayerPawn.Value, "CBaseEntity", "m_MoveType");

                                if (dzPlayer.droneHealth > 0)
                                {
                                    print = $"Seeing drone<br>Health: {dzPlayer.droneHealth}";
                                    dzPlayer.targetsDrone = true;
                                    var a = plCtrl.PlayerPawn.Value!.AbsOrigin!;
                                    dzPlayer.droneStuckPos = new Vector(a.X, a.Y, a.Z);
                                }
                                else
                                {
                                    print = $"Drone broken. Health: ${dzPlayer.droneHealth}";
                                }
                            }
                            break;
                    }

                    print = $"{(buyID == 0 ? "> " : "")}Close<br>" + print;
                }

                if (print != "") plCtrl.PrintToCenterHtml($"{Math.Max(0, Math.Floor(distFromDZ / 100))}m {(distFromDZ < 200 ? (distFromDZ < 0 ? "You are in danger zone!" : "WARNING") : "")}<br>" + print);


                if (plCtrl.PlayerPawn.IsValid && plCtrl.PlayerPawn.Value != null && (hasExoJump && plCtrl.PlayerPawn.Value.AbsVelocity.Z < -450))
                {
                    Vector vel = new Vector(plCtrl.PlayerPawn.Value.AbsVelocity.X, plCtrl.PlayerPawn.Value.AbsVelocity.Y, plCtrl.PlayerPawn.Value.AbsVelocity.Z);

                    if (vel.Z < -450)
                    {
                        vel.Z += 7;

                        plCtrl.PlayerPawn.Value.Teleport(null, null, vel);
                    }
                }

                if (plCtrl.PlayerPawn.IsValid && plCtrl.PlayerPawn.Value != null && (hasStartParachute || (hasParachute && plCtrl.PlayerPawn.Value.AbsVelocity.Z < -450)))
                {

                    Vector vel = new Vector(plCtrl.PlayerPawn.Value.AbsVelocity.X, plCtrl.PlayerPawn.Value.AbsVelocity.Y, plCtrl.PlayerPawn.Value.AbsVelocity.Z);

                    if (dzPlayer.Parachute == null || !dzPlayer.Parachute.IsValid)
                    {
                        dzPlayer.Parachute = Utilities.CreateEntityByName<CDynamicProp>("prop_dynamic")!;

                        //prop.SetModel("models/weapons/w_eq_bumpmine_dropped.vmdl_c");
                        dzPlayer.Parachute.SetModel("models/props_survival/parachute/chute.vmdl");
                        dzPlayer.Parachute.CBodyComponent!.SceneNode!.Owner!.Entity!.Flags = (uint)(dzPlayer.Parachute.CBodyComponent!.SceneNode!.Owner!.Entity!.Flags & ~(1 << 2));


                        dzPlayer.Parachute.Teleport(plCtrl.PlayerPawn.Value.AbsOrigin);
                        dzPlayer.Parachute.DispatchSpawn();
                    }
                    else
                    {
                        dzPlayer.Parachute.Teleport(plCtrl.PlayerPawn.Value.AbsOrigin);
                    }

                    if (vel.Z < -450)
                    {
                        if (vel.Z < -500)
                            vel.Z += 5;
                        if (vel.Z < -550)
                            vel.Z += 50;
                        vel.Z += 5;

                        plCtrl.PlayerPawn.Value.Teleport(null, null, vel);
                    }

                    if (hasStartParachute)
                    {

                        if (vel.Z > -20)
                        {
                            dzPlayer.Items &= ~DZPlayer.DZItems.StartParachute;

                        }
                        if (vel.Z < -250)
                            vel.Z += 5;
                        if (vel.Z < -300)
                            vel.Z += 10;
                        vel.Z += 5;

                        plCtrl.PlayerPawn.Value.Teleport(null, null, vel);
                    }

                }
                else
                {
                    if (dzPlayer.Parachute != null && dzPlayer.Parachute.IsValid)
                        dzPlayer.Parachute.Teleport(Vector.Zero);
                }

            }

            if (!casual_mode)
            {
                lastDangerZoneWave += 3;
                float abc = lastDangerZoneWave / 2000f;
                float val = (float)Math.Abs(Math.Sin(abc * (Math.PI / 2))) + abc / 2;
                if (!IsWarmup && lastDangerZoneWave % 2000 > 1000)
                {
                    dangerZoneDist -= (alive < 5 ? (alive < 4 ? (alive < 3 ? 0.4f : 0.3f) : 0.2f) : 0.1f) * (10 * val);
                    if (!sentsocketdangerzone)
                    {
                        if (Socket != null && Socket.Connected)
                        {
                            Socket.EmitAsync("wave", Math.Floor(lastDangerZoneWave / 2000f) + 1);
                        }
                        sentsocketdangerzone = true;
                    }
                }
                else if (sentsocketdangerzone)
                {
                    if (Socket != null && Socket.Connected)
                    {
                        Socket.EmitAsync("wave", "Not moving");
                    }
                    sentsocketdangerzone = false;
                }


                if (dangerZoneDist < 400) dangerZoneDist = 400;
            }
        }
    }
}
