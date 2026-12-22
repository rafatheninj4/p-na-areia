using UnityEngine;

namespace PeNaAreia.Visual
{
    /// <summary>Golpes do futevôlei que o corpo sabe fazer.</summary>
    public enum Gesto { Nenhum, Pe, Coxa, Peito, Cabeca, Levantamento, Ataque, Saque }

    /// <summary>
    /// Pose de um instante de um golpe. Direções no espaço do atleta (x = lado da perna que bate, y = cima, z = frente);
    /// ângulos em graus; quadril em metros (negativo = agacha).
    /// </summary>
    public struct PoseGesto
    {
        public Vector3 coxa, canela;            // perna que bate
        public Vector3 coxaApoio, canelaApoio;  // a outra (só no ar; no chão ela fica plantada)
        public Vector3 braco, antebraco;        // braço do lado da perna que bate
        public Vector3 bracoO, antebracoO;      // braço oposto
        public float inclina, giro, lateral, cabeca, quadril, ponta;

        public static PoseGesto Lerp(in PoseGesto a, in PoseGesto b, float k) => new PoseGesto
        {
            coxa = Vector3.Slerp(a.coxa, b.coxa, k), canela = Vector3.Slerp(a.canela, b.canela, k),
            coxaApoio = Vector3.Slerp(a.coxaApoio, b.coxaApoio, k), canelaApoio = Vector3.Slerp(a.canelaApoio, b.canelaApoio, k),
            braco = Vector3.Slerp(a.braco, b.braco, k), antebraco = Vector3.Slerp(a.antebraco, b.antebraco, k),
            bracoO = Vector3.Slerp(a.bracoO, b.bracoO, k), antebracoO = Vector3.Slerp(a.antebracoO, b.antebracoO, k),
            inclina = Mathf.Lerp(a.inclina, b.inclina, k), giro = Mathf.Lerp(a.giro, b.giro, k), lateral = Mathf.Lerp(a.lateral, b.lateral, k),
            cabeca = Mathf.Lerp(a.cabeca, b.cabeca, k), quadril = Mathf.Lerp(a.quadril, b.quadril, k), ponta = Mathf.Lerp(a.ponta, b.ponta, k),
        };
    }

    /// <summary>
    /// Linha do tempo de cada golpe, em segundos em relação ao contato com a bola (0): preparo antes, continuação depois.
    /// Sem MonoBehaviour e sem estado, para dar para testar.
    /// </summary>
    public static class GestosFutevolei
    {
        /// <summary>Quanto antes do contato o corpo começa a se preparar (s).</summary>
        public const float Preparo = 0.36f;
        /// <summary>Quanto depois do contato o golpe ainda aparece (s).</summary>
        public const float Continuacao = 0.55f;

        struct Quadro { public float t; public PoseGesto pose; }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z).normalized;

        static Quadro Q(float t, Vector3 coxa, Vector3 canela, Vector3 braco, Vector3 ante, Vector3 bracoO, Vector3 anteO,
            float inclina, float giro, float lateral, float cabeca, float quadril, float ponta = 0f, Vector3 coxaApoio = default, Vector3 canelaApoio = default) => new Quadro
        {
            t = t,
            pose = new PoseGesto
            {
                coxa = coxa, canela = canela, braco = braco, antebraco = ante, bracoO = bracoO, antebracoO = anteO,
                inclina = inclina, giro = giro, lateral = lateral, cabeca = cabeca, quadril = quadril, ponta = ponta,
                coxaApoio = coxaApoio == default ? V(-0.06f, -1f, 0.12f) : coxaApoio, canelaApoio = canelaApoio == default ? V(0f, -1f, -0.16f) : canelaApoio,
            },
        };

        // Domínio de pé: chapa para cima, a perna sobe para receber e cede junto com a bola.
        static readonly Quadro[] Pe =
        {
            Q(-0.34f, V(0.10f, -1f, -0.12f), V(0f, -1f, -0.45f), V(0.55f, -0.8f, -0.15f), V(0.35f, -0.5f, 0.6f), V(-0.55f, -0.75f, 0.35f), V(-0.2f, -0.2f, 0.9f), 9f, 0f, 0f, 14f, -0.07f, 10f),
            Q(0.00f, V(0.14f, -0.62f, 0.78f), V(0.05f, -0.62f, 0.72f), V(0.85f, -0.45f, -0.25f), V(0.6f, -0.1f, 0.5f), V(-0.8f, -0.35f, 0.4f), V(-0.4f, 0.1f, 0.8f), -4f, -8f, -5f, 18f, -0.06f, -12f),
            Q(0.16f, V(0.12f, -0.85f, 0.48f), V(0.03f, -0.92f, 0.32f), V(0.75f, -0.6f, -0.2f), V(0.5f, -0.3f, 0.5f), V(-0.7f, -0.5f, 0.35f), V(-0.3f, -0.1f, 0.8f), 3f, -4f, -3f, 10f, -0.09f, -4f),
            Q(0.55f, V(0.08f, -1f, 0.12f), V(0f, -1f, -0.16f), V(0.4f, -0.95f, 0.05f), V(0.2f, -0.6f, 0.6f), V(-0.4f, -0.95f, 0.05f), V(-0.2f, -0.6f, 0.6f), 6f, 0f, 0f, 0f, -0.05f),
        };

        // Domínio de coxa: joelho sobe até a horizontal, amortece descendo.
        static readonly Quadro[] Coxa =
        {
            Q(-0.32f, V(0.08f, -1f, 0.02f), V(0f, -1f, -0.35f), V(0.6f, -0.8f, 0.1f), V(0.4f, -0.4f, 0.7f), V(-0.6f, -0.8f, 0.1f), V(-0.4f, -0.4f, 0.7f), 7f, 0f, 0f, 16f, -0.08f, 8f),
            Q(0.00f, V(0.10f, -0.06f, 1f), V(0f, -1f, 0.02f), V(0.95f, -0.25f, -0.1f), V(0.7f, 0.15f, 0.55f), V(-0.95f, -0.25f, 0.05f), V(-0.7f, 0.15f, 0.6f), -9f, 0f, -4f, 20f, -0.03f, 22f),
            Q(0.15f, V(0.10f, -0.42f, 0.9f), V(0f, -1f, -0.08f), V(0.85f, -0.4f, -0.05f), V(0.6f, -0.05f, 0.6f), V(-0.85f, -0.4f, 0.05f), V(-0.6f, -0.05f, 0.6f), -2f, 0f, -2f, 14f, -0.07f, 18f),
            Q(0.55f, V(0.08f, -1f, 0.12f), V(0f, -1f, -0.16f), V(0.4f, -0.95f, 0.05f), V(0.2f, -0.6f, 0.6f), V(-0.4f, -0.95f, 0.05f), V(-0.2f, -0.6f, 0.6f), 6f, 0f, 0f, 0f, -0.05f),
        };

        // Peito: abre os braços, joga o tronco para trás e, no contato, cede e fecha.
        static readonly Quadro[] Peito =
        {
            Q(-0.36f, V(0.10f, -1f, 0.2f), V(0f, -1f, -0.3f), V(0.7f, -0.6f, 0.45f), V(0.3f, 0f, 0.95f), V(-0.7f, -0.6f, 0.45f), V(-0.3f, 0f, 0.95f), 10f, 0f, 0f, -6f, -0.12f),
            Q(0.00f, V(0.10f, -1f, 0.2f), V(0f, -1f, -0.3f), V(0.92f, -0.15f, -0.42f), V(0.75f, 0.3f, 0.4f), V(-0.92f, -0.15f, -0.42f), V(-0.75f, 0.3f, 0.4f), -26f, 0f, 0f, 24f, -0.06f),
            Q(0.16f, V(0.10f, -1f, 0.2f), V(0f, -1f, -0.3f), V(0.85f, -0.4f, -0.1f), V(0.55f, 0.1f, 0.75f), V(-0.85f, -0.4f, -0.1f), V(-0.55f, 0.1f, 0.75f), -8f, 0f, 0f, 26f, -0.13f),
            Q(0.55f, V(0.08f, -1f, 0.12f), V(0f, -1f, -0.16f), V(0.4f, -0.95f, 0.05f), V(0.2f, -0.6f, 0.6f), V(-0.4f, -0.95f, 0.05f), V(-0.2f, -0.6f, 0.6f), 6f, 0f, 0f, 0f, -0.05f),
        };

        // Cabeçada: arma o tronco para trás, chicoteia para a frente com o pescoço firme.
        static readonly Quadro[] Cabeca =
        {
            Q(-0.36f, V(0.12f, -1f, 0.25f), V(0f, -1f, -0.4f), V(0.75f, -0.35f, 0.6f), V(0.2f, 0.45f, 0.8f), V(-0.75f, -0.35f, 0.6f), V(-0.2f, 0.45f, 0.8f), -6f, 0f, 0f, -16f, -0.16f),
            Q(-0.12f, V(0.10f, -1f, 0.02f), V(0f, -1f, -0.2f), V(0.9f, 0.05f, 0.4f), V(0.4f, 0.5f, 0.7f), V(-0.9f, 0.05f, 0.4f), V(-0.4f, 0.5f, 0.7f), -18f, 0f, 0f, -20f, 0.0f, 20f),
            Q(0.00f, V(0.10f, -1f, -0.05f), V(0f, -1f, -0.12f), V(0.9f, -0.2f, -0.3f), V(0.7f, 0f, 0.5f), V(-0.9f, -0.2f, -0.3f), V(-0.7f, 0f, 0.5f), 12f, 0f, 0f, 10f, 0.03f, 25f),
            Q(0.14f, V(0.10f, -1f, 0.1f), V(0f, -1f, -0.3f), V(0.8f, -0.45f, -0.45f), V(0.6f, -0.3f, 0.5f), V(-0.8f, -0.45f, -0.45f), V(-0.6f, -0.3f, 0.5f), 22f, 0f, 0f, 18f, -0.05f),
            Q(0.55f, V(0.08f, -1f, 0.12f), V(0f, -1f, -0.16f), V(0.4f, -0.95f, 0.05f), V(0.2f, -0.6f, 0.6f), V(-0.4f, -0.95f, 0.05f), V(-0.2f, -0.6f, 0.6f), 6f, 0f, 0f, 0f, -0.05f),
        };

        // Levantamento: pêndulo da perna de trás para a frente, bate embaixo da bola e acompanha para o alto.
        static readonly Quadro[] Levantamento =
        {
            Q(-0.34f, V(0.10f, -0.95f, -0.38f), V(0f, -0.72f, -0.72f), V(0.6f, -0.7f, 0.45f), V(0.3f, -0.1f, 0.9f), V(-0.65f, -0.7f, -0.2f), V(-0.5f, -0.5f, 0.5f), 12f, 10f, 0f, 16f, -0.09f, 30f),
            Q(0.00f, V(0.12f, -0.42f, 0.95f), V(0.04f, -0.28f, 1f), V(0.85f, -0.3f, -0.45f), V(0.7f, 0f, 0.3f), V(-0.8f, -0.1f, 0.6f), V(-0.4f, 0.3f, 0.8f), -9f, -10f, -6f, 22f, -0.05f, 14f),
            Q(0.15f, V(0.12f, -0.02f, 1f), V(0.03f, 0.28f, 1f), V(0.9f, -0.1f, -0.5f), V(0.8f, 0.2f, 0.2f), V(-0.8f, 0.1f, 0.55f), V(-0.45f, 0.5f, 0.7f), -17f, -14f, -7f, 6f, 0.01f, 20f),
            Q(0.55f, V(0.08f, -1f, 0.12f), V(0f, -1f, -0.16f), V(0.4f, -0.95f, 0.05f), V(0.2f, -0.6f, 0.6f), V(-0.4f, -0.95f, 0.05f), V(-0.2f, -0.6f, 0.6f), 6f, 0f, 0f, 0f, -0.05f),
        };

        // Shark attack: tesoura no ar. A perna de apoio sobe primeiro, a outra passa por cima e crava a bola com a sola.
        static readonly Quadro[] Ataque =
        {
            Q(-0.36f, V(0.10f, -0.95f, -0.35f), V(0f, -0.6f, -0.8f), V(0.6f, 0.1f, 0.7f), V(0.3f, 0.8f, 0.4f), V(-0.6f, 0.1f, 0.7f), V(-0.3f, 0.8f, 0.4f), 8f, 12f, 0f, -14f, 0f, 30f, V(-0.08f, -0.75f, 0.6f), V(0f, -1f, -0.35f)),
            Q(-0.14f, V(0.14f, -0.35f, 0.9f), V(0.05f, -0.75f, 0.3f), V(0.9f, 0.2f, -0.1f), V(0.7f, 0.6f, 0.2f), V(-0.9f, 0.25f, 0.2f), V(-0.6f, 0.7f, 0.3f), -14f, 4f, -4f, 8f, 0f, 0f, V(-0.1f, -0.15f, 1f), V(0f, -1f, -0.2f)),
            Q(0.00f, V(0.20f, 0.52f, 0.95f), V(0.12f, 0.70f, 0.85f), V(0.95f, 0f, -0.45f), V(0.9f, -0.2f, 0.1f), V(-0.95f, 0.1f, -0.3f), V(-0.85f, 0.2f, 0.3f), -34f, -14f, -12f, 34f, 0f, -28f, V(-0.1f, -0.75f, 0.45f), V(0f, -0.75f, -0.65f)),
            Q(0.13f, V(0.16f, 0.02f, 1f), V(0.08f, -0.35f, 1f), V(0.9f, -0.2f, -0.2f), V(0.8f, -0.2f, 0.4f), V(-0.9f, 0f, 0.1f), V(-0.7f, 0.2f, 0.6f), -8f, -18f, -6f, 20f, 0f, 10f, V(-0.1f, -0.95f, -0.05f), V(0f, -0.75f, -0.65f)),
            Q(0.32f, V(0.12f, -0.75f, 0.55f), V(0f, -1f, 0.05f), V(0.8f, -0.4f, 0.2f), V(0.5f, 0f, 0.8f), V(-0.8f, -0.4f, 0.2f), V(-0.5f, 0f, 0.8f), 12f, -6f, 0f, 6f, -0.08f, 15f, V(-0.1f, -0.95f, 0.2f), V(0f, -1f, -0.3f)),
            Q(0.55f, V(0.08f, -1f, 0.12f), V(0f, -1f, -0.16f), V(0.4f, -0.95f, 0.05f), V(0.2f, -0.6f, 0.6f), V(-0.4f, -0.95f, 0.05f), V(-0.2f, -0.6f, 0.6f), 6f, 0f, 0f, 0f, -0.05f),
        };

        // Saque: chute de peito de pé vindo de trás, tronco inclina e o braço oposto cruza na frente.
        static readonly Quadro[] Saque =
        {
            Q(-0.36f, V(0.12f, -0.9f, -0.5f), V(0f, -0.45f, -0.95f), V(0.7f, -0.6f, 0.35f), V(0.4f, -0.2f, 0.8f), V(-0.85f, -0.25f, -0.2f), V(-0.7f, 0f, 0.4f), 14f, 18f, 0f, 14f, -0.08f, 35f),
            Q(0.00f, V(0.10f, -0.72f, 0.72f), V(0.03f, -0.62f, 0.82f), V(0.8f, -0.45f, -0.45f), V(0.6f, -0.2f, 0.2f), V(-0.6f, -0.2f, 0.75f), V(0.1f, 0.1f, 0.95f), -4f, -10f, -6f, 24f, -0.05f, 32f),
            Q(0.16f, V(0.02f, 0.05f, 1f), V(-0.05f, 0.25f, 1f), V(0.85f, -0.2f, -0.6f), V(0.7f, 0f, 0f), V(-0.35f, -0.1f, 0.95f), V(0.35f, 0.25f, 0.85f), -16f, -24f, -8f, 8f, 0.02f, 34f),
            Q(0.55f, V(0.08f, -1f, 0.12f), V(0f, -1f, -0.16f), V(0.4f, -0.95f, 0.05f), V(0.2f, -0.6f, 0.6f), V(-0.4f, -0.95f, 0.05f), V(-0.2f, -0.6f, 0.6f), 6f, 0f, 0f, 0f, -0.05f),
        };

        static Quadro[] Linha(Gesto g)
        {
            switch (g)
            {
                case Gesto.Coxa: return Coxa;
                case Gesto.Peito: return Peito;
                case Gesto.Cabeca: return Cabeca;
                case Gesto.Levantamento: return Levantamento;
                case Gesto.Ataque: return Ataque;
                case Gesto.Saque: return Saque;
                default: return Pe;
            }
        }

        /// <summary>Golpes em que uma perna sobe e bate (os outros ficam com os dois pés na areia).</summary>
        public static bool UsaPerna(Gesto g) => g == Gesto.Pe || g == Gesto.Coxa || g == Gesto.Levantamento || g == Gesto.Ataque || g == Gesto.Saque;

        /// <summary>Pose do golpe no tempo t (s, 0 = contato). Entre dois quadros a passagem acelera e freia, como um músculo.</summary>
        public static PoseGesto Pose(Gesto g, float t)
        {
            Quadro[] q = Linha(g);
            if (t <= q[0].t) return q[0].pose;
            for (int i = 1; i < q.Length; i++)
            {
                if (t > q[i].t) continue;
                float k = Mathf.InverseLerp(q[i - 1].t, q[i].t, t);
                // Chegando no contato, acelera até bater; depois dele, freia.
                k = q[i].t <= 0f ? k * k * (2f - k) : Mathf.SmoothStep(0f, 1f, k);
                return PoseGesto.Lerp(q[i - 1].pose, q[i].pose, k);
            }
            return q[q.Length - 1].pose;
        }

        /// <summary>Quanto o golpe manda no corpo no tempo t: entra no preparo, é total no contato e some na volta.</summary>
        public static float Peso(float t)
        {
            if (t <= -Preparo || t >= Continuacao) return 0f;
            return t < 0f ? Mathf.SmoothStep(0f, 1f, (t + Preparo) / 0.2f) : 1f - Mathf.SmoothStep(0f, 1f, (t - 0.18f) / (Continuacao - 0.18f));
        }

        /// <summary>Quanto o pé (ou a cabeça) procura a bola no tempo t: só bem perto do contato.</summary>
        public static float PesoDaBola(float t) => t < 0f ? Mathf.SmoothStep(0f, 1f, (t + 0.14f) / 0.14f) : Mathf.Exp(-t / 0.05f);
    }
}
