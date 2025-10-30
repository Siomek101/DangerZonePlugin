using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Entities.Constants;
using CounterStrikeSharp.API.Modules.Memory;
using CounterStrikeSharp.API.Modules.Utils;


namespace DangerZonePlugin
{
    public static class Util
    {
        /// <summary>
        /// Map names and their respective corners in the format { minX, minY, maxX, maxY }.
        /// </summary>
        public static readonly Dictionary<string, int[]> Positions = new()
        {
            { "dz_blacksite", new int[] { -6554, -6586, 4901, 6386 } },
            { "dz_sirocco", new int[] { -5676, -6363, 4857, 6292 } },
            { "de_vertigo", new int[] { -1834, -2525, 1347, 720 } },
            { "de_mirage", new int[] { -1834, -2525, 1347, 720 } }
        };
        /// <summary>
        /// All weapons in CS2
        /// </summary>
        public static readonly Dictionary<string, ushort> weaponsList = new()
        {
            { "weapon_m4a1", (ushort)ItemDefinition.M4A4 },
            { "weapon_m4a1_silencer", (ushort)ItemDefinition.M4A1_S },
            { "weapon_famas", (ushort)ItemDefinition.FAMAS },
            { "weapon_aug", (ushort)ItemDefinition.AUG },
            { "weapon_ak47", (ushort)ItemDefinition.AK_47 },
            { "weapon_galilar", (ushort)ItemDefinition.GALIL_AR },
            { "weapon_sg556", (ushort)ItemDefinition.SG_553 },
            { "weapon_scar20", (ushort)ItemDefinition.SCAR_20 },
            { "weapon_awp", (ushort)ItemDefinition.AWP },
            { "weapon_ssg08", (ushort)ItemDefinition.SSG_08 },
            { "weapon_g3sg1", (ushort)ItemDefinition.G3SG1 },
            { "weapon_mp9", (ushort)ItemDefinition.MP9 },
            { "weapon_mp7", (ushort)ItemDefinition.MP7 },
            { "weapon_mp5sd", (ushort)ItemDefinition.MP5_SD },
            { "weapon_ump45", (ushort)ItemDefinition.UMP_45 },
            { "weapon_p90", (ushort)ItemDefinition.P90 },
            { "weapon_bizon", (ushort)ItemDefinition.PP_BIZON },
            { "weapon_mac10", (ushort)ItemDefinition.MAC_10 },
            { "weapon_usp_silencer", (ushort)ItemDefinition.USP_S },
            { "weapon_hkp2000", (ushort)ItemDefinition.P2000 },
            { "weapon_glock", (ushort)ItemDefinition.GLOCK_18 },
            { "weapon_elite", (ushort)ItemDefinition.DUAL_BERETTAS },
            { "weapon_p250", (ushort)ItemDefinition.P250 },
            { "weapon_fiveseven", (ushort)ItemDefinition.FIVE_SEVEN },
            { "weapon_cz75a", (ushort)ItemDefinition.CZ75_AUTO },
            { "weapon_tec9", (ushort)ItemDefinition.TEC_9 },
            { "weapon_revolver", (ushort)ItemDefinition.R8_REVOLVER },
            { "weapon_deagle", (ushort)ItemDefinition.DESERT_EAGLE },
            { "weapon_nova", (ushort)ItemDefinition.NOVA },
            { "weapon_xm1014", (ushort)ItemDefinition.XM1014 },
            { "weapon_mag7", (ushort)ItemDefinition.MAG_7 },
            { "weapon_sawedoff", (ushort)ItemDefinition.SAWED_OFF },
            { "weapon_m249", (ushort)ItemDefinition.M249 },
            { "weapon_negev", (ushort)ItemDefinition.NEGEV },
            { "weapon_taser", (ushort)ItemDefinition.ZEUS_X27 },
            { "weapon_hegrenade", (ushort)ItemDefinition.HIGH_EXPLOSIVE_GRENADE },
            { "weapon_molotov", (ushort)ItemDefinition.MOLOTOV },
            { "weapon_incgrenade", (ushort)ItemDefinition.INCENDIARY_GRENADE },
            { "weapon_smokegrenade", (ushort)ItemDefinition.SMOKE_GRENADE },
            { "weapon_flashbang", (ushort)ItemDefinition.FLASHBANG },
            { "weapon_decoy", (ushort)ItemDefinition.DECOY_GRENADE }
        };

        /// <summary>
        /// Calculates the distance between two points in 3D space.
        /// </summary>
        /// <param name="point1">Point A</param>
        /// <param name="point2">Point B</param>
        /// <returns>The distance in units</returns>
        public static float CalculateDistance(Vector point1, Vector point2)
        {
            float dx = point2.X - point1.X;
            float dy = point2.Y - point1.Y;
            float dz = point2.Z - point1.Z;

            return (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }
        /// <summary>
        /// Sets the scale of a dynamic prop.
        /// </summary>
        /// <remarks>
        /// TODO: Fix this, it doesn't work properly after the update.
        /// </remarks>
        /// <param name="prop">Prop</param>
        /// <param name="scale">Scale</param>
        public static void SetScale(CDynamicProp prop, float scale)
        {
            var bodyComponent = prop.CBodyComponent;
            if (bodyComponent is not { SceneNode: not null }) return;

            if (scale != 0.0f)
                bodyComponent.SceneNode.Scale = scale;
        }
        /// <summary>
        /// Calculates the distance between two points in 2D space (ignoring Z coordinate/height).
        /// </summary>
        /// <param name="point1">Point A</param>
        /// <param name="point2">Point B</param>
        /// <returns>Distance in units</returns>
        public static float CalculateDistanceNH(Vector point1, Vector point2)
        {
            float dx = point2.X - point1.X;
            float dy = point2.Y - point1.Y;

            return (float)Math.Sqrt(dx * dx + dy * dy);
        }


        /// <summary>
        /// Generates a random position within the map boundaries.
        /// </summary>
        /// <returns>A random position, with the Z coordinate of 2400</returns>
        public static Vector GetRandomPosition()
        {
            int[] mapPositions = Positions.GetValueOrDefault(Server.MapName, [-1834, -2525, 1347, 720]); // default to mirage positions if not found

            // Get the corners of the map
            int minX = mapPositions[0];
            int minY = mapPositions[1];
            int maxX = mapPositions[2];
            int maxY = mapPositions[3];
            int Z = 2400;

            // Generate a random position within the map boundaries and return it
            return new Vector(Random.Shared.Next(minX, maxX), Random.Shared.Next(minY, maxY), Z);
        }

        /// <summary>
        /// Spawns a weapon entity at the specified location.
        /// </summary>
        /// <param name="weaponName">Weapon name. Ex. "weapon_awp"</param>
        /// <param name="location">Location Vector</param>
        /// <returns>The spawned entity</returns>
        public static CBaseEntity? SpawnWeapon(string weaponName, Vector location)
        {
            try
            {
                if (!weaponsList.TryGetValue(weaponName, out ushort itemDefIndex))
                {
                    Console.WriteLine($"Unknown weapon: {weaponName}");
                    return null;
                }


                var entity = Utilities.CreateEntityByName<CCSWeaponBaseGun>(weaponName);
                if (entity == null) return null;
                entity.CBodyComponent!.SceneNode!.Owner!.Entity!.Flags &= unchecked((uint)~(1 << 2));

                var fBefore = entity.Entity!.Flags + 0;
                entity.Entity!.Flags = 2;
                entity.AcceptInput("ChangeSubclass", null, null, itemDefIndex.ToString());
                entity.Entity!.Flags = fBefore;

                if (entity.AttributeManager?.Item != null)
                {
                    entity.AttributeManager.Item.Initialized = true;
                    entity.AttributeManager.Item.ItemDefinitionIndex = itemDefIndex;
                }

                

                entity.Teleport(location, null, null);
                entity.DispatchSpawn();

                return entity;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to spawn weapon {weaponName}: {ex.Message}");
                return null;
            }
        }

        // https://github.com/grrhn/ThirdPerson-WIP/blob/b911e1466ac372ddab2c43b940f8c22be9032756/ThirdPerson/EntityUtilities.cs#L123
        /// <summary>
        /// Calculates the position in front based on a position, angle, and offsets.
        /// </summary>
        /// <param name="pos">Position</param>
        /// <param name="angle">Angle</param>
        /// <param name="offSetXY">Offset in the XY axis</param>
        /// <param name="offSetZ">Offset in the Z axis</param>
        /// <param name="swap">Whether to swap X and Y</param>
        /// <param name="flip">Whether to inverse X and Y</param>
        /// <returns>The calculated Vector</returns>
        public static Vector CalculatePositionInFront(Vector pos, QAngle angle, float offSetXY, float offSetZ = 0, bool swap = false, bool flip = false)
        {
            // Extract yaw angle from player's rotation QAngle
            float yawAngle = angle.Y;

            // Convert yaw angle from degrees to radians
            float yawAngleRadians = (float)(yawAngle * Math.PI / 180.0);

            // Calculate offsets in x and y directions
            float offsetX = offSetXY * (float)Math.Cos(yawAngleRadians);
            float offsetY = offSetXY * (float)Math.Sin(yawAngleRadians);

            if(flip)
            {
                offsetX = -offsetX;
                offsetY = -offsetY;
            }

            // Calculate position in front of the player
            var positionInFront = new Vector
            {
                X = pos.X + (!swap ? offsetX : offsetY),
                Y = pos.Y + (!swap ? offsetY : offsetX),
                Z = pos.Z + offSetZ
            };

            return positionInFront;
        }
    }
}
