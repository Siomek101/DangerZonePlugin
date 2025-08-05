using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Cvars;
using CounterStrikeSharp.API.Modules.Entities.Constants;
using CounterStrikeSharp.API.Modules.Timers;
using CounterStrikeSharp.API.Modules.Utils;
using Microsoft.Extensions.Logging;

namespace DangerZonePlugin
{


    public partial class DangerZone : BasePlugin
    {


        // Voids
        public bool AddResource(string resourcePath)
        {
            if (resourcePath.Contains('/'))
            {
                resourcePath = resourcePath.Replace('/', Path.DirectorySeparatorChar);
            }

            return this.Resources.Add(resourcePath);
        }

        public bool RemoveResource(string resourcePath)
        {
            if (resourcePath.Contains('/'))
            {
                resourcePath = resourcePath.Replace('/', Path.DirectorySeparatorChar);
            }

            return this.Resources.Remove(resourcePath);
        }



        public void BeamSpawn()
        {
            if (beamTimer != null)
            {
                beamTimer.Kill();
            }

            readyToSpawnBeams = false;

            int beamStep = 80;
            int beamCount = 30;

            randomizedpos = [Random.Shared.Next(-5000, 5000), Random.Shared.Next(-5000, 5000)];

            Vector[] sides = [new Vector(-0.5f, -0.5f, 0), new Vector(0f, -0.75f, 0), new Vector(0.5f, -0.5f, 0), new Vector(0.75f, 0, 0), new Vector(0.5f, 0.5f, 0), new Vector(0f, 0.75f, 0), new Vector(-0.5f, 0.5f, 0), new Vector(-0.75f, 0, 0)];
            CEnvBeam[][] beam = new CEnvBeam[beamCount][];

            for (int j = 0; j < beamCount; j++)
            {
                Vector pos = new Vector(randomizedpos[0], randomizedpos[1], (j) * beamStep - 400);
                beam[j] = new CEnvBeam[sides.Length];
                for (int i = 0; i < sides.Length; i++)
                {
                    CEnvBeam? prop = Utilities.CreateEntityByName<CEnvBeam>("env_beam");
                    prop!.Render = Color.Red;
                    prop.Width = 50;
                    float size = dangerZoneDist * 1.34f;
                    MoveLaser(prop, pos + sides[i == 0 ? sides.Length - 1 : i - 1] * size, pos + sides[i] * size);
                    prop.DispatchSpawn();
                    beam[j][i] = prop;
                }

            }
            beamTimer = AddTimer(0.02f, () => {

                for (int j = 0; j < beam.Length; j++)
                {
                    Vector pos = new Vector(randomizedpos[0], randomizedpos[1], (j) * beamStep - 400);



                    for (int i = 0; i < sides.Length; i++)
                    {
                        CEnvBeam? prop = beam[j][i];//Utilities.CreateEntityByName<CEnvBeam>("env_beam");
                        if (prop != null && prop.IsValid)
                        {
                            float size = dangerZoneDist * 1.34f;
                            MoveLaser(prop, pos + sides[i == 0 ? sides.Length - 1 : i - 1] * size, pos + sides[i] * size);
                        }
                    }

                }

            }, CounterStrikeSharp.API.Modules.Timers.TimerFlags.REPEAT | CounterStrikeSharp.API.Modules.Timers.TimerFlags.STOP_ON_MAPCHANGE);
        }

        public void MoveLaser(CEnvBeam? laser, Vector start, Vector end)
        {
            if (laser == null)
            {
                return;
            }

            // set pos
            laser.Teleport(start);

            // end pos
            // NOTE: we cant just move the whole vec
            laser.EndPos.X = end.X;
            laser.EndPos.Y = end.Y;
            laser.EndPos.Z = end.Z;

            Utilities.SetStateChanged(laser, "CBeam", "m_vecEndPos");
        }


        public void PlayerBuy(CCSPlayerController controller, string ArgString)
        {

            if (controller == null) return;

            DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(controller, players.ToArray());

            if (dzPlayer == null)
            {
                dzPlayer = new(controller);
                players.Add(dzPlayer);
            }
            //if (freezeMsg.CompareTo(DateTime.Now) < 0 && !DEBUG)
            //{
            //    controller.PrintToChat("Cannot buy right now.");

            //    return;
            //}

            DZPlayer.DZItems item = DZPlayer.DZItems.None;
            string[] args = ArgString.ToLower().Split(" ");

            foreach (string arg in args)
            {

                string itemName = "";
                int moneyNeeded = 1300;

                CCSPlayer_ItemServices services = new CCSPlayer_ItemServices(controller.PlayerPawn.Value!.ItemServices!.Handle);

                bool hasExoJump = dzPlayer.Items.HasFlag(DZPlayer.DZItems.ExoJump);
                bool hasParachute = dzPlayer.Items.HasFlag(DZPlayer.DZItems.Parachute);

                if (arg == "1")
                {
                    var mobilityPackagePrice = 600; // 2 bumpmines
                    if (!hasExoJump) mobilityPackagePrice += 1300;
                    if (!hasParachute) mobilityPackagePrice += 1700;
                    moneyNeeded = mobilityPackagePrice;
                    itemName = "MobilityPackage";
                    item = DZPlayer.DZItems.Other;

                }
                else if (arg == "2")
                {
                    item = DZPlayer.DZItems.Drone;
                    dzPlayer.droneHealth = 100;
                    itemName = item.ToString();
                    moneyNeeded = 1900;

                }
                else if (arg == "exojump")
                {
                    item = DZPlayer.DZItems.ExoJump;
                    itemName = item.ToString();
                    moneyNeeded = 1300;
                }
                else if (arg == "parachute")
                {
                    item = DZPlayer.DZItems.Parachute;
                    itemName = item.ToString();
                    moneyNeeded = 1700;
                }
                else if (arg == "armor" || arg == "3")
                {
                    item = DZPlayer.DZItems.Other;
                    itemName = "Armor";
                    moneyNeeded = 650;

                    if (controller.PawnArmor == 100)
                    {
                        item = DZPlayer.DZItems.Other;
                        itemName = "Helmet";
                        moneyNeeded = 350;
                        if (services.HasHelmet)
                        {
                            continue;
                        }
                    }
                }
                else if (arg == "healthshot" || arg == "4")
                {
                    item = DZPlayer.DZItems.Other;
                    itemName = "Healthshot";
                    moneyNeeded = 500;
                }
                else if (arg == "bumpmine")
                {
                    item = DZPlayer.DZItems.Other;
                    itemName = "Bumpmine";
                    moneyNeeded = 500;
                }
                else if (arg == "taser" || arg == "6")
                {
                    item = DZPlayer.DZItems.Other;
                    itemName = "Taser";
                    moneyNeeded = 200;

                } /*else if(arg == "smoke" || arg == "7")
                {

                    item = DZPlayer.DZItems.Other;
                    itemName = "Smoke";
                    moneyNeeded = 300;
                }*/
                /*else if (arg == "weapons" || arg == "6")
                {
                    item = DZPlayer.DZItems.Other;
                    itemName = "Weapons";
                    moneyNeeded = 2700;
                }*/

                if (item != DZPlayer.DZItems.Other && dzPlayer.Items.HasFlag(item)) continue;

                if (controller.InGameMoneyServices!.Account < moneyNeeded && !DEBUG)
                {
                    controller.PrintToChat("Not enough money to buy " + itemName);
                    continue;
                }

                if (!DEBUG)
                {
                    controller.InGameMoneyServices.Account -= moneyNeeded;
                    Utilities.SetStateChanged(controller, "CCSPlayerController", "m_pInGameMoneyServices");
                    UpdPlayerMoney(dzPlayer, controller.InGameMoneyServices.Account);
                }

                if (item != DZPlayer.DZItems.Other) dzPlayer.Items |= item;
                else
                {
                    switch (itemName.ToLower())
                    {
                        case "mobilitypackage":
                            controller.GiveNamedItem(CsItem.Flashbang);
                            controller.GiveNamedItem(CsItem.Flashbang);
                            dzPlayer.Items |= DZPlayer.DZItems.ExoJump | DZPlayer.DZItems.Parachute;
                            break;
                        case "armor":

                            controller.PlayerPawn.Value.ArmorValue = 100;
                            Utilities.SetStateChanged(controller.PlayerPawn.Value, "CCSPlayerPawn", "m_ArmorValue");
                            break;
                        case "helmet":
                            services.HasHelmet = true;
                            Utilities.SetStateChanged(controller.PlayerPawn.Value, "CBasePlayerPawn", "m_pItemServices");
                            break;
                        case "healthshot":
                            controller.GiveNamedItem(CsItem.Healthshot);
                            break;
                        case "smoke":
                            controller.GiveNamedItem(CsItem.Smoke);
                            break;
                        case "taser":
                            controller.GiveNamedItem(CsItem.Zeus);
                            break;
                        case "bumpmine":
                            controller.GiveNamedItem(CsItem.Flashbang);
                            break;
                        case "weapons":
                            CsItem randomItem;
                            int random = Random.Shared.Next(0, 9);
                            switch (random)
                            {
                                case 0: // ak47
                                    randomItem = CsItem.AK47;
                                    break;
                                case 1: // m4a4
                                    randomItem = CsItem.M4A4;
                                    break;
                                case 2: // m4a1
                                    randomItem = CsItem.M4A1S;
                                    break;
                                case 3: // p90
                                    randomItem = CsItem.P90;
                                    break;
                                case 4: // mp9
                                    randomItem = CsItem.MP9;
                                    break;
                                case 5: // mp7
                                    randomItem = CsItem.MP7;
                                    break;
                                case 6: // negev
                                    randomItem = CsItem.Negev;
                                    break;
                                case 7: // ssg
                                    randomItem = CsItem.SSG08;
                                    break;
                                case 8: // awp
                                    randomItem = CsItem.AWP;
                                    break;
                                default:
                                    randomItem = CsItem.AWP;
                                    break;
                            }
                            controller.GiveNamedItem(randomItem);
                            break;
                        default:
                            controller.PrintToChat("unknown item");
                            break;


                    }
                }
                controller.PrintToChat("Bought " + itemName);
            }
        }

        void PlaySound(string sound, Vector pos)
        {
            return;/*
            CSoundEventEntityAlias_snd_event_point snd = Utilities.CreateEntityByName<CSoundEventEntityAlias_snd_event_point>("snd_event_point");
            snd.SoundName = sound;
            snd.Teleport(pos);
            snd.StartOnSpawn = true;
            snd.DispatchSpawn();

            AddTimer(10, () => {

                snd.Remove();

            });*/
        }



        public void DZ_Select(DZPlayer dzPlayer)
        {
            if (dzPlayer.perkGetTime.CompareTo(DateTime.Now) >= 0)
            {
                return;
            }
            if (dzPlayer.tabletMenuID != 0 && dzPlayer.buyID == 0)
            {
                if (dzPlayer.tabletMenuID == 3 && dzPlayer.Player.IsValid && dzPlayer.Player.PlayerPawn.IsValid)
                {
                    SetCameraTarget(dzPlayer.Player);
                    dzPlayer.Player.PlayerPawn.Value!.MoveType = MoveType_t.MOVETYPE_WALK;
                    dzPlayer.Player.PlayerPawn.Value.ActualMoveType = MoveType_t.MOVETYPE_WALK;
                    Utilities.SetStateChanged(dzPlayer.Player.PlayerPawn.Value, "CBaseEntity", "m_MoveType");

                    dzPlayer.targetsDrone = false;
                }
                dzPlayer.buyID = 0;
                dzPlayer.tabletMenuID = 0;
                return;
            }
            switch (dzPlayer.tabletMenuID)
            {
                case 0:
                    if (dzPlayer.buyID == 0)
                    {
                        dzPlayer.freezeMsg = DateTime.MinValue;
                        dzPlayer.tabletMenuID = 0;
                        return;
                    }
                    if (dzPlayer.buyID == 1 && !dzPlayer.Items.HasFlag(DZPlayer.DZItems.Drone) && dzPlayer.droneHealth <= 0)
                    {
                        dzPlayer.Player.PrintToChat("You don't have a drone!");
                        return;
                    }
                    dzPlayer.tabletMenuID = dzPlayer.buyID;
                    dzPlayer.buyID = 0;

                    break;
                case 1:
                    PlayerBuy(dzPlayer.Player, dzPlayer.buyID.ToString());
                    break;

                default:
                    break;
            }
        }

        public void DZ_Down(DZPlayer dzPlayer)
        {
            dzPlayer.buyID++;
            int max = dzPlayer.tabletMenuID switch { 0 => 3, 1 => 6, 2 => 1, _ => 0 };
            if (dzPlayer.perkGetTime.CompareTo(DateTime.Now) >= 0) max = 5;
            if (dzPlayer.buyID > max) dzPlayer.buyID = max;
        }

        private void DZ_Up(DZPlayer dzPlayer)
        {

            dzPlayer.buyID--;
            if (dzPlayer.buyID < 0) dzPlayer.buyID = 0;
        }
        void SetCameraTarget(CCSPlayerController? controller, CDynamicProp? target = null)
        {
            if (controller == null || !controller.IsValid) return;


            controller.PlayerPawn!.Value!.CameraServices!.ViewEntity!.Raw = target == null || !target.IsValid ? uint.MaxValue : target.EntityHandle.Raw;

            Utilities.SetStateChanged(controller.PlayerPawn!.Value!, "CBasePlayerPawn", "m_pCameraServices");
        }


        public async void IO()
        {
            // Connect to the socket.io server!
            Socket = new SocketIOClient.SocketIO("http://localhost:2060");

            Socket.OnConnected += async (sender, e) =>
            {

                Socket.On("buy", res =>
                {
                    var pin = res.GetValue<string>();
                    var buy = res.GetValue<string>(1);

                    var pl = players.Find((a) => a.SocketIOConnectionCode == pin);
                    if (pl != null)
                    {
                        if (!toBuy.TryGetValue(buy, out var neededMoney))
                        {
                            return;
                        }

                        if (pl.Player!.InGameMoneyServices!.Account >= neededMoney)
                        {

                            Server.NextFrame(() =>
                            {

                                pl.Player!.InGameMoneyServices!.Account -= neededMoney;
                                Utilities.SetStateChanged(pl.Player!, "CCSPlayerController", "m_pInGameMoneyServices");
                                UpdPlayerMoney(pl, pl.Player!.InGameMoneyServices.Account);

                                switch (buy)
                                // "cz75", "deagle", "mac10", "famas", "ssg", "armor-helmet", "medishot", "mobility"
                                {
                                    case "cz75": pl.Player!.GiveNamedItem(CsItem.CZ75); break;
                                    case "deagle": pl.Player!.GiveNamedItem(CsItem.Deagle); break;
                                    case "mac10": pl.Player!.GiveNamedItem(CsItem.Mac10); break;
                                    case "famas": pl.Player!.GiveNamedItem(CsItem.Famas); break;
                                    case "ssg": pl.Player!.GiveNamedItem(CsItem.SSG08); break;

                                    case "armor-helmet":
                                        pl.Player!.PlayerPawn!.Value!.ArmorValue = 100;

                                        CCSPlayer_ItemServices? services = new CCSPlayer_ItemServices(pl.Player!.PlayerPawn.Value!.ItemServices!.Handle);
                                        services!.HasHelmet = true;
                                        Utilities.SetStateChanged(pl.Player!.PlayerPawn.Value, "CCSPlayerPawn", "m_ArmorValue");
                                        Utilities.SetStateChanged(pl.Player!.PlayerPawn.Value, "CBasePlayerPawn", "m_pItemServices");

                                        break;
                                    case "medishot": pl.Player!.GiveNamedItem(CsItem.Healthshot); break;
                                    case "mobility":

                                        pl.Player!.GiveNamedItem(CsItem.Flashbang);
                                        pl.Player!.GiveNamedItem(CsItem.Flashbang);
                                        pl.Items |= DZPlayer.DZItems.ExoJump | DZPlayer.DZItems.Parachute;
                                        break;
                                    case "drone":

                                        pl.droneHealth = 100;
                                        pl.Items |= DZPlayer.DZItems.Drone;
                                        break;
                                    default:
                                        pl.Player!.PrintToChat("Internal server error. Code: " + buy);
                                        break;

                                }

                            });
                        }
                    }
                });

                // Emit a string
                await Socket.EmitAsync("hi", "socket.io");

            };
            await Socket.ConnectAsync();

        }

        public void UpdPlayerMoney(DZPlayer dzPlayer, int money)
        {
            if (Socket != null && Socket.Connected && dzPlayer.SocketIOConnectionCode != "")
            {
                //Console.WriteLine("Money to " +  dzPlayer.SocketIOConnectionCode + " huh " + money);
                Socket.EmitAsync("money", dzPlayer.SocketIOConnectionCode, money);
            }

        }

        public override void Load(bool hotReload)
        {
            IO();

            var done = false;
            //RegisterListener<Listeners.OnMapStart>((map_name) =>
            {
                if (done) return;
                done = true;

                //if (ConVar.Find("game_mode")!.GetPrimitiveValue<int>() != 0 || ConVar.Find("game_type")!.GetPrimitiveValue<int>() != 6) return;

                Instance = this;

                bump_mines.Clear();
                weapon_crates.Clear();



                // Precache

                AddResource("models/props_survival/drone/br_drone.vmdl");
                AddResource("models/props_survival/parachute/chute.vmdl");
                AddResource("models/weapons/w_eq_bumpmine.vmdl");
                AddResource("models/props_survival/cases/case_light_weapon.vmdl");
                AddResource("models/props_survival/cases/case_explosive.vmdl");
                AddResource("models/dev/dev_cube.vmdl");

                RegisterListener<Listeners.OnServerPrecacheResources>((manifest) =>
                {
                    foreach (string resourcePath in this.Resources)
                    {
                        manifest.AddResource(resourcePath);
                    }

                });

                // The plugin
                Commands();
                EventHandlers();
                Listen();
                MakeTimers();

                //VirtualFunctions.CBaseEntity_TakeDamageOldFunc.Hook(OnTakeDamage, HookMode.Pre);

            }//);
        }

        [EntityOutputHook("prop_physics_override", "OnTakeDamage")]
        public HookResult OnTakeDamage(CEntityIOOutput output, string name, CEntityInstance activator, CEntityInstance caller, CVariant value, float delay)
        {
            try
            {
                var victim = caller;
                double damage = Random.Shared.Next(10, 30);

                if (victim == null || !victim.IsValid || victim.DesignerName != "prop_physics_override" || activator == null || !activator.IsValid) return HookResult.Continue;
                var attackPlayer = new CCSPlayerPawn(activator.Handle);
                var prop = new CPhysicsPropOverride(victim.Handle);

                if (attackPlayer == null || !attackPlayer.IsValid ||
                    attackPlayer.Controller.Value == null || !attackPlayer.Controller.Value.IsValid) return HookResult.Continue;

                foreach (var dzPl in players)
                {
                    if (dzPl.drone != null && dzPl.drone.IsValid && dzPl.drone.Index == prop.Index)
                    {
                        if (dzPl.Player.Index == attackPlayer.Controller.Value.Index) return HookResult.Continue;
                        if (dzPl.droneHealth <= 0) return HookResult.Continue;
                        dzPl.Player.PrintToChat($"Damaged {Math.Ceiling(damage / 2)} by ${attackPlayer.Controller.Value.PlayerName}");
                        dzPl.droneHealth -= (int)Math.Ceiling(damage / 2);
                        if (dzPl.droneHealth <= 0)
                        {
                            var ctrl = new CCSPlayerController(attackPlayer.Controller.Value.Handle);
                            ctrl.InGameMoneyServices!.Account += 300;
                            Utilities.SetStateChanged(ctrl, "CCSPlayerController", "m_pInGameMoneyServices");
                            UpdPlayerMoney(dzPl, ctrl.InGameMoneyServices.Account);

                            ctrl.PrintToChat($"\x04+$300 \x01- Bonus for destroying ${dzPl.Player.PlayerName}'s drone");
                        }
                        return HookResult.Continue;
                    }
                }

                return HookResult.Continue;
            }
            catch (Exception ex)
            {
                Logger.LogError("{@error}", ex);
            }
            return HookResult.Continue;

        }

        public override void Unload(bool hotReload)
        {
            beamTimer?.Kill();
            moneyTimer?.Kill();
            updatePlayerRadarTimer?.Kill();
            UserData.Instance().Close();
            base.Unload(hotReload);
        }

        public class PlayerRadarI
        {
            //[JsonPropertyName("pin")]
            public string Pin { get; set; }
            //[JsonPropertyName("x")]
            public float x { get; set; }
            //[JsonPropertyName("y")]
            public float y { get; set; }

        }

        void MakeTimers()
        {
            updatePlayerRadarTimer = AddTimer(3, () =>
            {
                if (Socket != null && Socket.Connected)
                {
                    var pl = new PlayerRadarI[players.Count];
                    for (int i = 0; i < players.Count; i++)
                    {
                        try
                        {
                            var a = new PlayerRadarI { Pin = players[i].SocketIOConnectionCode, x = players[i].Player.PlayerPawn.Value!.AbsOrigin!.X, y = players[i].Player.PlayerPawn.Value!.AbsOrigin!.Y };
                            pl[i] = a;
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine("too bad so sad " + ex.Message);
                        }
                    }
                    Socket.EmitAsync("players", pl);
                }

            }, CounterStrikeSharp.API.Modules.Timers.TimerFlags.REPEAT);

            moneyTimer = AddTimer(30, () => {

                foreach (var controller in Utilities.GetPlayers())
                {

                    if (controller == null) continue;

                    DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(controller, players.ToArray());

                    if (!controller.PawnIsAlive) continue;

                    controller!.InGameMoneyServices!.Account = controller.InGameMoneyServices.Account + 200;
                    Utilities.SetStateChanged(controller, "CCSPlayerController", "m_pInGameMoneyServices");
                    controller.PrintToChat($"\x04+$200 \x01- Bonus for living");
                    UpdPlayerMoney(dzPlayer, controller.InGameMoneyServices.Account);
                }

            }, CounterStrikeSharp.API.Modules.Timers.TimerFlags.REPEAT);
        }

        [EntityOutputHook("prop_physics_multiplayer", "OnBreak")]
        public HookResult OnBreak(CEntityIOOutput output, string name, CEntityInstance activator, CEntityInstance caller, CVariant value, float delay)
        {
            try
            {
                if (caller == null || !caller.IsValid) return HookResult.Continue;
                var entity = Utilities.GetEntityFromIndex<CDynamicProp>((int)caller.Index);
                if (entity == null || !entity.IsValid) return HookResult.Continue;
                if (activator != null && activator.IsValid && activator.DesignerName == "player")
                {
                    Console.WriteLine("Hi1");
                    var plCtrl = new CCSPlayerController(activator.Handle);
                    if (plCtrl == null || !plCtrl.IsValid) return HookResult.Continue;
                    Console.WriteLine("Hi2");

                    DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(plCtrl, players.ToArray());
                    Console.WriteLine("Hi3");


                    var weaponCrate = weapon_crates.Find((a) => a != null && a.RealEntity != null && a.RealEntity.IsValid && a.RealEntity.Handle == caller.Handle);
                    if (weaponCrate == null || !weaponCrate.IsValid) return HookResult.Continue;
                    Console.WriteLine("Hi5");

                    var ran = Random.Shared.Next(0, 6);
                    var ran2 = Random.Shared.Next(0, 7);
                    Console.WriteLine(ran + " : " + ran2);

                    if (!weaponCrate.Special)
                    {
                        switch (ran)
                        {
                            case 0:
                                Util.SpawnWeapon("weapon_glock", weaponCrate.AbsOrigin);

                                //plCtrl.GiveNamedItem(CsItem.Glock);
                                //plCtrl.PrintToChat("You got the Glock!");
                                break;
                            case 1: Util.SpawnWeapon("weapon_usp_silencer", weaponCrate.AbsOrigin); break;
                            case 2:
                                if (dzPlayer.Items.HasFlag(DZPlayer.DZItems.Drone))
                                {
                                    dzPlayer.Items |= DZPlayer.DZItems.Drone;
                                    dzPlayer.droneHealth = 100;
                                    plCtrl.PrintToChat("Repaired the drone!");
                                }
                                else
                                {
                                    dzPlayer.Items |= DZPlayer.DZItems.Drone;
                                    dzPlayer.droneHealth = 100;
                                    plCtrl.PrintToChat("You got the Drone!");
                                }
                                break;
                            case 3: Util.SpawnWeapon("weapon_p250", weaponCrate.AbsOrigin); break;
                            /*case 4:
                                Console.WriteLine("a");
                                if(plCtrl.InGameMoneyServices == null )
                                {
                                    Console.WriteLine("WAS");
                                    break;
                                }
                                plCtrl.InGameMoneyServices.Account += 500;
                                Console.WriteLine("b");

                                Utilities.SetStateChanged(plCtrl, "CCSPlayerController", "m_pInGameMoneyServices");
                                Console.WriteLine("c");

                                plCtrl.PrintToChat("You got $500!");
                                Console.WriteLine("d");
                                UpdPlayerMoney(dzPlayer, plCtrl.InGameMoneyServices.Account);

                                break;*/
                            default:
                                Util.SpawnWeapon("weapon_tec9", weaponCrate.AbsOrigin); break;
                                /*plCtrl.GiveNamedItem(CsItem.Tec9);
                                plCtrl.PrintToChat("You got the Tec 9!");

                                break;*/
                        }
                        dzPlayer.gotPistol = true;
                    }
                    else
                        switch (ran2)
                        {

                            case 0:
                                Util.SpawnWeapon("weapon_ak47", weaponCrate.AbsOrigin);
                                //plCtrl.GiveNamedItem(CsItem.AK47);
                                //plCtrl.PrintToChat("You got the AK-47!");

                                break;
                            case 1: Util.SpawnWeapon("weapon_m4a1_silencer", weaponCrate.AbsOrigin); break;
                            case 2: Util.SpawnWeapon("weapon_ssg08", weaponCrate.AbsOrigin); break;
                            case 3: Util.SpawnWeapon("weapon_p90", weaponCrate.AbsOrigin); break;
                            case 4: Util.SpawnWeapon("weapon_mp9", weaponCrate.AbsOrigin); break;
                            case 5: Util.SpawnWeapon("weapon_negev", weaponCrate.AbsOrigin); break;
                            /*case 6:
                                plCtrl.InGameMoneyServices!.Account += 1000;
                                plCtrl.PrintToChat("You got $1000!");
                                Utilities.SetStateChanged(plCtrl, "CCSPlayerController", "m_pInGameMoneyServices");

                                UpdPlayerMoney(dzPlayer, plCtrl.InGameMoneyServices.Account);
                                break;
                            */

                            default: Util.SpawnWeapon("weapon_m4a1", weaponCrate.AbsOrigin); break;
                        }

                    Console.WriteLine("Hi6");
                    weapon_crates.Remove(weaponCrate);

                }
            }
            catch (AccessViolationException e)
            {
                Console.WriteLine(e.Message);

            }
            Console.WriteLine("Hi7");
            return HookResult.Continue;
        }


        private void CreateBumpMineEnt(CCSPlayerController ct)
        {
            var f = ct.GiveNamedItem<CBaseEntity>("fake_bumpmine");

            if (f == null || !f.IsValid) return;
            if (ct != null && ct.IsValid && ct.PlayerPawn.IsValid) f.Teleport(ct.PlayerPawn.Value.AbsOrigin);
            f.DispatchSpawn();
            /*Server.NextFrame(() =>
            {
                var subclassChangeFunc = VirtualFunction.Create<nint, string, int>("55 48 89 E5 41 57 41 56 41 55 49 89 F5 41 54 49 89 FC 53 48 81 EC A8 00 00 00");
                subclassChangeFunc(f.Handle, "fake_bumpmine");
            });*/
        }

        void EventHandlers()
        {
            bool freeze = false;

            RegisterEventHandler<EventPlayerConnectFull>((@event, info) =>
            {
                if (@event.Userid == null) return HookResult.Continue;
                DZPlayer dzPlayer = new(@event.Userid);
                players.Add(dzPlayer);


                return HookResult.Continue;
            });
            RegisterEventHandler<EventPlayerDisconnect>((@event, info) =>
            {
                if (@event.Userid == null) return HookResult.Continue;
                DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(@event.Userid, [.. players]);


                if (dzPlayer != null)
                {
                    if (dzPlayer.isReady)
                    {

                        List<CCSPlayerController> players = Utilities.GetPlayers().FindAll((player) => (int)player.Team > 1 && !player.IsBot);
                        int alive = players.Count;
                        Server.PrintToChatAll($"{ReadyPeople}/{alive} players are ready.");
                        ReadyPeople--;
                    }
                    players.Remove(dzPlayer);
                }

                @event.Userid.SwitchTeam(CsTeam.CounterTerrorist);

                return HookResult.Continue;
            }, HookMode.Pre);
            RegisterEventHandler<EventRoundEnd>((@event, info) =>
            {
                foreach (var player in Utilities.GetPlayers())
                {
                    CCSPlayerPawn? playerPawn = player?.PlayerPawn.Value;
                    if (player == null || playerPawn == null) return HookResult.Continue;
                    DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(player, players.ToArray());


                }
                return HookResult.Continue;
            });
            RegisterEventHandler<EventPlayerSpawn>((@event, info) =>
            {
                CCSPlayerController player = @event.Userid!;
                if (player == null) return HookResult.Continue;

                DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(player, players.ToArray());


                //dzPlayer.freezeMsg = DateTime.Now.Add(TimeSpan.FromSeconds(10));
                dzPlayer.Items = DZPlayer.DZItems.None;
                dzPlayer.gotPistol = false;

                if (!casual_mode)
                {
                    Vector position = Util.GetRandomPosition();
                    dzPlayer.SpawnVec = position;
                    player.PlayerPawn.Value?.Teleport(position, null, new Vector(0, 0, -50));
                    dzPlayer.lastExplorePos = position;


                }



                Vector dronepos = Util.GetRandomPosition();

                if (dzPlayer.drone != null && dzPlayer.drone.IsValid)
                {
                    dzPlayer.drone.Teleport(dronepos);
                }
                else
                {
                    dzPlayer.drone = Utilities.CreateEntityByName<CDynamicProp>("prop_physics_override");
                    dzPlayer.drone!.Render = Color.FromArgb(200, 255, 0, 0);


                    dzPlayer.drone.SetModel("models/props_survival/drone/br_drone.vmdl");

                    //dzPlayer.drone.ad("OnTakeDamage")


                    dzPlayer.drone.DispatchSpawn();
                    dzPlayer.drone.Teleport(dronepos);

                }


                if (!ConVar.Find("mp_teammates_are_enemies")!.GetPrimitiveValue<bool>()) player.SwitchTeam(CsTeam.CounterTerrorist);

                dzPlayer.Items |= DZPlayer.DZItems.StartParachute;
                dzPlayer.perkGetTime = casual_mode ? DateTime.MinValue : DateTime.Now.AddSeconds(10);
                dzPlayer.gotPerks = false;
                if (casual_mode)
                {
                    dzPlayer.StartPerk = DZPlayer.DZPerks.ExoJump | DZPlayer.DZPerks.Parachute | DZPlayer.DZPerks.KevlarHelmet;
                }

                /*player.PrintToChat($"How to use {ChatColors.Gold}tablet{ChatColors.Default}:");
                player.PrintToChat($"{ChatColors.Blue}Hold E{ChatColors.Default} - opens {ChatColors.Gold}tablet{ChatColors.Default}");
                player.PrintToChat($"{ChatColors.Blue}W{ChatColors.Default} - go up on {ChatColors.Gold}tablet{ChatColors.Default}");
                player.PrintToChat($"{ChatColors.Blue}S{ChatColors.Default} - go down on {ChatColors.Gold}tablet{ChatColors.Default}");
                player.PrintToChat($"{ChatColors.Blue}A{ChatColors.Default} - select / buy");*/
                player.PrintToChat($"Donate to keep server running: {ChatColors.Gold}tipply.pl/@bubbleam.pl{ChatColors.Default}");
                player.PrintToChat($"Discord: {ChatColors.Blue}discord.gg/7jG3XwytUu{ChatColors.Default} | Website:{ChatColors.Blue}http://srv.scrooge2025.pl:2060{ChatColors.Default}");
                player.PrintToChat($"Special thanks to: {ChatColors.Yellow}Aquarius, Kubixon and Vollite{ChatColors.Default}");
                if (casual_mode) player.PrintToChat($"{ChatColors.Lime}CASUAL MODE{ChatColors.Default}");
                if (IsWarmup || casual_mode) switch (Random.Shared.Next(0, 5))
                    {
                        case 0:
                            player.GiveNamedItem(CsItem.Glock);
                            break;
                        case 1:
                            player.GiveNamedItem(CsItem.USPS);

                            break;
                        case 2:
                            player.GiveNamedItem(CsItem.P2000);

                            break;
                        case 3:
                            player.GiveNamedItem(CsItem.P250);

                            break;
                        default:
                            player.GiveNamedItem(CsItem.Tec9);

                            break;
                    }

                return HookResult.Continue;
            });
            int people = 0;
            RegisterEventHandler<EventPlayerDeath>((@event, info) =>
            {
                List<CCSPlayerController> players = Utilities.GetPlayers().FindAll((player) => player.PawnIsAlive && player.PawnHealth > 0);
                int alive = players.Count;

                //Server.PrintToChatAll(@event.Userid.PlayerName + " died from " + @event.Attacker.PlayerName + ". Place: " + (alive));

                var attacker = @event.Attacker;
                if (attacker != null && attacker.IsValid)
                {
                    attacker!.InGameMoneyServices!.Account += @event.Userid!.InGameMoneyServices!.Account;
                    Utilities.SetStateChanged(attacker, "CCSPlayerController", "m_pInGameMoneyServices");
                    attacker.PrintToChat($"+${@event.Userid.InGameMoneyServices.Account} from {@event.Userid.PlayerName}");
                    DZPlayer? dzPl = DZPlayer.FindByPlayerController(attacker!, this.players.ToArray());

                    if (dzPl == null)
                    {
                        dzPl = new(attacker!);
                        this.players.Add(dzPl);
                    }
                    UpdPlayerMoney(dzPl, attacker!.InGameMoneyServices.Account);
                }
                @event.Userid!.Score = people - alive;

                DZPlayer? dzPlayer3 = DZPlayer.FindByPlayerController(@event.Userid, this.players.ToArray());

                if (dzPlayer3 == null)
                {
                    dzPlayer3 = new(@event.Userid);
                    this.players.Add(dzPlayer3);
                }

                dzPlayer3.Lose();

                Server.PrintToChatAll((alive - 1) + " people left!");

                if (alive == 2)
                {
                    CCSPlayerController winner = players[0];
                    if (winner.UserId == @event.Userid.UserId) winner = players[1];
                    winner.Score = people;
                    winner.KillCount = 0;
                    Server.PrintToChatAll(ChatColors.DarkRed + winner.PlayerName + ChatColors.Default + " Won! 1st place.");

                    DZPlayer? dzPlayer2 = DZPlayer.FindByPlayerController(winner, this.players.ToArray());

                    winner.SwitchTeam(CsTeam.Terrorist);
                    AddTimer(5, () =>
                    {
                        gameRules!.TerminateRound(10, RoundEndReason.TerroristsWin);
                    });

                    if (dzPlayer2 == null)
                    {
                        dzPlayer2 = new(winner);
                        this.players.Add(dzPlayer2);
                    }

                    dzPlayer2.Win();
                }
                if (!ConVar.Find("mp_teammates_are_enemies")!.GetPrimitiveValue<bool>())
                {
                    var winTeam = -1;
                    foreach (var player in players)
                    {

                        if (player.UserId == @event.Userid.UserId) continue;

                        if (winTeam == -1)
                        {
                            winTeam = player.TeamNum;
                            continue;
                        }
                        if (winTeam != player.TeamNum)
                        {
                            winTeam = -1;
                            break;
                        }

                    }

                    if (winTeam != -1 && !done)
                    {
                        done = true;

                        Server.PrintToChatAll("Team " + (winTeam - 1) + " won!");

                        foreach (var player in players)
                        {
                            player.CommitSuicide(false, true);
                        }
                    }
                }

                DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(attacker!, this.players.ToArray());

                dzPlayer.KilledPerson();

                return HookResult.Continue;
            });
            RegisterEventHandler<EventRoundStart>((@event, info) =>
            {
                bump_mines.Clear();
                weapon_crates.Clear();

                readyToSpawnBeams = true;
                freeze = false;
                people = Utilities.GetPlayers().FindAll((player) => player.PawnIsAlive).Count;

                if (IsWarmup) Server.PrintToChatAll("Warmup");

                WarmupEnd = IsWarmup ? DateTime.Now.AddSeconds(gameRules != null ? Math.Min(gameRules.WarmupPeriodEnd - gameRules.WarmupPeriodStart, 100) : 120) : DateTime.Now.AddDays(1);
                WarmupStartTime = gameRules!.WarmupPeriodEnd! - gameRules.WarmupPeriodStart;

                dangerZoneDist = 12000;
                lastDangerZoneWave = 0;

                if (!casual_mode)
                {

                    CEnvFade? fade = Utilities.CreateEntityByName<CEnvFade>("env_fade");

                    fade!.Spawnflags = 1;
                    fade.Duration = 1;
                    fade.HoldDuration = 10;
                    fade.FadeColor = Color.Black;

                    fade.DispatchSpawn();

                    fade.AcceptInput("Fade");
                }

                int player_num = 0;

                foreach (var player in Utilities.GetPlayers())
                {
                    CCSPlayerPawn? playerPawn = player?.PlayerPawn.Value;
                    if (player == null || playerPawn == null) return HookResult.Continue;
                    DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(player, players.ToArray());

                    UpdPlayerMoney(dzPlayer, player.InGameMoneyServices!.Account);

                    if (!IsWarmup && !ConVar.Find("mp_teammates_are_enemies")!.GetPrimitiveValue<bool>())
                    {

                        int team = (int)Math.Floor((float)player_num / 3) + 3;

                        player.PrintToChat(team.ToString());

                        player.SwitchTeam((CsTeam)team);

                    }
                    else player.SwitchTeam(CsTeam.CounterTerrorist);

                    player_num++;

                    //dzPlayer.freezeMsg = DateTime.Now.Add(TimeSpan.FromSeconds(10));
                    dzPlayer.Items = DZPlayer.DZItems.None;

                    if (!casual_mode)
                    {
                        Vector position = Util.GetRandomPosition();
                        player.PlayerPawn.Value?.Teleport(position, null, new Vector(0, 0, -50));

                    }

                }

                // Pistols
                if (!sv_only_knife && !casual_mode)
                {
                    for (int i = 0; i < 40; i++)
                    {
                        CPhysicsPropMultiplayer? prop = Utilities.CreateEntityByName<CPhysicsPropMultiplayer>("prop_physics_multiplayer");

                        prop!.SetModel("models/props_survival/cases/case_explosive.vmdl");
                        prop.CBodyComponent!.SceneNode!.Owner!.Entity!.Flags = (uint)(prop.CBodyComponent!.SceneNode!.Owner!.Entity!.Flags & ~(1 << 2));
                        Vector pos = Util.GetRandomPosition();
                        pos.Z -= 300;
                        prop.Teleport(pos);
                        prop.DispatchSpawn();

                        weapon_crates.Add(new WeaponCase(prop));

                    }

                    var weapon_pos = new List<(float, float, float)>();
                    weapon_pos.Add((849, 4428, 823));
                    weapon_pos.Add((1334, 2942, 935));
                    weapon_pos.Add((1391, 2756, 935));
                    weapon_pos.Add((1082, 2775, 639));
                    weapon_pos.Add((1459, -409, 511));
                    weapon_pos.Add((3643, 286, 454));
                    weapon_pos.Add((-1910, 3957, 960));
                    weapon_pos.Add((-3623, 3003, 1040));
                    weapon_pos.Add((-3863, 4098, 1200));
                    weapon_pos.Add((-5133, 3040, 1505));
                    weapon_pos.Add((-3594, -125, 1034));
                    weapon_pos.Add((-2443, -682, 720));
                    weapon_pos.Add((-1241, -542, 1336));
                    weapon_pos.Add((1098, -859, 703));
                    weapon_pos.Add((1640, -44, 703));
                    weapon_pos.Add((4672, 2385, 2273));
                    weapon_pos.Add((4610, 3777, 1449));
                    weapon_pos.Add((5552, 3525, 656));
                    weapon_pos.Add((4803, 2751, 731));
                    weapon_pos.Add((-1861, 1558, 1660));

                    foreach (var pos in weapon_pos)
                    {
                        CPhysicsPropMultiplayer? prop = Utilities.CreateEntityByName<CPhysicsPropMultiplayer>("prop_physics_multiplayer");

                        prop!.SetModel("models/props_survival/cases/case_light_weapon.vmdl");
                        prop.CBodyComponent!.SceneNode!.Owner!.Entity!.Flags = (uint)(prop.CBodyComponent!.SceneNode!.Owner!.Entity!.Flags & ~(1 << 2));

                        prop.Teleport(new Vector(pos.Item1, pos.Item2, pos.Item3));
                        prop.DispatchSpawn();

                        weapon_crates.Add(new WeaponCase(prop) { Special = true });
                    }
                }

                return HookResult.Continue;
            });
            RegisterEventHandler<EventPlayerJump>((@event, info) => {


                CCSPlayerController? player = @event.Userid;
                CCSPlayerPawn? playerPawn = player?.PlayerPawn.Value;
                if (player == null || playerPawn == null) return HookResult.Continue;
                DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(player, players.ToArray());

                bool hasExoJump = dzPlayer.Items.HasFlag(DZPlayer.DZItems.ExoJump);
                bool hasParachute = dzPlayer.Items.HasFlag(DZPlayer.DZItems.Parachute);

                if (!hasExoJump) return HookResult.Continue;

                if (dzPlayer.exojumpNextUse.CompareTo(DateTime.Now) < 0)
                {
                    dzPlayer.exojumpNextUse = DateTime.Now.AddSeconds(exojump_abc);
                    AddTimer(0.15f, () =>
                    {
                        if (!player.Buttons.HasFlag(PlayerButtons.Jump))
                        {
                            dzPlayer.exojumpNextUse = DateTime.Now;
                            return;
                        }

                        Vector vec = new Vector(playerPawn.AbsVelocity.X, playerPawn.AbsVelocity.Y, playerPawn.AbsVelocity.Z);

                        if (player.Buttons.HasFlag(PlayerButtons.Duck)) vec *= 1.7f;
                        playerPawn.Teleport(null, null, vec);

                        var thisTimer = AddTimer(Server.TickInterval, () =>
                        {

                            if (!player.Buttons.HasFlag(PlayerButtons.Jump))
                            {
                                return;
                            }

                            vec = new Vector(playerPawn.AbsVelocity.X, playerPawn.AbsVelocity.Y, playerPawn.AbsVelocity.Z);

                            vec *= player.Buttons.HasFlag(PlayerButtons.Duck) ? 1.05f : 1;
                            vec.Z += player.Buttons.HasFlag(PlayerButtons.Duck) ? 30 : 70;

                            playerPawn.Teleport(null, null, vec);


                        }, (TimerFlags)3);

                        AddTimer(0.5f, () => {

                            thisTimer.Kill();

                        });

                        //PlaySound("sounds/items/healthshot_success_01.vsnd", player.PlayerPawn.Value.AbsOrigin);
                        //player.ExecuteClientCommand($"play sounds/exojump{(player.Buttons.HasFlag(PlayerButtons.Duck) ? "_long" : "")}.vsnd");
                        player.PlayerPawn.Value!.EmitSound($"dangerzone.exojump{(player.Buttons.HasFlag(PlayerButtons.Duck) ? "_long" : "")}", volume: 10);

                    });
                }

                return HookResult.Continue;
            }, HookMode.Post);
        }

        void Listen()
        {
            Random smokeRNG = new Random();
            int smokeId = 0;
            Dictionary<string, int> smokeDict = new Dictionary<string, int>();
            RegisterListener<Listeners.OnEntitySpawned>(entity =>
            {

                if (entity.DesignerName == "flashbang_projectile")
                {
                    CFlashbangProjectile decoy = new CFlashbangProjectile(entity.Handle);

                    Server.NextFrame(() =>
                    {
                        CPhysicsPropMultiplayer? prop = Utilities.CreateEntityByName<CPhysicsPropMultiplayer>("prop_physics_multiplayer");

                        Vector or = new Vector(decoy!.AbsOrigin!.X, decoy.AbsOrigin.Y, decoy.AbsOrigin.Z);
                        Vector vel = new Vector(decoy.AbsVelocity.X / 1.5f, decoy.AbsVelocity.Y, decoy.AbsVelocity.Z / 1.5f);

                        //Server.PrintToChatAll($"{or.X} {or.Y} {or.Z} - {vel.X} {vel.Y} {vel.Z}");

                        decoy.Remove();

                        prop!.SetModel("models/weapons/w_eq_bumpmine.vmdl");
                        prop.CBodyComponent!.SceneNode!.Owner!.Entity!.Flags = (uint)(prop.CBodyComponent!.SceneNode!.Owner!.Entity!.Flags & ~(1 << 2));

                        prop.Teleport(or + vel / 8, null, vel);
                        prop.Spawnflags = 2;
                        prop.DispatchSpawn();
                        prop.Teleport(or + vel / 8, null, vel);

                        bump_mines.Add(new Bumpmine(prop) { AbsVelocity = vel });

                    });
                }

            });

            RegisterEventHandler<EventPlayerShoot>((ev, gei) =>
            {
                if (ev.Userid == null || !ev.Userid.IsValid) return HookResult.Continue;

                CPhysicsPropOverride prop = gameRules!.FindPickerEntity<CPhysicsPropOverride>(ev.Userid)!;
                if (prop == null) return HookResult.Continue;

                prop.Teleport(prop.AbsOrigin! + new Vector(Random.Shared.Next(-100, 100), Random.Shared.Next(-100, 100), Random.Shared.Next(-100, 100)));

                return HookResult.Continue;
            });


            RegisterListener<Listeners.OnTick>(Tick);
        }


    }
}
