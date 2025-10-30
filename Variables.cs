using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Cvars;

namespace DangerZonePlugin
{
    public partial class DangerZone : BasePlugin
    {
        public static readonly bool DEBUG = false;

        // Module Attrs
        public override string ModuleName => "Danger Zone Plugin";
        public override string ModuleAuthor => "Siomek101";
        public override string ModuleVersion => "1.0";

        // Constants

        public const string WEBSITE = "http://srv.scrooge2025.pl:2060";
        public const string WEBSITE_PORT = "2060";
        public const int TEAMMODE_TEAMSIZE = 1; // 2 players per team

        const double normal_exojump = 0.7;
        double exojump_abc = normal_exojump;

        // Variables
        public static DangerZone? Instance;

        HashSet<string> Resources = new HashSet<string>();


        bool tw = false;
        int tick = 0;
        List<FakeEnt> fakeents = new List<FakeEnt>();
        List<Bumpmine> bump_mines = new List<Bumpmine>();
        List<WeaponCase> weapon_crates = new List<WeaponCase>();
        public List<DZPlayer> players = new();

        public float dangerZoneDist = 10000;
        int[] randomizedpos = { 0, 0 };
        public int ReadyPeople = 0;

        bool readyToSpawnBeams = true;
        bool sv_only_knife = false;
        bool done = false;
        DateTime WarmupEnd = DateTime.MinValue;
        float WarmupStartTime = -1;
        bool casual_mode = false;


        CounterStrikeSharp.API.Modules.Timers.Timer? beamTimer;
        CounterStrikeSharp.API.Modules.Timers.Timer? moneyTimer;
        CounterStrikeSharp.API.Modules.Timers.Timer? updatePlayerRadarTimer;
        CounterStrikeSharp.API.Modules.Timers.Timer? zoneDamagePlayer;

        // Variables-ish

        CCSGameRules? gameRules
        {
            get
            {
                return Utilities.FindAllEntitiesByDesignerName<CCSGameRulesProxy>("cs_gamerules").First().GameRules!;
            }
        }

        public double WarmupTime
        {
            get
            {
                return ConVar.Find("mp_warmup_pausetimer")!.GetPrimitiveValue<int>() != 0 ? 0 : WarmupEnd.Subtract(DateTime.Now).TotalSeconds;
            }
        }
        public bool IsWarmup
        {
            get
            {
                return gameRules is not null && gameRules.WarmupPeriod;
            }
        }

        public SocketIOClient.SocketIO? Socket { get => socket; set => socket = value; }

        SocketIOClient.SocketIO? socket;

        Dictionary<string, int> toBuy = new Dictionary<string, int>
        {
            { "cz75", 750},
            { "deagle", 1750},
            { "mac10", 1750},
            { "famas", 3750},
            { "ssg", 3750},
            { "armor-helmet", 1000},
            { "medishot", 500},
            { "mobility", 2100},
            { "drone", 1900},
        };
        uint lastDangerZoneWave = 0;
        bool sentsocketdangerzone = false;
    }
}
