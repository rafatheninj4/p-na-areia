using System;
using UnityEngine;

namespace PeNaAreia.Core
{
    [Serializable]
    public struct BallParams
    {
        [Tooltip("Gravidade (m/s²)")] public float gravity;
        [Tooltip("Arrasto do ar: aceleração = -drag * |v| * v")] public float drag;
        [Tooltip("Efeito Magnus: aceleração = magnus * (spin × v)")] public float magnus;
        [Tooltip("Quanto do spin se perde por segundo")] public float spinDecay;
        [Tooltip("Raio da bola (m)")] public float radius;
        [Tooltip("Quanto a bola quica na areia (0 a 1)")] public float restitution;
        [Tooltip("Velocidade horizontal que sobra após quicar na areia")] public float groundFriction;
        [Tooltip("Quanto a bola volta ao bater na rede")] public float netRestitution;

        public static BallParams Default => new BallParams
        {
            gravity = 9.81f,
            drag = 0.013f,
            magnus = 0.006f,
            spinDecay = 0.15f,
            radius = 0.11f,
            restitution = 0.35f,
            groundFriction = 0.55f,
            netRestitution = 0.25f,
        };
    }

    public struct BallState
    {
        public Vector3 position;
        public Vector3 velocity;
        /// <summary>Velocidade angular em rad/s (eixo = direção do giro).</summary>
        public Vector3 spin;

        public BallState(Vector3 position, Vector3 velocity, Vector3 spin)
        {
            this.position = position;
            this.velocity = velocity;
            this.spin = spin;
        }
    }

    [Flags]
    public enum BallEvent
    {
        None = 0,
        HitGround = 1,
        HitNet = 2,
        CrossedNet = 4,
    }

    /// <summary>
    /// Física da bola feita à mão, com passo fixo. Não usa o Rigidbody da Unity
    /// de propósito: assim a trajetória é igual em todas as máquinas, o que
    /// vamos precisar quando o jogo for online.
    /// </summary>
    public static class BallSim
    {
        /// <summary>Passo de simulação (s). O BallBody subdivide o FixedUpdate neste passo.</summary>
        public const float FixedStep = 0.01f;

        public static Vector3 Acceleration(in BallState s, in BallParams p)
        {
            Vector3 v = s.velocity;
            float speed = v.magnitude;
            return new Vector3(0f, -p.gravity, 0f)
                   - p.drag * speed * v
                   + p.magnus * Vector3.Cross(s.spin, v);
        }

        public static BallEvent Step(ref BallState s, float dt, in BallParams p, bool collideNet = true)
        {
            BallEvent ev = BallEvent.None;
            Vector3 prev = s.position;

            // Euler semi-implícito: estável e barato.
            s.velocity += Acceleration(s, p) * dt;
            s.position += s.velocity * dt;
            s.spin *= Mathf.Max(0f, 1f - p.spinDecay * dt);

            bool crossed = (prev.x < 0f) != (s.position.x < 0f);
            if (collideNet && crossed)
            {
                bool underNetTop = s.position.y < Court.NetHeight + p.radius;
                bool withinNetWidth = Mathf.Abs(s.position.z) <= Court.HalfWidth + Court.NetOverhang;
                if (underNetTop && withinNetWidth)
                {
                    float side = prev.x < 0f ? -1f : 1f;
                    s.position.x = side * p.radius;
                    s.velocity.x = -s.velocity.x * p.netRestitution;
                    s.velocity.z *= 0.5f;
                    s.spin = Vector3.zero;
                    ev |= BallEvent.HitNet;
                }
                else
                {
                    ev |= BallEvent.CrossedNet;
                }
            }

            if (s.position.y < p.radius && s.velocity.y < 0f)
            {
                s.position.y = p.radius;
                s.velocity.y = -s.velocity.y * p.restitution;
                s.velocity.x *= p.groundFriction;
                s.velocity.z *= p.groundFriction;
                s.spin *= 0.3f;
                if (s.velocity.y < 0.4f) s.velocity.y = 0f; // a areia "segura" a bola
                ev |= BallEvent.HitGround;
            }

            return ev;
        }

        /// <summary>Simula a partir de um estado e devolve onde a bola toca a areia pela primeira vez.</summary>
        public static bool PredictLanding(BallState s, in BallParams p, out Vector3 landing, float maxTime = 8f)
        {
            int steps = Mathf.CeilToInt(maxTime / FixedStep);
            for (int i = 0; i < steps; i++)
            {
                if ((Step(ref s, FixedStep, p) & BallEvent.HitGround) != 0)
                {
                    landing = s.position;
                    return true;
                }
            }

            landing = s.position;
            return false;
        }
    }
}
