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
                return RealEntity!.AbsOrigin!;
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
                return RealEntity!.AbsRotation!;
            }
            set
            {
                if (!IsValid) return;
                Teleport(angles: value);
            }
        }

        Vector FakeVelocity = new Vector(0, 0, 0);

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
            RealEntity!.Teleport(position, angles, velocity);
        }

        public void Remove()
        {
            RealEntity!.Remove();

            Removed = true;
        }

        int blindticks = 10;

        public bool TickEnabled = false;
        public virtual void OnTick()
        {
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
    public class Bumpmine : FakeEnt
    {
        bool stuck = false;
        Vector stuckPos = Vector.Zero;
        QAngle stuckRot = QAngle.Zero;
        float lastVel = 0;

        public bool IsActive = false;

        public Bumpmine(CPhysicsPropMultiplayer prop)
        {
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
                if (AbsRotation.X != stuckRot.X || AbsRotation.Y != stuckRot.Y || AbsRotation.Z != stuckRot.Z)
                {
                    AbsRotation = new QAngle(stuckRot.X, stuckRot.Y, stuckRot.Z);
                }
            }
            else
            {
                if (AbsVelocity.Z <= 0.1 && AbsOrigin.Z - lastVel > 0)
                {
                    stuckPos = new Vector(AbsOrigin.X, AbsOrigin.Y, AbsOrigin.Z);
                    stuckRot = new QAngle(AbsRotation.X, AbsRotation.Y, AbsRotation.Z);
                    stuck = true;
                    DangerZone.Instance!.AddTimer(0.1f, () =>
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
        QAngle stuckRot = QAngle.Zero;

        DateTime cr = DateTime.Now.AddSeconds(10);

        public bool Special = false;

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
                if (AbsOrigin.X != stuckPos.X || AbsOrigin.Y != stuckPos.Y || AbsOrigin.Z != stuckPos.Z)
                {
                    AbsOrigin = new Vector(stuckPos.X, stuckPos.Y, stuckPos.Z);
                }
                if (AbsRotation.X != stuckRot.X || AbsRotation.Y != stuckRot.Y || AbsRotation.Z != stuckRot.Z)
                {
                    AbsRotation = new QAngle(stuckRot.X, stuckRot.Y, stuckRot.Z);
                }
            }
            else
            {
                if(cr.Subtract(DateTime.Now).TotalSeconds <= 0)
                {
                    stuck = true;
                    stuckPos = new Vector(AbsOrigin.X, AbsOrigin.Y, AbsOrigin.Z);
                    stuckRot = new QAngle(AbsRotation.X, AbsRotation.Y, AbsRotation.Z);
                }
            }
        }
    }
}
