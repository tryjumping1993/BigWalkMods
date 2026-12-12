using System;

namespace WinterWalk
{
    // Tangent-plane dynamics. All units SI, headings in radians, snow in mm.
    // Caller supplies the two components of gravity at the current contact patch.
    internal readonly struct RideProfile
    {
        internal readonly float Turn, Transfer, Grip, Friction, Brake, Recovery;
        RideProfile(float turn, float transfer, float grip, float friction, float brake, float recovery)
        { Turn = turn; Transfer = transfer; Grip = grip; Friction = friction; Brake = brake; Recovery = recovery; }
        internal static readonly RideProfile Skis = new(3.1f, .095f, 15f, .05f, .45f, .24f);
        internal static readonly RideProfile Board = new(2.45f, .17f, 13.2f, .055f, .49f, .38f);
    }

    internal struct RideModel
    {
        internal float Edge, Brake, Tuck, Recovery, Slip, Lateral;
        static float Saturate(float x) => Math.Clamp(x,0f,1f);
        static float Ease(float value, float goal, float dt, float tau) =>
            value + (goal-value)*(1f-MathF.Exp(-dt/tau));

        internal float Steer(RideProfile p, float error, float speed, float input, float dt)
        {
            Edge = Ease(Edge, Math.Clamp(error*2.8f,-1f,1f), dt, p.Transfer);
            Brake = Ease(Brake, Saturate((-input-.25f)/.75f), dt, p.Transfer);
            Tuck = Ease(Tuck, Saturate((input-.3f)/.7f)*Saturate((speed-4)/7)*(1-MathF.Abs(Edge)), dt, .28f);
            Recovery = MathF.Max(0, Recovery-dt/p.Recovery);
            float rate = p.Turn*(.32f+.68f*MathF.Abs(Edge))*(1-.3f*Recovery);
            return Math.Clamp(error,-rate*dt,rate*dt);
        }

        // Resolve lateral slip against a finite grip budget. Never rotate velocity for free.
        internal void Step(RideProfile p, ref float forward, ref float sideways, float gravityF, float gravityS,
            float cosSlope, float input, bool loose, float fresh, float dt)
        {
            forward += gravityF*dt;
            sideways += gravityS*dt;
            if (input>.3f && forward < 4) forward=MathF.Min(4, forward+3*dt);
            float load = MathF.Max(.4f,cosSlope);
            float powder = Saturate(fresh/100);
            float grip = p.Grip*load*(.76f+.24f*MathF.Abs(Edge))*(1-.36f*Recovery)*(1-.12f*powder);
            float held = Math.Clamp(sideways,-grip*dt,grip*dt);
            sideways -= held;
            Lateral = held/dt;
            float v = MathF.Sqrt(forward*forward+sideways*sideways);
            Slip = MathF.Abs(sideways)/MathF.Max(1,v);
            float mu = (loose ? .09f : p.Friction) + (.028f + (loose ? .1f : 0))*powder + p.Brake*Brake + .08f*Slip;
            float loss = (mu*9.81f*cosSlope + .004f*(1-.22f*Tuck)*v*v)*dt;
            float scale = Math.Clamp(v-loss,0,40)/MathF.Max(v,.000001f);
            forward *= scale;
            sideways *= scale;
        }

        internal float Land(float impact, float alignment)
        {
            float severity = Saturate((impact-5)/11 + (1-Saturate(alignment))*.65f);
            Recovery = severity;
            return .995f-.29f*severity;
        }
    }
}
