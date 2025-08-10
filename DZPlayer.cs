using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Modules.Utils;

namespace DangerZonePlugin
{
    /// <summary>
    /// Wrapper for a player controller.
    /// </summary>
    public class DZPlayer
    {
        /// <summary>
        /// Items that a player can have, ex: ExoJump, Parachute, Drone
        /// </summary>
        public enum DZItems
        {
            None = 0,
            ExoJump = 1,
            Parachute = 1 << 1,
            StartParachute = 1 << 2,
            Drone = 1 << 3,
            Other = 1 << 4,
        }
        /// <summary>
        /// Perks that are set up for a player at the start, ex: ExoJump, Parachute, MediShot
        /// </summary>
        public enum DZPerks
        {
            None = 0,
            ExoJump = 1,
            Parachute = 1 << 1,
            MediShot = 1 << 2,
            Zeus = 1 << 3,
            KevlarHelmet = 1 << 4,
            BonusExploreMoney = 1 << 5,

        }

        public CCSPlayerController Player; // The player controller associated with this DZPlayer
        public DZItems Items; // The items that this player has, such as ExoJump or Parachute
        public DZPerks StartPerk; // The perks that this player has at the start, such as ExoJump or Parachute
        public DateTime freezeMsg = DateTime.MinValue; // Freeze message time, before used for the menu, now unused
        public DateTime exojumpNextUse = DateTime.MinValue; // Delay for the next use of ExoJump
        public Vector SpawnVec = Vector.Zero; // The spawn vector of the player, used for teleporting to the spawn, TODO: maybe add a way to see this on radar?

        public CDynamicProp Parachute; // The parachute entity for the player, used for the parachute item

        public int buyID = 0; // The ID of the item that the player is buying, used for the buy menu, now unused
        public int tabletMenuID = 0; // The ID of the tablet menu that the player is using, used for the tablet menu, now unused
        public DateTime dzDamageTime = DateTime.MinValue; // The time when the player was last damaged by the danger zone, used for the danger zone damage timer, now unused
        public DateTime perkGetTime = DateTime.MinValue; // The time when the player got the perk, used for the perk timer.
        public bool gotPerks = false; // Whether the player got the perks or not, used for the perk timer
        public float exploreDistance = 0; // The distance that the player has explored, used for the explore distance calculation
        public Vector lastExplorePos = Vector.Zero; // The last position that the player explored, used to calculate the explore distance
        public bool isReady = false; // Whether the player is ready to start the game, used for the ready check
        public bool gotPistol = false; // Whether the player got the pistol at the start, used for the weapon case, now unused
        public float distFromDZ = 0; // The distance from the danger zone, used for the danger zone damage calculation, and displaying the distance

        public CDynamicProp? drone; // The drone entity for the player, used for the drone item
        public Vector droneStuckPos = Vector.Zero; // unused
        public bool targetsDrone = false; // Whether the player is targeting the drone
        public int droneHealth = 100; // The health of the drone

        public string SocketIOConnectionCode = ""; // The connection code for the Socket.IO connection, used for the web interface

        /// <summary>
        /// Gets whether the player is valid, meaning the player controller and pawn are not null and valid.
        /// TODO: use this instead of checking Player.IsValid and Player.Pawn.IsValid separately.
        /// </summary>
        public bool IsValid
        {
            get
            {
                return Player != null && Player.IsValid && Player.Pawn != null && Player.Pawn.IsValid && Player.PlayerPawn != null && Player.PlayerPawn.IsValid;
            }
        }
        /// <summary>
        /// Gets whether the player is alive.
        /// </summary>
        public bool IsAlive
        {
            get
            {
                return IsValid && Player.PawnIsAlive && Player.PlayerPawn.Value!.Health > 0;
            }
        }


        public PlayerButtons lastBtns = 0; // The last buttons that the player pressed, used for checking if the player already pressed a button.

        /// <summary>
        /// Used for userdata statistics, UserData is unused, but the methods are still here for future use.
        /// </summary>
        public void Win()
        {
            if (Player.IsBot) return;

            UserData.User? usr = UserData.Instance().GetUser((long)(Player.SteamID - long.MaxValue), Player.PlayerName);

            if (usr == null) return;

            UserData.User user = (UserData.User)usr;
            user.Wins += 1;

            UserData.Instance().UpdateUser(user);

        }
        /// <summary>
        /// Used for userdata statistics, UserData is unused, but the methods are still here for future use.
        /// </summary>
        public void Lose()
        {

            if (Player.IsBot) return;

            UserData.User? usr = UserData.Instance().GetUser((long)(Player.SteamID - long.MaxValue), Player.PlayerName);

            if (usr == null) return;

            UserData.User user = (UserData.User)usr;
            user.Loses += 1;

            UserData.Instance().UpdateUser(user);
        }

        /// <summary>
        /// Used for userdata statistics, UserData is unused, but the methods are still here for future use.
        /// </summary>
        public void KilledPerson()
        {

            if (Player.IsBot) return;

            UserData.User? usr = UserData.Instance().GetUser((long)(Player.SteamID - long.MaxValue), Player.PlayerName);

            if (usr == null) return;

            UserData.User user = (UserData.User)usr;
            user.Kills += 1;

            UserData.Instance().UpdateUser(user);
        }

        /// <summary>
        /// Player constructor
        /// </summary>
        /// <param name="player">Player controller</param>
        public DZPlayer(CCSPlayerController player)
        {
            Player = player;
            Items = DZItems.None;

            if (player.IsBot) return;
            UserData.Instance().GetUser((long)(player.SteamID - long.MaxValue), player.PlayerName);

        }

        /// <summary>
        /// Finds or creates a DZPlayer instance based on the given player controller.
        /// </summary>
        /// <param name="player">Player Controller</param>
        /// <param name="controllers">List of DZPlayers.</param>
        /// <returns>The player</returns>
        public static DZPlayer FindByPlayerController(CCSPlayerController player, DZPlayer[] controllers)
        {
            foreach (var controller in controllers)
            {
                if (player == controller.Player) return controller;
            }

            var dzPlayer = new DZPlayer(player);
            DangerZone.Instance?.players.Add(dzPlayer);

            return dzPlayer;
        }
    }
}
