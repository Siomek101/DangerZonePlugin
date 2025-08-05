//#define USERDATA


using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Cvars;
using CounterStrikeSharp.API.Modules.Entities;
using CounterStrikeSharp.API.Modules.Entities.Constants;
using CounterStrikeSharp.API.Modules.Events;
using CounterStrikeSharp.API.Modules.Timers;
using CounterStrikeSharp.API.Modules.Utils;
using Microsoft.Extensions.Logging;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;

namespace DangerZonePlugin
{
    public abstract class FakeEnt
    {
        public CPhysicsPropMultiplayer? RealEntity;

        bool Removed = false;
        public bool IsValid { get { return !Removed && RealEntity != null && RealEntity.IsValid; } }

        public Vector AbsOrigin
        {
            get
            {
                if (!IsValid) return Vector.Zero;
                return RealEntity.AbsOrigin;
            }
            set
            {
                if (!IsValid) return;
                Teleport(value);
            }
        }
        public QAngle AbsRotation
        {
            get
            {
                if (!IsValid) return QAngle.Zero;
                return RealEntity.AbsRotation;
            }
            set
            {
                if (!IsValid) return;
                Teleport(angles: value);
            }
        }
        
        Vector FakeVelocity = new Vector(0,0,0);

        public Vector AbsVelocity
        {
            get
            {
                if (!IsValid) return Vector.Zero;
                return FakeVelocity;
            }
            set
            {
                if (!IsValid) return;
                FakeVelocity = value;
            }
        }

        public void Teleport(Vector? position = null, QAngle? angles = null, Vector? velocity = null)
        {
            RealEntity.Teleport(position, angles, velocity);
        }

        public void Remove()
        {
            RealEntity.Remove();

            Removed = true;
        }

        public bool TickEnabled = false;
        public virtual void OnTick()
        {
            AbsOrigin += AbsVelocity/120;
            AbsVelocity /= 1.07f;
        }

        

    }
    public class Bumpmine : FakeEnt
    {
        bool stuck = false;
        Vector stuckPos = Vector.Zero;
        float lastVel = 0;

        public bool IsActive = false;

        public Bumpmine(CPhysicsPropMultiplayer prop) {
            RealEntity = prop;
            TickEnabled = true;
            lastVel = AbsOrigin.Z;
        }

        public override void OnTick()
        {
            base.OnTick();

            if (stuck)
            {
                if (AbsOrigin.X != stuckPos.X || AbsOrigin.Y != stuckPos.Y || AbsOrigin.Z != stuckPos.Z)
                {
                    AbsOrigin = new Vector(stuckPos.X, stuckPos.Y, stuckPos.Z);
                }
            }
            else
            {
                if (AbsVelocity.Z <= 0.1 && AbsOrigin.Z - lastVel > 0)
                { 
                    stuckPos = new Vector(AbsOrigin.X, AbsOrigin.Y, AbsOrigin.Z);
                    stuck = true;
                    DangerZone.Instance.AddTimer(0.5f, () =>
                    {
                        IsActive = true;
                    });
                }
                lastVel = AbsOrigin.Z;
            }
        }
    }
    public class WeaponCase : FakeEnt
    {
        bool stuck = false;

        Vector stuckPos = Vector.Zero;


        public WeaponCase(CPhysicsPropMultiplayer prop)
        {
            RealEntity = prop;
            TickEnabled = true;
        }

        public override void OnTick()
        {
            base.OnTick();

            if (stuck)
            {
                if(AbsOrigin != stuckPos)
                {
                    AbsOrigin = stuckPos;
                }
            } else
            {
                if(AbsVelocity.Z >= -20)
                {
                    stuck = true;
                    stuckPos = AbsOrigin;

                }
            }
        }
    }


    public class DZPlayer
    {
        public enum DZItems
        {
            None = 0,
            ExoJump = 1,
            Parachute = 1 << 1,
            StartParachute = 1 << 2,
            Other = 1 << 3,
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
            UserData.Instance().GetUser((long)(player.SteamID - long.MaxValue),player.PlayerName);
            
        }

        public static DZPlayer? FindByPlayerController(CCSPlayerController player, DZPlayer[] controllers)
        {
            foreach (var controller in controllers)
            {
                if (player == controller.Player) return controller;
            }
            return null;
        }
    }
    public class DangerZone : BasePlugin
    {
        public override string ModuleName => "Danger Zone Plugin";

        public override string ModuleAuthor => "Siomek101";

        public override string ModuleVersion => "0.0.1";

        private HashSet<string> Resources = new HashSet<string>();

        private List<Bumpmine> bump_mines = new List<Bumpmine>();
        private List<WeaponCase> weapon_crates = new List<WeaponCase>();

        public static DangerZone Instance;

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

        public List<DZPlayer> players = new();

        const bool DEBUG = true;
        public float dangerZoneDist = 10000;
        public bool readyToSpawnBeams = true;
        public int ReadyPeople = 0;

        CCSGameRules? gameRules
        {
            get
            {
                return Utilities.FindAllEntitiesByDesignerName<CCSGameRulesProxy>("cs_gamerules").First().GameRules!;
            }
        }

        bool sv_only_knife = false;

        CCSGameRules GetGameRules() => gameRules;

        bool done = false;

        private float CalculateDistance(Vector point1, Vector point2)
        {
            float dx = point2.X - point1.X;
            float dy = point2.Y - point1.Y;
            float dz = point2.Z - point1.Z;

            return (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }
        private float CalculateDistanceNH(Vector point1, Vector point2)
        {
            float dx = point2.X - point1.X;
            float dy = point2.Y - point1.Y;

            return (float)Math.Sqrt(dx * dx + dy * dy );
        }
        public bool IsWarmup
        {
            get
            {
                return false; //GetGameRules() is not null && GetGameRules().WarmupPeriod;
            }
        }
        DateTime WarmupEnd = DateTime.MinValue;
        float WarmupStartTime = -1;
        public double WarmupTime
        {
            get
            {
                return ConVar.Find("mp_warmup_pausetimer")!.GetPrimitiveValue<int>() != 0 ? 0 : WarmupEnd.Subtract(DateTime.Now).TotalSeconds;
            }
        }
        bool casual_mode = false;

        public const string EXOJUMP_IMG = "data:image/webp;base64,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cC8xLjAvIiB4bWxuczp4bXBNTT0iaHR0cDovL25zLmFkb2JlLmNvbS94YXAvMS4wL21tLyIgeG1sbnM6c3RFdnQ9Imh0dHA6Ly9ucy5hZG9iZS5jb20veGFwLzEuMC9zVHlwZS9SZXNvdXJjZUV2ZW50IyIgeG1wOkNyZWF0b3JUb29sPSJBZG9iZSBQaG90b3Nob3AgMjIuMCAoV2luZG93cykiIHhtcDpDcmVhdGVEYXRlPSIyMDIyLTAyLTEyVDIxOjU5OjM5WiIgeG1wOk1vZGlmeURhdGU9IjIwMjItMDItMTJUMjE6NTk6NTRaIiB4bXA6TWV0YWRhdGFEYXRlPSIyMDIyLTAyLTEyVDIxOjU5OjU0WiIgZGM6Zm9ybWF0PSJpbWFnZS9wbmciIHBob3Rvc2hvcDpDb2xvck1vZGU9IjMiIHBob3Rvc2hvcDpJQ0NQcm9maWxlPSJzUkdCIElFQzYxOTY2LTIuMSIgeG1wTU06SW5zdGFuY2VJRD0ieG1wLmlpZDpkNjFkMjcxYy02NWFhLWYxNDItYThiNS0zMmU4MWFhNzUxYzYiIHhtcE1NOkRvY3VtZW50SUQ9ImFkb2JlOmRvY2lkOnBob3Rvc2hvcDo3Mzk2NzRkMS02MTRkLTEwNGEtODhkNy1jNDg3OTljZmQ5MDYiIHhtcE1NOk9yaWdpbmFsRG9jdW1lbnRJRD0ieG1wLmRpZDplMGZkODU2MS0wYWY3LWFmNDEtYjI0YS0yMjhhZTE5NmI1MTYiPiA8eG1wTU06SGlzdG9yeT4gPHJkZjpTZXE+IDxyZGY6bGkgc3RFdnQ6YWN0aW9uPSJjcmVhdGVkIiBzdEV2dDppbnN0YW5jZUlEPSJ4bXAuaWlkOmUwZmQ4NTYxLTBhZjctYWY0MS1iMjRhLTIyOGFlMTk2YjUxNiIgc3RFdnQ6d2hlbj0iMjAyMi0wMi0xMlQyMTo1OTozOVoiIHN0RXZ0OnNvZnR3YXJlQWdlbnQ9IkFkb2JlIFBob3Rvc2hvcCAyMi4wIChXaW5kb3dzKSIvPiA8cmRmOmxpIHN0RXZ0OmFjdGlvbj0iY29udmVydGVkIiBzdEV2dDpwYXJhbWV0ZXJzPSJmcm9tIGFwcGxpY2F0aW9uL3ZuZC5hZG9iZS5waG90b3Nob3AgdG8gaW1hZ2UvcG5nIi8+IDxyZGY6bGkgc3RFdnQ6YWN0aW9uPSJzYXZlZCIgc3RFdnQ6aW5zdGFuY2VJRD0ieG1wLmlpZDpkNjFkMjcxYy02NWFhLWYxNDItYThiNS0zMmU4MWFhNzUxYzYiIHN0RXZ0OndoZW49IjIwMjItMDItMTJUMjE6NTk6NTRaIiBzdEV2dDpzb2Z0d2FyZUFnZW50PSJBZG9iZSBQaG90b3Nob3AgMjIuMCAoV2luZG93cykiIHN0RXZ0OmNoYW5nZWQ9Ii8iLz4gPC9yZGY6U2VxPiA8L3htcE1NOkhpc3Rvcnk+IDwvcmRmOkRlc2NyaXB0aW9uPiA8L3JkZjpSREY+IDwveDp4bXBtZXRhPiA8P3hwYWNrZXQgZW5kPSJyIj8+";

        const double normal_exojump = 0.7;
        double exojump_abc = normal_exojump;

        byte[] hookSignature = { 0x4C, 0x89, 0x4C, 0x24, 0x20, 0x44, 0x89, 0x44, 0x24, 0x18, 0x89, 0x54, 0x24, 0x10, 0x55 };

        public override void Load(bool hotReload)
        {
            RegisterListener<Listeners.OnMapStart>((map_name) =>
            {
                FakeLoad(hotReload);
            });
        }

        public void FakeLoad(bool hotReload)
        {

            if (ConVar.Find("game_mode")!.GetPrimitiveValue<int>() != 0 || ConVar.Find("game_type")!.GetPrimitiveValue<int>() != 6) return;

            Instance = this;

            bool freeze = false;
            bump_mines.Clear();
            weapon_crates.Clear();



            AddCommand("only_knife", "", (a, b) =>
            {
                sv_only_knife = !sv_only_knife;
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

            AddResource("models/props_survival/parachute/chute.vmdl");
            AddResource("models/weapons/w_eq_bumpmine_dropped.vmdl");
            AddResource("models/props_junk/plasticcrate01a.vmdl");


           

            RegisterEventHandler<EventMapShutdown>((@event, info) =>
            {
                done = false;

                return HookResult.Continue;
            });

            
            
        }



        public void BeamSpawn()
        {
            if (beamTimer != null)
            {
                beamTimer.Kill();
            }

            readyToSpawnBeams = false;

            int beamStep = 30;
            int beamCount = 50;


            Vector[] sides = [new Vector(-0.5f, -0.5f, 0), new Vector(0f, -0.75f, 0), new Vector(0.5f, -0.5f, 0), new Vector(0.75f, 0, 0), new Vector(0.5f, 0.5f, 0), new Vector(0f, 0.75f, 0), new Vector(-0.5f, 0.5f, 0), new Vector(-0.75f, 0, 0)];
            CEnvBeam[][] beam = new CEnvBeam[beamCount][];

            for (int j = 0; j < beamCount; j++)
            {
                Vector pos = new Vector(0, 0, (j + 30) * beamStep);
                beam[j] = new CEnvBeam[sides.Length];
                for (int i = 0; i < sides.Length; i++)
                {
                    CEnvBeam? prop = Utilities.CreateEntityByName<CEnvBeam>("env_beam");
                    prop.Render = Color.Red;
                    prop.Width = 15;
                    float size = dangerZoneDist * 1.34f;
                    MoveLaser(prop, pos + sides[i == 0 ? sides.Length - 1 : i - 1] * size, pos + sides[i] * size);
                    prop.DispatchSpawn();
                    beam[j][i] = prop;
                }

            }
            beamTimer = AddTimer(0.02f, () => {

                for (int j = 0; j < beam.Length; j++)
                {
                    Vector pos = new Vector(0, 0, (j + 30) * beamStep);



                    for (int i = 0; i < sides.Length; i++)
                    {
                        CEnvBeam? prop = beam[j][i];//Utilities.CreateEntityByName<CEnvBeam>("env_beam");
                        if (prop != null && prop.IsValid) {
                            float size = dangerZoneDist * 1.34f;
                            MoveLaser(prop, pos + sides[i == 0 ? sides.Length - 1 : i - 1] * size, pos + sides[i] * size);
                        } 
                    }

                }

            },CounterStrikeSharp.API.Modules.Timers.TimerFlags.REPEAT | CounterStrikeSharp.API.Modules.Timers.TimerFlags.STOP_ON_MAPCHANGE);
        }
        public override void Unload(bool hotReload)
        {
            beamTimer?.Kill();
            moneyTimer?.Kill();
            UserData.Instance().Close();
            base.Unload(hotReload);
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

        // Thanks to @joakimo on discord
        [ConsoleCommand("tprandom")]
        public void TeleportRandomCommand(CCSPlayerController player, CommandInfo command)
        {
            if (!DEBUG) return;
            Vector position = GetRandomPosition();
            player.PlayerPawn.Value?.Teleport(position);
        }





        

    }
}
