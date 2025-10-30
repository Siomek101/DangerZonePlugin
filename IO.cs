using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Entities.Constants;

namespace DangerZonePlugin
{
    public partial class DangerZone : BasePlugin
    {
        /// <summary>
        /// Initializes the socket.io connection and sets up the event listeners.
        /// </summary>
        public async void IO()
        {
            // Connect to the socket.io server!
            Socket = new SocketIOClient.SocketIO($"http://srv.scrooge2025.pl:{WEBSITE_PORT}");

            Socket.OnConnected += async (sender, e) =>
            {
                // Set the listeners for the socket events
                Socket.On("buy", res =>
                {
                    var pin = res.GetValue<string>(); // Get the pin from the first argument
                    var buy = res.GetValue<string>(1); // Get the buy item from the second argument

                    var pl = players.Find((a) => a.SocketIOConnectionCode == pin); // Find the player by pin
                    if (pl != null && pl.IsValid) // Check if the player exists
                    {
                        if (!pl.IsAlive || !toBuy.TryGetValue(buy, out var neededMoney)) // return if player is dead or item is not found 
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
    }
}
