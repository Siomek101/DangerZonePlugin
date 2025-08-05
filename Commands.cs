using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Utils;

namespace DangerZonePlugin
{
    public partial class DangerZone : BasePlugin
    {   
        // Thanks to @joakimo on discord
        [ConsoleCommand("tprandom")]
        public void TeleportRandomCommand(CCSPlayerController player, CommandInfo command)
        {
            if (!DEBUG) return;
            Vector position = Util.GetRandomPosition();
            player.PlayerPawn.Value?.Teleport(position);
        }
        void Commands()
        {
            AddCommand("dz_setconnectioncode", "", (controller, info) => {

                if (controller == null) return;

                DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(controller, players.ToArray());

                if (dzPlayer == null)
                {
                    dzPlayer = new(controller);
                    players.Add(dzPlayer);
                }

                dzPlayer.SocketIOConnectionCode = info.ArgString;

                controller.PrintToChat("Successfully set connection code!");

                // Update Player Tablet
                UpdPlayerMoney(dzPlayer, controller.InGameMoneyServices!.Account);

            });
            AddCommand("only_knife", "", (a, b) =>
            {
                sv_only_knife = !sv_only_knife;
            });
            AddCommand("rank", "", (a, b) =>
            {
                if (a != null && a.IsValid) a.PrintToChat("Rank: Poopster 1");
            });
            AddCommand("casual_mode", "", (a, b) =>
            {
                casual_mode = !casual_mode;
            });
            AddCommand("buggy", "", (a, b) =>
            {
                if (exojump_abc != -1) exojump_abc = -1;
                else exojump_abc = normal_exojump;
            });

            AddCommand("teambtr", "", (a, b) =>
            {
                if (a == null || !a.IsValid) return;

                a.SwitchTeam(CsTeam.None);
            });


            AddCommand("dz_sp_crate", "", (ct, inf) =>
            {
                if (ct == null || !ct.IsValid) return;

                CPhysicsPropMultiplayer? prop = Utilities.CreateEntityByName<CPhysicsPropMultiplayer>("prop_physics_multiplayer");

                prop!.SetModel("models/props_survival/cases/case_explosive.vmdl");
                prop.CBodyComponent!.SceneNode!.Owner!.Entity!.Flags = (uint)(prop.CBodyComponent!.SceneNode!.Owner!.Entity!.Flags & ~(1 << 2));
                Vector pos = ct.PlayerPawn.Value!.AbsOrigin!;
                pos.Z -= 10;
                prop.Teleport(pos);
                prop.DispatchSpawn();

                weapon_crates.Add(new WeaponCase(prop));
            });
            AddCommand("dz_sp_crate2", "", (ct, inf) =>
            {
                if (ct == null || !ct.IsValid) return;

                CPhysicsPropMultiplayer? prop = Utilities.CreateEntityByName<CPhysicsPropMultiplayer>("prop_physics_multiplayer");

                prop!.SetModel("models/props_survival/cases/case_light_weapon.vmdl");
                prop.CBodyComponent!.SceneNode!.Owner!.Entity!.Flags = (uint)(prop.CBodyComponent!.SceneNode!.Owner!.Entity!.Flags & ~(1 << 2));
                Vector pos = ct.PlayerPawn.Value!.AbsOrigin!;
                pos.Z -= 10;
                prop.Teleport(pos);
                prop.DispatchSpawn();

                weapon_crates.Add(new WeaponCase(prop) { Special = true });
            });


            AddCommand("dz_give_exojump", "Gives exojump", (controller, info) => {
                if (!DEBUG) return;
                if (controller == null) return;

                DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(controller, players.ToArray());

                if (dzPlayer == null)
                {
                    dzPlayer = new(controller);
                    players.Add(dzPlayer);
                }

                dzPlayer.Items |= DZPlayer.DZItems.ExoJump;

            });
            AddCommand("dz_give_parachute", "Gives exojump", (controller, info) => {
                if (!DEBUG) return;

                if (controller == null) return;

                DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(controller, players.ToArray());

                if (dzPlayer == null)
                {
                    dzPlayer = new(controller);
                    players.Add(dzPlayer);
                }

                dzPlayer.Items |= DZPlayer.DZItems.Parachute;

            });
            AddCommand("dz_remove_items", "Removes items", (controller, info) =>
            {

                if (!DEBUG) return;
                if (controller == null) return;

                DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(controller, players.ToArray());

                if (dzPlayer == null)
                {
                    dzPlayer = new(controller);
                    players.Add(dzPlayer);
                }

                dzPlayer.Items = DZPlayer.DZItems.None;

            });



            AddCommand("dz_tablet", "Open/Close tablet menu", (controller, info) => {


                if (controller == null) return;

                DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(controller, players.ToArray());

                if (dzPlayer == null)
                {
                    dzPlayer = new(controller);
                    players.Add(dzPlayer);
                }

                dzPlayer.freezeMsg = dzPlayer.freezeMsg.CompareTo(DateTime.Now) < 0 ? DateTime.Now.AddMinutes(10) : DateTime.MinValue;
                dzPlayer.buyID = 0;
                dzPlayer.tabletMenuID = 0;
            });

            AddCommand("dz_down", "Buy - go down", (controller, info) => {


                if (controller == null) return;

                DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(controller, players.ToArray());

                if (dzPlayer == null)
                {
                    dzPlayer = new(controller);
                    players.Add(dzPlayer);
                }

                DZ_Down(dzPlayer);
            });
            AddCommand("dz_up", "Buy - go up", (controller, info) => {


                if (controller == null) return;

                DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(controller, players.ToArray());

                if (dzPlayer == null)
                {
                    dzPlayer = new(controller);
                    players.Add(dzPlayer);
                }

                DZ_Up(dzPlayer);
            });
            AddCommand("dz_buy", "Buy current selection", (controller, info) => {


                if (controller == null) return;

                DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(controller, players.ToArray());

                if (dzPlayer == null)
                {
                    dzPlayer = new(controller);
                    players.Add(dzPlayer);
                }

                if (dzPlayer.freezeMsg.CompareTo(DateTime.Now) < 0)
                {
                    dzPlayer.freezeMsg = DateTime.Now.AddMinutes(10);
                    dzPlayer.buyID = 0;
                    dzPlayer.tabletMenuID = 0;
                    return;
                }

                DZ_Select(dzPlayer);
            });
            AddCommand("buy", "Buys", (controller, info) => {
                PlayerBuy(controller!, info.ArgString);
            });

            AddCommand("dz_buy_exojump", "Buys ExoJump", (controller, info) => {

                if (!DEBUG) return;
                if (controller == null) return;

                DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(controller, players.ToArray());

                if (dzPlayer == null)
                {
                    dzPlayer = new(controller);
                    players.Add(dzPlayer);
                }

                if (dzPlayer.Items.HasFlag(DZPlayer.DZItems.ExoJump)) return;

                if (controller.InGameMoneyServices!.Account < 2000)
                {
                    controller.PrintToChat("Not enough money to buy ExoJump!");
                    return;
                }

                controller.InGameMoneyServices.Account = controller.InGameMoneyServices.Account - 2000;

                UpdPlayerMoney(dzPlayer, controller.InGameMoneyServices.Account);

                dzPlayer.Items |= DZPlayer.DZItems.ExoJump;
                controller.PrintToChat("Bought ExoJump");

            });
            AddCommand("dz_buy_parachute", "Buys parachute", (controller, info) => {

                if (!DEBUG) return;
                if (controller == null) return;

                DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(controller, players.ToArray());

                if (dzPlayer == null)
                {
                    dzPlayer = new(controller);
                    players.Add(dzPlayer);
                }

                if (dzPlayer.Items.HasFlag(DZPlayer.DZItems.Parachute)) return;

                if (controller.InGameMoneyServices!.Account < 2000)
                {
                    controller.PrintToChat("Not enough money to buy a parachute!");
                    return;
                }
                controller.InGameMoneyServices.Account = controller.InGameMoneyServices.Account - 2000;
                UpdPlayerMoney(dzPlayer, controller.InGameMoneyServices.Account);

                dzPlayer.Items |= DZPlayer.DZItems.Parachute;
                controller.PrintToChat("Bought a parachute");

            });

            AddCommand("ready", "readies up", (controller, info) => {
                if (controller == null) return;

                DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(controller, players.ToArray());

                if (dzPlayer == null)
                {
                    dzPlayer = new(controller);
                    players.Add(dzPlayer);
                }

                if (!IsWarmup)
                {
                    controller.PrintToChat("You cannot ready up in warmup.");
                    return;
                }

                if (dzPlayer.isReady)
                {
                    dzPlayer.isReady = false;
                    ReadyPeople--;
                    controller.PrintToChat("You are now not ready. Type !ready to ready up.");
                }
                else
                {
                    dzPlayer.isReady = true;
                    ReadyPeople++;
                    controller.PrintToChat("You are now ready. Type !ready to not be ready.");
                }


                List<CCSPlayerController> playes = Utilities.GetPlayers().FindAll((player) => (int)player.Team > 1 && !player.IsBot);
                int alive = playes.Count;
                Server.PrintToChatAll($"{ReadyPeople}/{(alive < 2 ? 2 : alive)} players are ready.");

                if (alive >= 2 && alive >= ReadyPeople)
                {
                    Server.PrintToChatAll($"Everyone is ready. Starting in 3 seconds.");

                    AddTimer(3, () =>
                    {
                        if (alive >= 2 && alive == ReadyPeople)
                        {
                            Server.PrintToChatAll($"Starting...");
                            Server.ExecuteCommand("mp_warmup_end");

                            foreach (var item in players)
                            {

                                item.isReady = false;
                            }
                        }
                        else
                        {
                            Server.PrintToChatAll($"Cannot start.");

                        }

                    });

                }
            });

            AddCommand("gimme_bump", "", (controller, info) => {

                if (controller == null) return;

                CreateBumpMineEnt(controller);

            });
            AddCommand("fast_zon", "", (controller, info) => {

                if (controller == null) return;

                dangerZoneDist -= 20;

            });
        }

    }
}
