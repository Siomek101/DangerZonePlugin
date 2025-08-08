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
    public class DZPlayer
    {
        public enum DZItems
        {
            None = 0,
            ExoJump = 1,
            Parachute = 1 << 1,
            StartParachute = 1 << 2,
            Drone = 1 << 3,
            Other = 1 << 4,
        }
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

        public CCSPlayerController Player;
        public DZItems Items;
        public DZPerks StartPerk;
        public DateTime freezeMsg = DateTime.MinValue;
        public DateTime exojumpNextUse = DateTime.MinValue;
        public Vector SpawnVec = Vector.Zero;

        public CDynamicProp Parachute;

        public int buyID = 0;
        public int tabletMenuID = 0;
        public DateTime dzDamageTime = DateTime.MinValue;
        public DateTime perkGetTime = DateTime.MinValue;
        public bool gotPerks = false;
        public float exploreDistance = 0;
        public Vector lastExplorePos = Vector.Zero;
        public bool isReady = false;
        public bool gotPistol = false;
        public float distFromDZ = 0;

        public CDynamicProp? drone;
        public Vector droneStuckPos = Vector.Zero;
        public bool targetsDrone = false;
        public int droneHealth = 100;


        public string SocketIOConnectionCode = "";

        public bool IsValid
        {
            get {
                return Player != null && Player.IsValid && Player.Pawn != null && Player.Pawn.IsValid; 
            }
        }


        public PlayerButtons lastBtns = 0;

        public void Win()
        {
            if (Player.IsBot) return;

            UserData.User? usr = UserData.Instance().GetUser((long)(Player.SteamID - long.MaxValue), Player.PlayerName);

            if (usr == null) return;

            UserData.User user = (UserData.User)usr;
            user.Wins += 1;

            UserData.Instance().UpdateUser(user);

        }
        public void Lose()
        {

            if (Player.IsBot) return;

            UserData.User? usr = UserData.Instance().GetUser((long)(Player.SteamID - long.MaxValue), Player.PlayerName);

            if (usr == null) return;

            UserData.User user = (UserData.User)usr;
            user.Loses += 1;

            UserData.Instance().UpdateUser(user);
        }

        public void KilledPerson()
        {

            if (Player.IsBot) return;

            UserData.User? usr = UserData.Instance().GetUser((long)(Player.SteamID - long.MaxValue), Player.PlayerName);

            if (usr == null) return;

            UserData.User user = (UserData.User)usr;
            user.Kills += 1;

            UserData.Instance().UpdateUser(user);
        }

        public DZPlayer(CCSPlayerController player)
        {
            Player = player;
            Items = DZItems.None;

            if (player.IsBot) return;
            UserData.Instance().GetUser((long)(player.SteamID - long.MaxValue), player.PlayerName);

        }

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
