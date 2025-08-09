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

        /// <summary>
        /// Adds a resource to the collection using the specified resource path.
        /// </summary>
        /// <remarks>The method normalizes the resource path by replacing forward slashes ('/') with the
        /// platform-specific directory separator before adding it to the collection.</remarks>
        /// <param name="resourcePath">The path of the resource to add. Example: "models/dev/dev_cube.vmdl"</param>
        /// <returns><see langword="true"/> if the resource was successfully added to the collection; otherwise, <see
        /// langword="false"/>.</returns>
        public bool AddResource(string resourcePath)
        {
            if (resourcePath.Contains('/'))
            {
                resourcePath = resourcePath.Replace('/', Path.DirectorySeparatorChar);
            }

            return this.Resources.Add(resourcePath);
        }

        /// <summary>
        /// Removes a resource from the collection based on the specified path.
        /// </summary>
        /// <remarks>The method normalizes the path by replacing forward slashes ('/') with the
        /// platform-specific directory separator before attempting to remove the resource. Ensure that the specified
        /// path matches the format used in the collection.</remarks>
        /// <param name="resourcePath">The path of the resource to remove. The path can use either forward slashes ('/') or the platform-specific
        /// directory separator.</param>
        /// <returns><see langword="true"/> if the resource was successfully removed; otherwise, <see langword="false"/>.</returns>
        public bool RemoveResource(string resourcePath)
        {
            if (resourcePath.Contains('/'))
            {
                resourcePath = resourcePath.Replace('/', Path.DirectorySeparatorChar);
            }

            return this.Resources.Remove(resourcePath);
        }

        /// <summary>
        /// creates the beams that spawn in the danger zone.
        /// </summary>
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
            
            //CDynamicProp zoneProp = Utilities.CreateEntityByName<CDynamicProp>("prop_dynamic");
            //if (zoneProp == null || !zoneProp.IsValid) return;
            //zoneProp.SetModel("models/zone_basic.vmdl");
            //Util.SetScale(zoneProp, dangerZoneDist);

            //zoneProp.Teleport(new Vector(randomizedpos[0], randomizedpos[1], 500));
            //zoneProp.DispatchSpawn();
            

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

                //Util.SetScale(zoneProp, dangerZoneDist);

            }, CounterStrikeSharp.API.Modules.Timers.TimerFlags.REPEAT | CounterStrikeSharp.API.Modules.Timers.TimerFlags.STOP_ON_MAPCHANGE);
        }

        /// <summary>
        /// moves the laser to the specified start and end positions.
        /// </summary>
        /// <remarks>
        /// Only used in the BeamSpawn method to move the laser beams in the danger zone.
        /// </remarks>
        /// <param name="laser">laser entity</param>
        /// <param name="start">start position</param>
        /// <param name="end">end position</param>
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

        /// <summary>
        /// Set the camera target for the player controller. Used by the drone.
        /// </summary>
        /// <param name="controller">Player controller</param>
        /// <param name="target">Target prop to set the camera to</param>
        void SetCameraTarget(CCSPlayerController? controller, CDynamicProp? target = null)
        {
            if (controller == null || !controller.IsValid) return; // check if controller is valid
            controller.PlayerPawn!.Value!.CameraServices!.ViewEntity!.Raw = target == null || !target.IsValid 
                ? uint.MaxValue : target.EntityHandle.Raw; // set the view entity to the target or reset
            Utilities.SetStateChanged(controller.PlayerPawn!.Value!, "CBasePlayerPawn", "m_pCameraServices"); // update the player (networking)
        }

        /// <summary>
        /// Initializes the socket.io connection and sets up the event listeners.
        /// </summary>
        public async void IO()
        {
            // Connect to the socket.io server!
            Socket = new SocketIOClient.SocketIO($"http://localhost:{WEBSITE_PORT}");

            Socket.OnConnected += async (sender, e) =>
            {
                // Set the listeners for the socket events
                Socket.On("buy", res =>
                {
                    var pin = res.GetValue<string>(); // Get the pin from the first argument
                    var buy = res.GetValue<string>(1); // Get the buy item from the second argument

                    var pl = players.Find((a) => a.SocketIOConnectionCode == pin); // Find the player by pin
                    if (pl != null) // Check if the player exists
                    {
                        if (!pl.Player.PawnIsAlive || !toBuy.TryGetValue(buy, out var neededMoney)) // return if player is dead or item is not found 
                        {
                            return;
                        }

                        if (pl.Player!.InGameMoneyServices!.Account < neededMoney)
                        {
                            // Player does not have enough money
                            // TODO: instead of ex. cz75, make a dictionary of names
                            pl.Player!.PrintToChat($"Nie masz wystarczająco pieniędzy, żeby kupić {buy}!"); 
                            return;
                        }


                        Server.NextFrame(() =>
                        {

                            // Remove the money from the player and update the socket
                            pl.Player!.InGameMoneyServices!.Account -= neededMoney;
                            Utilities.SetStateChanged(pl.Player!, "CCSPlayerController", "m_pInGameMoneyServices");
                            UpdPlayerMoney(pl, pl.Player!.InGameMoneyServices.Account);

                            switch (buy) // Check the buy item and give the player the item
                            // "cz75", "deagle", "mac10", "famas", "ssg", "armor-helmet", "medishot", "mobility"
                            {
                                case "cz75": pl.Player!.GiveNamedItem(CsItem.CZ75); break;
                                case "deagle": pl.Player!.GiveNamedItem(CsItem.Deagle); break;
                                case "mac10": pl.Player!.GiveNamedItem(CsItem.Mac10); break;
                                case "famas": pl.Player!.GiveNamedItem(CsItem.Famas); break;
                                case "ssg": pl.Player!.GiveNamedItem(CsItem.SSG08); break;

                                case "armor-helmet":
                                    pl.Player!.PlayerPawn!.Value!.ArmorValue = 100; // Set the armor value to 100

                                    // add helmet
                                    CCSPlayer_ItemServices? services = new CCSPlayer_ItemServices(pl.Player!.PlayerPawn.Value!.ItemServices!.Handle);
                                    services!.HasHelmet = true;
                                    Utilities.SetStateChanged(pl.Player!.PlayerPawn.Value, "CCSPlayerPawn", "m_ArmorValue");
                                    Utilities.SetStateChanged(pl.Player!.PlayerPawn.Value, "CBasePlayerPawn", "m_pItemServices");

                                    break;
                                case "medishot": pl.Player!.GiveNamedItem(CsItem.Healthshot); break;
                                case "mobility":

                                    // give 2 flashbangs (bumpmines), exojump and parachute
                                    pl.Player!.GiveNamedItem(CsItem.Flashbang);
                                    pl.Player!.GiveNamedItem(CsItem.Flashbang);
                                    pl.Items |= DZPlayer.DZItems.ExoJump | DZPlayer.DZItems.Parachute;
                                    break;
                                case "drone":
                                    // Set the drone health to 100 and give the player the drone item
                                    pl.droneHealth = 100; 
                                    pl.Items |= DZPlayer.DZItems.Drone;
                                    break;
                                default:
                                    // Send a random error message to confuse the player, because why not?
                                    pl.Player!.PrintToChat("Internal server error. Code: " + buy); 
                                    break;

                            }

                        });

                    }
                });

                // Send a secret message to the server, to tell it that we are connected and from cs
                // TODO: make this better, add multiple server support
                await Socket.EmitAsync("hi", "socket.io");

            };
            await Socket.ConnectAsync();

        }

        /// <summary>
        /// Sends the updated player money to the socket.io server.
        /// </summary>
        /// <param name="dzPlayer">Player</param>
        /// <param name="money">Money</param>
        public void UpdPlayerMoney(DZPlayer dzPlayer, int money)
        {
            // TODO: read money from the player controller instead of a parameter
            // send the money to the server if the socket is connected and the player has a connection code set
            if (Socket != null && Socket.Connected && dzPlayer.SocketIOConnectionCode != "")
            {
                Socket.EmitAsync("money", dzPlayer.SocketIOConnectionCode, money); 
            }

        }

        public override void Load(bool hotReload)
        {
            IO(); // connect to the socket.io server
            CreateMenus(); // create the menus


            Instance = this; // set the instance of the plugin

            // remove all fake entities, bump mines and weapon crates
            fakeents.Clear();
            bump_mines.Clear();
            weapon_crates.Clear();



            // Precache
            // This is the list of models that will be precached (models/ automatically added)
            string[] precachecomp =
            {
                "props_survival/drone/br_drone.vmdl",
                "props_survival/parachute/chute.vmdl",
                "weapons/w_eq_bumpmine.vmdl",
                "props_survival/cases/case_light_weapon.vmdl",
                "props_survival/cases/case_explosive.vmdl",
                "dev/dev_cube.vmdl",
                "zone_basic.vmdl",
            };

            // add all the models to the precache list
            foreach (var str in precachecomp)
                AddResource("models/" + str);

            // add a listener that will add the resources to cs2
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

        /// <summary>
        /// Drone take damage hook.
        /// </summary>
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
            // remove all timers, close the user data and unload the base plugin
            beamTimer?.Kill();
            moneyTimer?.Kill();
            updatePlayerRadarTimer?.Kill();
            UserData.Instance().Close();
            base.Unload(hotReload);
        }

        /// <summary>
        /// Wrapper class for the player radar information sent to the socket.io server.
        /// </summary>
        public class PlayerRadarI
        {
            //[JsonPropertyName("pin")]
            public string Pin { get; set; }
            //[JsonPropertyName("x")]
            public float x { get; set; }
            //[JsonPropertyName("y")]
            public float y { get; set; }

        }


        /// <summary>
        /// Make the timers for the danger zone and player radar updates.
        /// </summary>
        void MakeTimers()
        {
            // Create the danger zone's damage check
            zoneDamagePlayer = AddTimer(0.8f, () =>
            {
                foreach(var plCtrl in Utilities.GetPlayers())
                {
                    var dzPlayer = DZPlayer.FindByPlayerController(plCtrl, players.ToArray());
                    dzPlayer.distFromDZ = dangerZoneDist - Util.CalculateDistanceNH(new Vector(randomizedpos[0], randomizedpos[1], 0), plCtrl.PlayerPawn.Value.AbsOrigin!);
                    if (dzPlayer.distFromDZ < 0)
                    {
                        plCtrl!.PlayerPawn.Value!.Health -= 3;
                        //PlaySound("sounds/player/player_damagebody_08.vsnd", plCtrl.PlayerPawn.Value.AbsOrigin);
                        plCtrl.ExecuteClientCommand($"play sounds/player/player_damagebody_0{Random.Shared.Next(4, 9)}.vsnd");
                        if (plCtrl!.PlayerPawn.Value!.Health <= 0)
                        {
                            plCtrl.CommitSuicide(true, true);
                        }

                        Utilities.SetStateChanged(plCtrl!.PlayerPawn.Value!, "CBaseEntity", "m_iHealth");

                    }
                }
            }, TimerFlags.REPEAT);
            // Create the player radar update timer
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

            // Create the money timer, which gives players $200 every 30 seconds if they are alive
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

        /// <summary>
        /// Weapon crate break hook.
        /// </summary>
        [EntityOutputHook("prop_physics_multiplayer", "OnBreak")]
        public HookResult OnBreak(CEntityIOOutput output, string name, CEntityInstance activator, CEntityInstance caller, CVariant value, float delay)
        {
            try
            {
                if (caller == null || !caller.IsValid) return HookResult.Continue; // check if prop ent instance is valid
                var entity = Utilities.GetEntityFromIndex<CDynamicProp>((int)caller.Index); // get the prop from the index
                if (entity == null || !entity.IsValid) return HookResult.Continue; // check if the prop is valid
                if (activator != null && activator.IsValid && activator.DesignerName == "player") // check if the activator is a valid player 
                {
                    var plCtrl = new CCSPlayerController(activator.Handle);
                    if (plCtrl == null || !plCtrl.IsValid) return HookResult.Continue; // check if the player controller is valid

                    DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(plCtrl, players.ToArray()); // find the player in the players list

                    var weaponCrate = weapon_crates.Find((a) => a != null && a.RealEntity != null && a.RealEntity.IsValid && a.RealEntity.Handle == caller.Handle);
                    if (weaponCrate == null || !weaponCrate.IsValid) return HookResult.Continue; // check if the weapon crate is valid and exists in the list

                    // get a random weapon or item from the weapon crate
                    var ran = Random.Shared.Next(0, 6); 
                    var ran2 = Random.Shared.Next(0, 7);

                    if (!weaponCrate.Special) // check if the weapon is small or big
                    {
                        switch (ran) // small
                        {
                            // pistols
                            case 0: Util.SpawnWeapon("weapon_glock", weaponCrate.AbsOrigin); break;
                            case 1: Util.SpawnWeapon("weapon_usp_silencer", weaponCrate.AbsOrigin); break;
                            case 2: Util.SpawnWeapon("weapon_p250", weaponCrate.AbsOrigin); break;
                            case 3: Util.SpawnWeapon("weapon_tec9", weaponCrate.AbsOrigin); break;
                            // drone
                            case 4:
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
                            // money
                            case 5: // idk why it was commented out, but it was
                                if (plCtrl.InGameMoneyServices == null )
                                {
                                    break;
                                }
                                plCtrl.InGameMoneyServices.Account += 500;

                                Utilities.SetStateChanged(plCtrl, "CCSPlayerController", "m_pInGameMoneyServices");

                                plCtrl.PrintToChat("You got $500!");
                                UpdPlayerMoney(dzPlayer, plCtrl.InGameMoneyServices.Account);

                                break;
                        }
                        dzPlayer.gotPistol = true;
                    }
                    else
                        switch (ran2)
                        {

                            case 0: Util.SpawnWeapon("weapon_ak47", weaponCrate.AbsOrigin);break;
                            case 1: Util.SpawnWeapon("weapon_m4a1_silencer", weaponCrate.AbsOrigin); break;
                            case 2: Util.SpawnWeapon("weapon_ssg08", weaponCrate.AbsOrigin); break;
                            case 3: Util.SpawnWeapon("weapon_p90", weaponCrate.AbsOrigin); break;
                            case 4: Util.SpawnWeapon("weapon_mp9", weaponCrate.AbsOrigin); break;
                            case 5: Util.SpawnWeapon("weapon_negev", weaponCrate.AbsOrigin); break;
                            case 6: // idk why it was commented out, but it was
                                plCtrl.InGameMoneyServices!.Account += 1000;
                                plCtrl.PrintToChat("You got $1000!");
                                Utilities.SetStateChanged(plCtrl, "CCSPlayerController", "m_pInGameMoneyServices");

                                UpdPlayerMoney(dzPlayer, plCtrl.InGameMoneyServices.Account);
                                break;
                            

                            default: Util.SpawnWeapon("weapon_m4a1", weaponCrate.AbsOrigin); break;
                        }

                    // remove the weapon crate from the list and the fakeents list
                    fakeents.Remove(weaponCrate);
                    weapon_crates.Remove(weaponCrate);

                }
            }
            catch (AccessViolationException e)
            {
                Console.WriteLine(e.Message);

            }
            return HookResult.Continue;
        }


        /// <summary>
        /// Only used for debug purposes, creates a bump mine entity for the player.
        /// </summary>
        /// <param name="ct">Player controller</param>
        private void CreateBumpMineEnt(CCSPlayerController ct)
        {
            var f = ct.GiveNamedItem<CFlashbang>("weapon_flashbang"); // give the player a flashbang item

        }


        /// <summary>
        /// Event handlers for the plugin.
        /// </summary>
        void EventHandlers()
        {
            // OBSOLETE: This event handler is commented out, because it is replaced with the FindByPlayerController method.
            /*RegisterEventHandler<EventPlayerConnectFull>((@event, info) =>
            {
                if (@event.Userid == null) return HookResult.Continue;
                DZPlayer dzPlayer = new(@event.Userid);
                players.Add(dzPlayer);


                return HookResult.Continue;
            });*/
            
            RegisterEventHandler<EventPlayerDisconnect>((@event, info) =>
            {
                // remove the player on disconnect
                if (@event.Userid == null) return HookResult.Continue;
                DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(@event.Userid, [.. players]);


                if (dzPlayer != null)
                {
                    if (dzPlayer.isReady) // TODO: Rewrite ready system, or dont use it at all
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
                    // Spawn the player in a random place on the map
                    // TODO: Make it work in hexagons, that the player chooses.
                    Vector position = Util.GetRandomPosition();
                    dzPlayer.SpawnVec = position;
                    player.PlayerPawn.Value?.Teleport(position, null, new Vector(0, 0, -50));
                    dzPlayer.lastExplorePos = position;


                }



                Vector dronepos = Util.GetRandomPosition() - new Vector(0,0,50); // spawn the drone a lil bit below

                if (dzPlayer.drone != null && dzPlayer.drone.IsValid)
                {
                    // If drone exists and is valid teleport it to the position.
                    dzPlayer.drone.Teleport(dronepos);
                }
                else
                {

                    // Make the drone and teleport it to the pos
                    dzPlayer.drone = Utilities.CreateEntityByName<CDynamicProp>("prop_physics_override");
                    dzPlayer.drone!.Render = Color.FromArgb(200, 255, 0, 0);


                    dzPlayer.drone.SetModel("models/props_survival/drone/br_drone.vmdl");

                    //dzPlayer.drone.ad("OnTakeDamage")


                    dzPlayer.drone.DispatchSpawn();
                    dzPlayer.drone.Teleport(dronepos);

                }

                // 1 Player teams
                // TODO: 2/3 player teams, by moving to nonexistent teams. (CsTeam) Math.floor(i/3)+CsTeam.CounterTerrorist
                //       but do it when the round starts, and not here to make it simpler
                if (!ConVar.Find("mp_teammates_are_enemies")!.GetPrimitiveValue<bool>()) player.SwitchTeam(CsTeam.CounterTerrorist);

                // Add the start parachute, display perks, reset variables
                dzPlayer.Items |= DZPlayer.DZItems.StartParachute;
                dzPlayer.perkGetTime = casual_mode ? DateTime.MinValue : DateTime.Now.AddSeconds(10);
                if(player.Team != CsTeam.Spectator) startPerkMenu.Display(player, 10);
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
                player.PrintToChat($"Discord: {ChatColors.Blue}discord.gg/7jG3XwytUu{ChatColors.Default} | Website:{ChatColors.Blue}{WEBSITE}{ChatColors.Default}");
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
                // Get alive players
                List<CCSPlayerController> players = Utilities.GetPlayers().FindAll((player) => player.PawnIsAlive && player.PawnHealth > 0);
                int alive = players.Count;

                //Server.PrintToChatAll(@event.Userid.PlayerName + " died from " + @event.Attacker.PlayerName + ". Place: " + (alive));

                // Move the money from the dead player to the killer
                // TODO: make the dead player drop money instead of just moving it to the player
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

                Server.PrintToChatAll((alive - 1) + " people left!"); // say how many people are left

                if (alive == 2) // If there is 1 person alive (CLARIFY: why tf does it say 2 and not 1?) show the winner and terminate the round
                {
                    CCSPlayerController winner = players[0]; // Winner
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
                // For 2/3 player teams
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
                // Clear the fake entities, bump mines and weapon crates
                fakeents.Clear();
                bump_mines.Clear();
                weapon_crates.Clear();

                readyToSpawnBeams = true; // tell the plugin that it is ready to spawn the zone
                people = Utilities.GetPlayers().FindAll((player) => player.PawnIsAlive).Count; // get the number of players that are alive

                if (IsWarmup) Server.PrintToChatAll("Warmup"); // print to chat that the round is in warmup

                // Calculate the warmup end time and start time
                WarmupEnd = IsWarmup ? DateTime.Now.AddSeconds(gameRules != null ? Math.Min(gameRules.WarmupPeriodEnd - gameRules.WarmupPeriodStart, 100) : 120) : DateTime.Now.AddDays(1);
                WarmupStartTime = gameRules!.WarmupPeriodEnd! - gameRules.WarmupPeriodStart;

                // Set the danger zone distance and last danger zone wave
                dangerZoneDist = 12000;
                lastDangerZoneWave = 0;

                if (!casual_mode)
                {
                    // Add a fade effect to the players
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

                    // Fix this!!!!
                    // Set the player to the correct team in team mode
                    if (!IsWarmup && !ConVar.Find("mp_teammates_are_enemies")!.GetPrimitiveValue<bool>())
                    {

                        int team = (int)Math.Floor((float)player_num / 3) + (byte)CsTeam.CounterTerrorist;

                        player.PrintToChat(team.ToString());

                        player.SwitchTeam((CsTeam)team);

                    }
                    else player.SwitchTeam(CsTeam.CounterTerrorist); // Set the player to the Counter-Terrorist team if solo mode

                    player_num++; // add the player count for the team mode

                    //dzPlayer.freezeMsg = DateTime.Now.Add(TimeSpan.FromSeconds(10));
                    dzPlayer.Items = DZPlayer.DZItems.None; // reset items

                    if (!casual_mode)
                    {
                        // reset player pos
                        Vector position = Util.GetRandomPosition();
                        player.PlayerPawn.Value?.Teleport(position, null, new Vector(0, 0, -50));

                        // reset drone pos
                        Vector dronepos = Util.GetRandomPosition() - new Vector(0, 0, 50); // spawn the drone a lil bit below

                        if (dzPlayer.drone != null && dzPlayer.drone.IsValid)
                        {
                            // If drone exists and is valid teleport it to the position.
                            dzPlayer.drone.Teleport(dronepos);
                        }
                        else
                        {

                            // Make the drone and teleport it to the pos
                            dzPlayer.drone = Utilities.CreateEntityByName<CDynamicProp>("prop_physics_override");
                            dzPlayer.drone!.Render = Color.FromArgb(200, 255, 0, 0);


                            dzPlayer.drone.SetModel("models/props_survival/drone/br_drone.vmdl");

                            //dzPlayer.drone.ad("OnTakeDamage")


                            dzPlayer.drone.DispatchSpawn();
                            dzPlayer.drone.Teleport(dronepos);

                        }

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

                        var wcase = new WeaponCase(prop);
                        fakeents.Add(wcase);
                        weapon_crates.Add(wcase);

                    }

                    // Create the big weapon crates with weapons
                    // TODO: Make it work with multiple maps, not just blacksite, and add more crates
                    var weapon_pos = new List<(float, float, float)>
                    {
                        (849, 4428, 823),
                        (1334, 2942, 935),
                        (1391, 2756, 935),
                        (1082, 2775, 639),
                        (1459, -409, 511),
                        (3643, 286, 454),
                        (-1910, 3957, 960),
                        (-3623, 3003, 1040),
                        (-3863, 4098, 1200),
                        (-5133, 3040, 1505),
                        (-3594, -125, 1034),
                        (-2443, -682, 720),
                        (-1241, -542, 1336),
                        (1098, -859, 703),
                        (1640, -44, 703),
                        (4672, 2385, 2273),
                        (4610, 3777, 1449),
                        (5552, 3525, 656),
                        (4803, 2751, 731),
                        (-1861, 1558, 1660)
                    };

                    // spawn the weapon crates with weapons
                    foreach (var pos in weapon_pos)
                    {
                        CPhysicsPropMultiplayer? prop = Utilities.CreateEntityByName<CPhysicsPropMultiplayer>("prop_physics_multiplayer");

                        prop!.SetModel("models/props_survival/cases/case_light_weapon.vmdl");
                        prop.CBodyComponent!.SceneNode!.Owner!.Entity!.Flags = (uint)(prop.CBodyComponent!.SceneNode!.Owner!.Entity!.Flags & ~(1 << 2));

                        prop.Teleport(new Vector(pos.Item1, pos.Item2, pos.Item3));
                        prop.DispatchSpawn();
                        var wcase = new WeaponCase(prop) { Special = true };
                        fakeents.Add(wcase);
                        weapon_crates.Add(wcase);
                    }
                }

                return HookResult.Continue;
            });
            // Register the player jump event handler for the exojump
            RegisterEventHandler<EventPlayerJump>((@event, info) => {


                CCSPlayerController? player = @event.Userid;
                CCSPlayerPawn? playerPawn = player?.PlayerPawn.Value;
                if (player == null || playerPawn == null) return HookResult.Continue;
                DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(player, players.ToArray());

                bool hasExoJump = dzPlayer.Items.HasFlag(DZPlayer.DZItems.ExoJump);
                bool hasParachute = dzPlayer.Items.HasFlag(DZPlayer.DZItems.Parachute);

                if (!hasExoJump) return HookResult.Continue; // no exojump - return

                if (dzPlayer.exojumpNextUse.CompareTo(DateTime.Now) < 0) // if next use delay is over
                {
                    dzPlayer.exojumpNextUse = DateTime.Now.AddSeconds(exojump_abc);
                    AddTimer(0.15f, () => // add a 150 ms delay to the exojump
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

                            // if the player is ducking, increase the speed, but not the height
                            vec *= player.Buttons.HasFlag(PlayerButtons.Duck) ? 1.05f : 1;
                            vec.Z += player.Buttons.HasFlag(PlayerButtons.Duck) ? 30 : 70;

                            playerPawn.Teleport(null, null, vec);


                        },TimerFlags.REPEAT | TimerFlags.STOP_ON_MAPCHANGE);

                        AddTimer(0.5f, () => {

                            thisTimer.Kill(); // remove the timer after half a second

                        });

                        //PlaySound("sounds/items/healthshot_success_01.vsnd", player.PlayerPawn.Value.AbsOrigin);
                        //player.ExecuteClientCommand($"play sounds/exojump{(player.Buttons.HasFlag(PlayerButtons.Duck) ? "_long" : "")}.vsnd");
                        // play the exojump sound
                        player.PlayerPawn.Value!.EmitSound($"dangerzone.exojump{(player.Buttons.HasFlag(PlayerButtons.Duck) ? "_long" : "")}", volume: 10);

                    });
                }

                return HookResult.Continue;
            }, HookMode.Post);
        }

        /// <summary>
        /// Register the plugin listeners.
        /// </summary>
        void Listen()
        {
            // unused vars
            // Random smokeRNG = new Random();
            // Dictionary<string, int> smokeDict = new Dictionary<string, int>();

            RegisterListener<Listeners.OnEntitySpawned>(entity =>
            {

                // Replace the flashbang projectile with a bump mine
                if (entity.DesignerName == "flashbang_projectile")
                {
                    CFlashbangProjectile decoy = new CFlashbangProjectile(entity.Handle);

                    Server.NextFrame(() =>
                    {
                        CPhysicsPropMultiplayer? prop = Utilities.CreateEntityByName<CPhysicsPropMultiplayer>("prop_physics_multiplayer");

                        if(prop == null || !prop.IsValid) return; // oopsie i forgot to check if the prop is valid last time

                        // get the flashbang pos and velocity and remove it
                        Vector or = new Vector(decoy!.AbsOrigin!.X, decoy.AbsOrigin.Y, decoy.AbsOrigin.Z); 
                        Vector vel = new Vector(decoy.AbsVelocity.X / 1.5f, decoy.AbsVelocity.Y, decoy.AbsVelocity.Z / 1.5f);
                        decoy.Remove();

                        //Server.PrintToChatAll($"{or.X} {or.Y} {or.Z} - {vel.X} {vel.Y} {vel.Z}");


                        prop!.SetModel("models/weapons/w_eq_bumpmine.vmdl");
                        prop.CBodyComponent!.SceneNode!.Owner!.Entity!.Flags = (uint)(prop.CBodyComponent!.SceneNode!.Owner!.Entity!.Flags & ~(1 << 2));

                        prop.Teleport(or + vel / 8, null, vel);
                        prop.Spawnflags = 2; 
                        prop.DispatchSpawn();
                        prop.Teleport(or + vel / 8, null, vel);

                        // register the fake entity
                        var bump = new Bumpmine(prop) { AbsVelocity = vel };
                        fakeents.Add(bump);
                        bump_mines.Add(bump);

                    });
                }

            });
            // No idea why it was there, so i commented it out
            /*
            RegisterEventHandler<EventPlayerShoot>((ev, gei) =>
            {
                if (ev.Userid == null || !ev.Userid.IsValid) return HookResult.Continue;

                CPhysicsPropOverride prop = gameRules!.FindPickerEntity<CPhysicsPropOverride>(ev.Userid)!;
                if (prop == null) return HookResult.Continue;

                prop.Teleport(prop.AbsOrigin! + new Vector(Random.Shared.Next(-100, 100), Random.Shared.Next(-100, 100), Random.Shared.Next(-100, 100)));

                return HookResult.Continue;
            });
            */

            RegisterListener<Listeners.OnTick>(Tick);
        }


    }
}
