using UnityEngine;

namespace PeNaAreia.Core
{
    /// <summary>
    /// Assistência de toque: prevê onde a bola vai estar na altura certa do toque,
    /// para o atleta ir sozinho até lá depois que o jogador aperta o botão.
    /// </summary>
    public static class TouchAssist
    {
        /// <summary>
        /// Primeiro ponto em que a bola, descendo, cruza a altura contactY (m).
        /// Devolve falso se a bola nunca chega nessa altura descendo (bola baixa demais).
        /// </summary>
        public static bool PredictIntercept(BallState s, in BallParams p, float contactY, out Vector3 point, out float time, float maxTime = 4f)
        {
            bool wasAbove = s.position.y > contactY;
            int steps = Mathf.CeilToInt(maxTime / BallSim.FixedStep);

            for (int i = 1; i <= steps; i++)
            {
                Vector3 prev = s.position;
                BallEvent ev = BallSim.Step(ref s, BallSim.FixedStep, p);

                if (wasAbove && s.velocity.y < 0f && s.position.y <= contactY)
                {
                    float span = Mathf.Max(1e-5f, prev.y - s.position.y);
                    float k = Mathf.Clamp01((prev.y - contactY) / span);
                    point = Vector3.Lerp(prev, s.position, k);
                    time = (i - 1 + k) * BallSim.FixedStep;
                    return true;
                }

                if (s.position.y > contactY) wasAbove = true;
                if ((ev & BallEvent.HitGround) != 0) break;
            }

            point = s.position;
            time = maxTime;
            return false;
        }

        /// <summary>Altura da bola (acima dos pés) em que o atleta encontra a bola no ataque: pulo + altura ideal do ataque.</summary>
        public static float AttackContactHeight(float jumpSpeed, float gravity) =>
            JumpApexHeight(jumpSpeed, gravity) + TouchProfiles.Get(TouchKind.Ataque).idealHeight;

        public static float JumpApexHeight(float jumpSpeed, float gravity) =>
            jumpSpeed * jumpSpeed / (2f * Mathf.Max(0.01f, gravity));

        public static float JumpTimeToApex(float jumpSpeed, float gravity) =>
            jumpSpeed / Mathf.Max(0.01f, gravity);

        /// <summary>Puxa um ponto para dentro do lado do atleta (não deixa ir para o outro lado da rede).</summary>
        public static Vector3 ClampToOwnSide(Vector3 point, int side)
        {
            point.x = side * Mathf.Clamp(Mathf.Abs(point.x) * (Court.SideOf(point.x) == side ? 1f : 0f), 0.4f, Court.HalfLength + 1.5f);
            point.z = Mathf.Clamp(point.z, -Court.HalfWidth - 1.5f, Court.HalfWidth + 1.5f);
            return point;
        }
    }
}
