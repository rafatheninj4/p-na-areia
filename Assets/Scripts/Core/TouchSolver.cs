using UnityEngine;

namespace PeNaAreia.Core
{
    /// <summary>
    /// Calcula a velocidade de saída da bola para que ela chegue num ponto-alvo
    /// passando por uma altura máxima (ápice) escolhida.
    /// </summary>
    public static class TouchSolver
    {
        /// <summary>Solução sem ar (parábola pura). Serve de chute inicial.</summary>
        public static Vector3 BallisticVelocity(Vector3 from, Vector3 to, float apexY, float gravity)
        {
            apexY = Mathf.Max(apexY, Mathf.Max(from.y, to.y) + 0.05f);
            float up = Mathf.Sqrt(2f * gravity * (apexY - from.y));
            float timeUp = up / gravity;
            float timeDown = Mathf.Sqrt(2f * (apexY - to.y) / gravity);

            Vector3 flat = to - from;
            flat.y = 0f;
            Vector3 v = flat / (timeUp + timeDown);
            v.y = up;
            return v;
        }

        /// <summary>
        /// Solução com arrasto e spin: simula, mede o erro de chegada e corrige a mira
        /// algumas vezes (método do "tiro").
        /// </summary>
        public static Vector3 Solve(Vector3 from, Vector3 to, float apexY, Vector3 spin, in BallParams p, int iterations = 8)
        {
            Vector3 aim = to;
            Vector3 v = BallisticVelocity(from, aim, apexY, p.gravity);

            for (int i = 0; i < iterations; i++)
            {
                if (!SimulateArrival(from, v, spin, to.y, p, out Vector3 arrival)) break;

                Vector3 error = to - arrival;
                error.y = 0f;
                if (error.sqrMagnitude < 0.0025f) break; // 5 cm

                aim += error;
                v = BallisticVelocity(from, aim, apexY, p.gravity);
            }

            return v;
        }

        /// <summary>Velocidade para chegar no alvo em um tempo fixo (sem ar).</summary>
        public static Vector3 TimedVelocity(Vector3 from, Vector3 to, float time, float gravity)
        {
            Vector3 v = (to - from) / time;
            v.y += 0.5f * gravity * time;
            return v;
        }

        /// <summary>Como Solve, mas escolhendo o tempo de voo em vez do ápice. Usado no ataque.</summary>
        public static Vector3 SolveByTime(Vector3 from, Vector3 to, float time, Vector3 spin, in BallParams p, int iterations = 8)
        {
            Vector3 aim = to;
            Vector3 v = TimedVelocity(from, aim, time, p.gravity);

            for (int i = 0; i < iterations; i++)
            {
                if (!SimulateArrival(from, v, spin, to.y, p, out Vector3 arrival)) break;

                Vector3 error = to - arrival;
                error.y = 0f;
                if (error.sqrMagnitude < 0.0025f) break;

                aim += error;
                v = TimedVelocity(from, aim, time, p.gravity);
            }

            return v;
        }

        /// <summary>
        /// Ataque: tenta a bola mais rápida possível (até "speed" m/s) que ainda passe
        /// por cima da rede com folga. Contato alto = pancada; contato baixo = bola mais lenta.
        /// </summary>
        public static Vector3 SolveAttack(Vector3 from, Vector3 to, float speed, Vector3 spin, in BallParams p, float netMargin = 0.1f)
        {
            float time = Vector3.Distance(from, to) / Mathf.Max(1f, speed);
            Vector3 v = SolveByTime(from, to, time, spin, p);

            for (; time <= 1.6f; time += 0.04f)
            {
                v = SolveByTime(from, to, time, spin, p);
                if (HeightAtNet(from, v, spin, p, out float y) && y >= Court.NetHeight + p.radius + netMargin)
                    return v;
            }

            return v;
        }

        /// <summary>Altura da bola quando ela cruza o plano da rede (x = 0).</summary>
        public static bool HeightAtNet(Vector3 from, Vector3 velocity, Vector3 spin, in BallParams p, out float height)
        {
            var s = new BallState(from, velocity, spin);
            int steps = Mathf.CeilToInt(4f / BallSim.FixedStep);
            for (int i = 0; i < steps; i++)
            {
                Vector3 prev = s.position;
                BallSim.Step(ref s, BallSim.FixedStep, p, collideNet: false);
                if ((prev.x < 0f) != (s.position.x < 0f))
                {
                    height = s.position.y;
                    return true;
                }
                if (s.position.y <= p.radius) break;
            }

            height = 0f;
            return false;
        }

        /// <summary>Onde a bola cruza a altura targetY descendo (sem colisão com a rede).</summary>
        public static bool SimulateArrival(Vector3 from, Vector3 velocity, Vector3 spin, float targetY, in BallParams p, out Vector3 arrival)
        {
            var s = new BallState(from, velocity, spin);
            bool rising = velocity.y > 0f;
            int steps = Mathf.CeilToInt(10f / BallSim.FixedStep);

            for (int i = 0; i < steps; i++)
            {
                Vector3 prev = s.position;
                BallSim.Step(ref s, BallSim.FixedStep, p, collideNet: false);
                if (s.velocity.y < 0f) rising = false;

                if (!rising && s.position.y <= targetY)
                {
                    float span = Mathf.Max(1e-5f, prev.y - s.position.y);
                    float k = Mathf.Clamp01((prev.y - targetY) / span);
                    arrival = Vector3.Lerp(prev, s.position, k);
                    return true;
                }
            }

            arrival = s.position;
            return false;
        }
    }
}
