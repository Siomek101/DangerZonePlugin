using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Entities.Constants;
using CounterStrikeSharp.API.Modules.Utils;
using CS2MenuManager.API.Class;

namespace DangerZonePlugin
{
    public partial class DangerZone : BasePlugin
    {
        bool tw = false;
        int tick = 0;
        public const string WEBSITE = "https://TODO:2137";
        void Tick()
        {

            // garbage collect
            if (tick % 10 == 0) for (int i = 0; i < players.Count; i++) if (players[i] == null || !players[i].IsValid) { players.RemoveAt(i); i--; }


            tick++; tw = !tw; // up the tick
            int alive = 0; // temp var to check how many players are alive
            if (readyToSpawnBeams && !IsWarmup) BeamSpawn(); // Spawn Zone beams if ready and not in warmup

            foreach (var item in fakeents.FindAll((a) => a.TickEnabled)) 
                item.OnTick(); // update all fake entities


            List<CCSPlayerController> playerCtrls = Utilities.GetPlayers();
            foreach (var plCtrl in playerCtrls) // loop through all players
            {
                if (plCtrl == null || !plCtrl.IsValid) continue; // skip if player is null or not valid

                DZPlayer dzPlayer = DZPlayer.FindByPlayerController(plCtrl, [.. players]); // find or create the DZPlayer for the player controller

                if (dzPlayer.SocketIOConnectionCode == "" && dzPlayer.Player!.Team != CsTeam.Spectator) // if the player does not have a connection code and is not a spectator
                {
                    plCtrl.ChangeTeam(CsTeam.Spectator); // change the player to spectator team and send a message
                    plCtrl.PrintToChat("Please get the Connection code first! Go to " + WEBSITE + " get the connection code, and paste it into the console.");
                    continue;
                }
                else if (dzPlayer.Player!.Team == CsTeam.Spectator)
                {
                    if (dzPlayer.SocketIOConnectionCode != "") 
                        Server.NextFrame(() =>
                        {
                            // if the player has a connection code, change the team to ct and respawn
                            plCtrl.ChangeTeam(CsTeam.CounterTerrorist); 
                            plCtrl.Respawn();

                        });
                    else continue;
                }

                if (dzPlayer.drone != null && dzPlayer.drone.IsValid && dzPlayer.targetsDrone && dzPlayer.droneHealth > 0) // move the drone
                {
                    var ab = new Vector(dzPlayer.drone.AbsOrigin!.X, dzPlayer.drone.AbsOrigin.Y, dzPlayer.drone.AbsOrigin.Z);
                    var vel = new Vector(0, 0, 0);

                    if (plCtrl.Buttons.HasFlag(PlayerButtons.Forward)) vel = Util.CalculatePositionInFront(ab, plCtrl.PlayerPawn.Value!.V_angle, plCtrl.Buttons.HasFlag(PlayerButtons.Speed) ? 10 : 5, 0);
                    if (plCtrl.Buttons.HasFlag(PlayerButtons.Duck)) vel.Add(new Vector(0, 0, -3));
                    if (plCtrl.Buttons.HasFlag(PlayerButtons.Jump)) vel.Add(new Vector(0, 0, 3));
                    ab.Add(vel);

                    dzPlayer.drone.Teleport(ab, plCtrl.PlayerPawn.Value!.V_angle, vel);


                }

                bool hasExoJump = dzPlayer.Items.HasFlag(DZPlayer.DZItems.ExoJump),
                     hasParachute = dzPlayer.Items.HasFlag(DZPlayer.DZItems.Parachute),
                     hasStartParachute = dzPlayer.Items.HasFlag(DZPlayer.DZItems.StartParachute);

                if (!plCtrl.PawnIsAlive)
                {
                    dzPlayer.Items = DZPlayer.DZItems.None;
                    dzPlayer.StartPerk = DZPlayer.DZPerks.None;
                    continue;
                }

                alive++; // count alive players

                if (tick % 3 != 0 || tw) return; // return if not 3rd tick or if tw is true (to alternate ticks)

                CCSPlayer_ItemServices services = new CCSPlayer_ItemServices(plCtrl.PlayerPawn.Value!.ItemServices!.Handle);

                var bumpMinesRem = bump_mines.FindAll((a) => !a.IsValid || (a.IsActive && Util.CalculateDistance(a.AbsOrigin, plCtrl.PlayerPawn.Value.AbsOrigin!) < 80));
                foreach (var bumpMine in bumpMinesRem)
                {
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

                    bumpMine.RealEntity!.EmitSound("Flashbang.Explode"); // TODO: play real bumpmine sound and not flashbang sound

                }

                foreach (var bumpMine in bumpMinesRem)
                {
                    fakeents.Remove(bumpMine);
                    bump_mines.Remove(bumpMine);
                    if (bumpMine.IsValid) AddTimer(5, () =>
                    {
                        if (bumpMine.IsValid) bumpMine.Remove();
                    });
                }

                int buyID = dzPlayer.buyID;
                if (dzPlayer.StartPerk.HasFlag(DZPlayer.DZPerks.BonusExploreMoney))
                {
                    var currentPos = plCtrl.PlayerPawn.Value.AbsOrigin!;
                    float exploreDistance = Util.CalculateDistanceNH(currentPos, dzPlayer.lastExplorePos);

                    dzPlayer.exploreDistance += exploreDistance;
                    dzPlayer.lastExplorePos = new Vector(currentPos.X, currentPos.Y, currentPos.Z);

                    if (dzPlayer.exploreDistance >= 5000)
                    {
                        plCtrl!.InGameMoneyServices!.Account += 200;
                        Utilities.SetStateChanged(plCtrl, "CCSPlayerController", "m_pInGameMoneyServices");
                        plCtrl.PrintToChat("\x04+$200 \x01- Bonus for exploring");

                        UpdPlayerMoney(dzPlayer, plCtrl.InGameMoneyServices.Account);
                        dzPlayer.exploreDistance = 0;
                    }
                }

                var menu = MenuManager.GetActiveMenu(plCtrl);
                var nomenu = menu == null; // check if there is no active menu for the player
                if (plCtrl.Buttons.HasFlag(PlayerButtons.Use) && !dzPlayer.lastBtns.HasFlag(PlayerButtons.Use) && nomenu)
                {
                    tabletMenu.Display(plCtrl, 300);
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

                    plCtrl!.PlayerPawn.Value!.Health = 100;
                    Utilities.SetStateChanged(plCtrl!.PlayerPawn.Value!, "CBaseEntity", "m_iHealth");

                }
                else if (!dzPlayer.gotPerks) // add perks
                {

                    switch (dzPlayer.StartPerk)
                    {
                        case DZPlayer.DZPerks.Parachute:
                            dzPlayer.Items |= DZPlayer.DZItems.Parachute;
                            break;
                        case DZPlayer.DZPerks.KevlarHelmet:
                            plCtrl.PlayerPawn.Value.ArmorValue = 100;
                            services.HasHelmet = true;
                            Utilities.SetStateChanged(plCtrl.PlayerPawn.Value, "CCSPlayerPawn", "m_ArmorValue");
                            Utilities.SetStateChanged(plCtrl.PlayerPawn.Value, "CBasePlayerPawn", "m_pItemServices");
                            break;
                        case DZPlayer.DZPerks.MediShot:
                            plCtrl.GiveNamedItem(CsItem.Healthshot);
                            break;
                        case DZPlayer.DZPerks.Zeus:
                            plCtrl.GiveNamedItem(CsItem.Zeus);
                            break;
                        case DZPlayer.DZPerks.BonusExploreMoney:
                            break;
                        case DZPlayer.DZPerks.ExoJump:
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
                else if (nomenu) // no cs2menumanager menu -> show items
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
                if(!nomenu && menu!.Menu == droneMenu) // enable drone if in drone menu
                {
                    SetCameraTarget(plCtrl, dzPlayer.drone);
                    if (plCtrl.PlayerPawn.Value.MoveType != MoveType_t.MOVETYPE_NONE)
                    {
                        plCtrl.PlayerPawn.Value.MoveType = MoveType_t.MOVETYPE_NONE;
                        plCtrl.PlayerPawn.Value.ActualMoveType = MoveType_t.MOVETYPE_NONE;
                        Utilities.SetStateChanged(plCtrl.PlayerPawn.Value, "CBaseEntity", "m_MoveType");
                    }
                    dzPlayer.targetsDrone = true;
                    

                    menu.Menu.ItemOptions[0].Text = $"HP: {dzPlayer.droneHealth}";
                } else if(dzPlayer.targetsDrone) // disable drone if not in drone menu
                {
                    SetCameraTarget(dzPlayer.Player);
                    dzPlayer.Player.PlayerPawn.Value!.MoveType = MoveType_t.MOVETYPE_WALK;
                    dzPlayer.Player.PlayerPawn.Value.ActualMoveType = MoveType_t.MOVETYPE_WALK;
                    Utilities.SetStateChanged(dzPlayer.Player.PlayerPawn.Value, "CBaseEntity", "m_MoveType");

                    dzPlayer.targetsDrone = false;
                }

                // Print the danger zone distance, warning and items if needed
                if (print != "" && nomenu) 
                    plCtrl.PrintToCenterHtml(
                        $"{Math.Max(0, Math.Floor(distFromDZ / 100))}m " +
                        $"{(distFromDZ < 200 ? (distFromDZ < 0 ? "You are in danger zone!" : "WARNING") : "")}<br>" + print
                    );

                // Slow down the player if they have exojump and are falling too fast
                if (plCtrl.PlayerPawn.IsValid && plCtrl.PlayerPawn.Value != null && (hasExoJump && !hasParachute && !hasStartParachute && plCtrl.PlayerPawn.Value.AbsVelocity.Z < -450))
                {
                    Vector vel = new Vector(plCtrl.PlayerPawn.Value.AbsVelocity.X, plCtrl.PlayerPawn.Value.AbsVelocity.Y, plCtrl.PlayerPawn.Value.AbsVelocity.Z);
                    if (vel.Z < -450)
                    {
                        vel.Z += 7;

                        plCtrl.PlayerPawn.Value.Teleport(null, null, vel);
                    }
                }


                // handle parachute logic
                if (plCtrl.PlayerPawn.IsValid && plCtrl.PlayerPawn.Value != null && (hasStartParachute || (hasParachute && plCtrl.PlayerPawn.Value.AbsVelocity.Z < -450)))
                {

                    Vector vel = new Vector
                        (plCtrl.PlayerPawn.Value.AbsVelocity.X,
                        plCtrl.PlayerPawn.Value.AbsVelocity.Y,
                        plCtrl.PlayerPawn.Value.AbsVelocity.Z); // get/prepare the player's velocity
                    var a = dzPlayer.Parachute == null || !dzPlayer.Parachute.IsValid; // check if the parachute is not valid or null
                    if (a)
                    {
                        dzPlayer.Parachute = Utilities.CreateEntityByName<CDynamicProp>("prop_dynamic")!; // spawn a new parachute entity

                        dzPlayer.Parachute.SetModel("models/props_survival/parachute/chute.vmdl");
                        dzPlayer.Parachute.CBodyComponent!.SceneNode!.Owner!.Entity!.Flags
                            = (uint)(dzPlayer.Parachute.CBodyComponent!.SceneNode!.Owner!.Entity!.Flags & ~(1 << 2)); // TODO: find what this does
                       
                    }
                    dzPlayer.Parachute!.Teleport(plCtrl.PlayerPawn.Value.AbsOrigin); // teleport the parachute to the player's position
                    if (a) dzPlayer.Parachute.DispatchSpawn(); // spawn the parachute entity


                    if (vel.Z < -500) plCtrl.PlayerPawn.Value.Teleport(null, null, 
                        new Vector(vel.X, vel.Y, Math.Max(vel.Z, -500))); // if the player is falling too fast, slow them down to -500


                    if (hasStartParachute)
                    {
                        if (vel.Z > -20)
                            dzPlayer.Items &= ~DZPlayer.DZItems.StartParachute; // remove the start parachute item if the player finished using it

                        plCtrl.PlayerPawn.Value.Teleport(null, null, 
                            new Vector(vel.X, vel.Y, Math.Max(vel.Z, -300))); // if the player is not falling too fast, slow them down to -300
                    }
                }
                else if (dzPlayer.Parachute != null && dzPlayer.Parachute.IsValid)
                       dzPlayer.Parachute.Teleport(Vector.Zero); // if parachute is not needed, teleport it to Vector.Zero


            }

            if (!casual_mode)
            {
                lastDangerZoneWave += 3;
                float abc = lastDangerZoneWave / 2000f;
                float val = (float)Math.Abs(Math.Sin(abc * (Math.PI / 2)))
                    + abc / 2; // do some math to get a value between 0 and 1, that increases with the wave number
                if (!IsWarmup && lastDangerZoneWave % 2000 > 1000)
                {
                    // move the danger zone
                    dangerZoneDist -= (alive < 5 ? (alive < 4 ? (alive < 3 ? 0.4f : 0.3f) : 0.2f) : 0.1f) * (10 * val);
                    if (!sentsocketdangerzone)
                    {
                        if (Socket != null && Socket.Connected)
                        {
                            Socket.EmitAsync("wave", Math.Floor(lastDangerZoneWave / 2000f) + 1); // send the wave number to the socket
                        }
                        sentsocketdangerzone = true;
                    }
                }
                else if (sentsocketdangerzone)
                {
                    if (Socket != null && Socket.Connected)
                    {
                        Socket.EmitAsync("wave", "Not moving"); // send a message that the danger zone is not moving
                    }
                    sentsocketdangerzone = false;
                }


                if (dangerZoneDist < 400) dangerZoneDist = 400; // cap the danger zone distance to 400
            }
        }
    }
}
