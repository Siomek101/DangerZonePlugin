using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Utils;

namespace DangerZonePlugin
{
    /// <summary>
    /// A fake entity. Wrapper for a real entity, which allows for custom behavior and ticking.
    /// </summary>
    public abstract class FakeEnt
    {
        /// <summary>
        /// The real entity that this fake entity wraps.
        /// </summary>
        public CPhysicsPropMultiplayer? RealEntity;


        bool Removed = false;
        /// <summary>
        /// A check to see if the entity is still valid.
        /// </summary>
        /// <returns>
        /// True if the entity is valid (not removed and the real entity is valid), false otherwise.
        /// </returns>
        public bool IsValid { get { return !Removed && RealEntity != null && RealEntity.IsValid; } }

        /// <summary>
        /// Gets or sets the position of the entity.
        /// </summary>
        public Vector AbsOrigin
        {
            get
            {
                if (!IsValid) return Vector.Zero;
                return RealEntity!.AbsOrigin!;
            }
            set
            {
                if (!IsValid) return;
                Teleport(value);
            }
        }
        /// <summary>
        /// Gets or sets the rotation of the entity.
        /// </summary>
        public QAngle AbsRotation
        {
            get
            {
                if (!IsValid) return QAngle.Zero;
                return RealEntity!.AbsRotation!;
            }
            set
            {
                if (!IsValid) return;
                Teleport(angles: value);
            }
        }
        
        Vector FakeVelocity = new Vector(0, 0, 0);

        /// <summary>
        /// Gets or sets the fake velocity of the entity.
        /// </summary>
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

        /// <summary>
        /// Wrapper for the teleport function of the real entity.
        /// </summary>
        /// <param name="position">AbsOrigin</param>
        /// <param name="angles">AbsRotation</param>
        /// <param name="velocity">AbsVelocity</param>
        public void Teleport(Vector? position = null, QAngle? angles = null, Vector? velocity = null)
        {
            RealEntity!.Teleport(position, angles, velocity);
        }

        /// <summary>
        /// Removes the entity from the game. (not from the array!!! )
        /// </summary>
        public void Remove()
        {
            RealEntity!.Remove();

            Removed = true;
        }

        int blindticks = 3;

        public bool TickEnabled = false;

        /// <summary>
        /// Tick function that is called every tick if TickEnabled is true.
        /// </summary>
        /// <remarks>
        /// Can be overridden to implement custom behavior.
        /// </remarks>
        public virtual void OnTick()
        {
            // dont do anything for blindticks ticks
            if (blindticks > 0)
            {
                blindticks--;
                return;
            }

            AbsOrigin += AbsVelocity / 200;
            AbsVelocity /= 1.80f;
            AbsVelocity.Z /= 1.50f;
        }



    }

    /// <summary>
    /// Bumpmine wrapper for the prop.
    /// </summary>
    public class Bumpmine : FakeEnt
    {
        bool stuck = false; // Whether the bumpmine is stuck to the ground
        Vector stuckPos = Vector.Zero; // Position where the bumpmine got stuck
        QAngle stuckRot = QAngle.Zero; // Rotation where the bumpmine got stuck
        float lastVel = 0; // Used to check if the bumpmine stopped falling, then it gets stuck

        public bool IsActive = false; // Whether the bumpmine is active and player can interact with it

        public Bumpmine(CPhysicsPropMultiplayer prop)
        {
            RealEntity = prop; // Set the real entity to the prop
            TickEnabled = true; // Enable ticking for this entity
            lastVel = AbsOrigin.Z; // Initialize lastVel to the current Z position
        }

        /// <summary>
        /// Bumpmine tick function that checks if the bumpmine is stuck or not and if yes, keeps it in the same position and rotation.
        /// </summary>
        public override void OnTick()
        {
            base.OnTick();

            // If the bumpmine is stuck, keep it in the same position and rotation, else check if it should get stuck
            if (stuck)
            {
                if (AbsOrigin.X != stuckPos.X || AbsOrigin.Y != stuckPos.Y || AbsOrigin.Z != stuckPos.Z)
                {
                    AbsOrigin = new Vector(stuckPos.X, stuckPos.Y, stuckPos.Z); // Keep the bumpmine in the stuck position
                }
                if (AbsRotation.X != stuckRot.X || AbsRotation.Y != stuckRot.Y || AbsRotation.Z != stuckRot.Z)
                {
                    AbsRotation = new QAngle(stuckRot.X, stuckRot.Y, stuckRot.Z); // Keep the bumpmine in the stuck rotation
                }
                // Turn off the velocity to prevent it from glitching
                AbsVelocity = Vector.Zero;
            }
            else
            {
                // Check if the bumpmine is not moving up or down significantly
                if (AbsVelocity.Z <= 0.1 && AbsOrigin.Z - lastVel > 0) 
                {
                    // Set the position and rotation where the bumpmine got stuck
                    stuckPos = new Vector(AbsOrigin.X, AbsOrigin.Y, AbsOrigin.Z);
                    stuckRot = new QAngle(AbsRotation.X, AbsRotation.Y, AbsRotation.Z);
                    stuck = true;
                    DangerZone.Instance?.AddTimer(0.1f, () =>
                    {
                        IsActive = true; // Set the bumpmine as active after getting stuck
                    });
                }
                lastVel = AbsOrigin.Z;
            }
        }
    }

    /// <summary>
    /// Weapon case wrapper for the prop.
    /// </summary>
    public class WeaponCase : FakeEnt
    {
        bool stuck = false; // Whether the weapon case is stuck to the ground after 10 seconds
        Vector stuckPos = Vector.Zero; // Position where the weapon case got stuck
        QAngle stuckRot = QAngle.Zero; // Rotation where the weapon case got stuck

        DateTime cr = DateTime.Now.AddSeconds(10); // Countdown for 10 seconds to check if the weapon case should get stuck

        public bool Special = false; // Whether the weapon case is for pistols or better weapons

        public WeaponCase(CPhysicsPropMultiplayer prop)
        {
            RealEntity = prop; // Set the real entity to the prop
            TickEnabled = true; // Enable ticking for this entity
        }

        public override void OnTick()
        {
            base.OnTick();

            // If the weapon case is stuck, keep it in the same position and rotation, else check if it should get stuck
            if (stuck)
            {
                if (AbsOrigin.X != stuckPos.X || AbsOrigin.Y != stuckPos.Y || AbsOrigin.Z != stuckPos.Z)
                {
                    AbsOrigin = new Vector(stuckPos.X, stuckPos.Y, stuckPos.Z); // Keep the weapon case in the stuck position
                }
                if (AbsRotation.X != stuckRot.X || AbsRotation.Y != stuckRot.Y || AbsRotation.Z != stuckRot.Z)
                {
                    AbsRotation = new QAngle(stuckRot.X, stuckRot.Y, stuckRot.Z); // Keep the weapon case in the stuck rotation
                }
                AbsVelocity = Vector.Zero; // Turn off the velocity to prevent it from glitching
            }
            else
            {
                // When the timer runs out, set the weapon case as stuck
                if (cr.Subtract(DateTime.Now).TotalSeconds <= 0) 
                {
                    // Set the position and rotation where the weapon case got stuck and set the stuck flag
                    stuck = true; 
                    stuckPos = new Vector(AbsOrigin.X, AbsOrigin.Y, AbsOrigin.Z);
                    stuckRot = new QAngle(AbsRotation.X, AbsRotation.Y, AbsRotation.Z);
                }
            }
        }
    }
}
