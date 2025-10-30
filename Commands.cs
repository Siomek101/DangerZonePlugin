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

        /// <summary>
        /// Command that teleports the player to a random position in the sky, if the DEBUG flag is enabled.
        /// </summary>
        /// <param name="player">Player Controller</param>
        /// <param name="command">Command info</param>
        [ConsoleCommand("tprandom")]
        public void TeleportRandomCommand(CCSPlayerController player, CommandInfo command)
        {
            if (!DEBUG) return;
            Vector position = Util.GetRandomPosition();
            player.PlayerPawn.Value?.Teleport(position);
        }
        /// <summary>
        /// Commands for the Danger Zone plugin.
        /// </summary>
        void Commands()
        {
            AddCommand("dz_setconnectioncode", "", (controller, info) => {

                if (controller == null) return; // Safety check

                // Gets the DZPlayer instance for the controller, sets the connection code, and sends a success message
                DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(controller, players.ToArray());
                dzPlayer.SocketIOConnectionCode = info.ArgString;
                controller.PrintToChat("Successfully set connection code!");

                if (controller.InGameMoneyServices == null) return;

                // Update Player Tablet
                UpdPlayerMoney(dzPlayer, controller.InGameMoneyServices.Account);

            });
            // Swaps the sv_only_knife variable. UNUSED
            AddCommand("only_knife", "", (a, b) =>
            {
                sv_only_knife = !sv_only_knife;
            });
            // Prints a funny rank message to the player.
            AddCommand("rank", "", (a, b) =>
            {
                if (a != null && a.IsValid) a.PrintToChat("Rank: Poopster 1");
            });
            // Toggles the casual mode variable, UNUSED
            AddCommand("casual_mode", "", (a, b) =>
            {
                casual_mode = !casual_mode;
            });
            // Toggles the buggy, first version of the exojump.
            AddCommand("buggy", "", (a, b) =>
            {
                if (exojump_abc != -1) exojump_abc = -1;
                else exojump_abc = normal_exojump;
            });

            // Changes the player's team to None, used for debugging purposes for the team mode.
            AddCommand("teambtr", "", (a, b) =>
            {
                if (a == null || !a.IsValid) return;

                a.SwitchTeam(CsTeam.None);
            });

            // Creates a weapon case entity, used for a showcase video, commented out for now.
            /*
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
            });*/

            // Debug command to give the player exojump
            AddCommand("dz_give_exojump", "Gives exojump", (controller, info) => {
                if (!DEBUG) return;
                if (controller == null) return;

                DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(controller, players.ToArray());

                dzPlayer.Items |= DZPlayer.DZItems.ExoJump;

                
            });
            // Debug command to give the player a parachute
            AddCommand("dz_give_parachute", "Gives exojump", (controller, info) => {
                if (!DEBUG) return;

                if (controller == null) return;

                DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(controller, players.ToArray());

                dzPlayer.Items |= DZPlayer.DZItems.Parachute;

            });
            // Debug command to remove all DZ items from the player
            AddCommand("dz_remove_items", "Removes items", (controller, info) =>
            {

                if (!DEBUG) return;
                if (controller == null) return;

                DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(controller, players.ToArray());

                dzPlayer.Items = DZPlayer.DZItems.None;

            });

            // Old commands for buying items, commented out.
            /*
            AddCommand("dz_buy_exojump", "Buys ExoJump", (controller, info) => {

                if (!DEBUG) return;
                if (controller == null) return;

                DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(controller, players.ToArray());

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
            */
            // Ready system,
            // TODO: Make it better, maybe use a menu?
            AddCommand("ready", "readies up", (controller, info) => {
                if (controller == null) return;

                DZPlayer? dzPlayer = DZPlayer.FindByPlayerController(controller, players.ToArray());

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

            // For debugging and cheating :) purposes
            AddCommand("gimme_bump", "", (controller, info) => {

                if (controller == null) return;

                CreateBumpMineEnt(controller);

            });
            // For debugging and cheating :) purposes
            AddCommand("fast_zon", "", (controller, info) => {

                if (controller == null) return;

                dangerZoneDist -= 20;

            });
        }

    }
}
