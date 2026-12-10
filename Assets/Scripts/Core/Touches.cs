using System;
using UnityEngine;

namespace PeNaAreia.Core
{
    public enum TouchType
    {
        Dominio,      // peito, coxa ou pé: amortece e deixa a bola para o próximo toque
        Levantamento, // pé: bola alta perto da rede
        Cabecada,     // cabeça: pouca força, muito controle
        Ataque,       // no ar, perto da rede: shark attack / pé de lado
        Saque,        // do fundo da quadra
    }

    public struct TouchProfile
    {
        /// <summary>Altura da bola em relação aos pés do atleta em que o toque é possível (m).</summary>
        public float minHeight, maxHeight, idealHeight;
        /// <summary>Quanto o ápice da trajetória fica acima do ponto mais alto entre contato e alvo (m).</summary>
        public float apexAbove;
        /// <summary>Erro máximo no alvo (m) quando a qualidade do toque é zero.</summary>
        public float maxError;
        /// <summary>Spin para frente (rad/s). Faz a bola "cair" mais rápido.</summary>
        public float topspin;
    }

    public static class TouchProfiles
    {
        public static TouchProfile Get(TouchType type)
        {
            switch (type)
            {
                case TouchType.Dominio:
                    return new TouchProfile { minHeight = 0.2f, maxHeight = 1.6f, idealHeight = 1.1f, apexAbove = 1.6f, maxError = 0.9f };
                case TouchType.Levantamento:
                    return new TouchProfile { minHeight = 0.1f, maxHeight = 1.3f, idealHeight = 0.6f, apexAbove = 2.8f, maxError = 1.2f };
                case TouchType.Cabecada:
                    return new TouchProfile { minHeight = 1.45f, maxHeight = 2.3f, idealHeight = 1.85f, apexAbove = 1.0f, maxError = 1.6f };
                case TouchType.Ataque:
                    return new TouchProfile { minHeight = 0.9f, maxHeight = 2.4f, idealHeight = 1.7f, apexAbove = 0.25f, maxError = 2.0f, topspin = 25f };
                case TouchType.Saque:
                    return new TouchProfile { minHeight = 0f, maxHeight = 3f, idealHeight = 0.45f, apexAbove = 4f, maxError = 0.4f, topspin = 8f };
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), type, null);
            }
        }

        /// <summary>Nome da parte do corpo mostrado na tela.</summary>
        public static string BodyPartName(TouchType type, float height)
        {
            switch (type)
            {
                case TouchType.Dominio:
                    if (height < 0.6f) return "Domínio de pé";
                    if (height < 1.1f) return "Domínio de coxa";
                    return "Domínio de peito";
                case TouchType.Levantamento: return "Levantamento";
                case TouchType.Cabecada: return "Cabeçada";
                case TouchType.Ataque: return "Ataque";
                case TouchType.Saque: return "Saque";
                default: return type.ToString();
            }
        }

        /// <summary>
        /// Qualidade de 0 a 1: metade vem da altura do contato (perto da ideal é melhor),
        /// metade da distância horizontal (bola mais perto do corpo é melhor).
        /// </summary>
        public static float Quality(in TouchProfile profile, float height, float horizontalDistance, float reach)
        {
            float halfRange = Mathf.Max(0.01f, (profile.maxHeight - profile.minHeight) / 2f);
            float heightPenalty = Mathf.Clamp01(Mathf.Abs(height - profile.idealHeight) / halfRange);
            float distancePenalty = Mathf.Clamp01(horizontalDistance / Mathf.Max(0.01f, reach));
            return 1f - 0.5f * heightPenalty - 0.5f * distancePenalty;
        }
    }

    /// <summary>Decide para onde cada toque manda a bola.</summary>
    public static class TouchPlanner
    {
        /// <summary>
        /// side: lado de quem toca (-1 ou +1). aim: direcional (x = eixo x do mundo, y = eixo z).
        /// power: força do saque (0 a 1), ignorada nos outros toques.
        /// groundY: altura do centro da bola quando ela está na areia (o raio).
        /// </summary>
        public static Vector3 Target(TouchType type, int side, Vector3 playerFeet, Vector2 aim, float power, float groundY)
        {
            float toNet = -side;                 // direção em x que aponta para o adversário
            float depth = Mathf.Clamp(aim.x * toNet, -1f, 1f); // empurrar para o adversário = mais fundo
            float lateral = Mathf.Clamp(aim.y, -1f, 1f);
            const float passHeight = 1.0f;       // altura em que o próximo toque acontece

            switch (type)
            {
                case TouchType.Dominio:
                {
                    float x = playerFeet.x + toNet * 0.6f;
                    float z = playerFeet.z + lateral * 0.5f;
                    return new Vector3(OwnSideX(x, side), passHeight, ClampZ(z, 0.3f));
                }
                case TouchType.Levantamento:
                {
                    float x = side * 1.2f;
                    float z = playerFeet.z + lateral * 2f;
                    return new Vector3(x, passHeight, ClampZ(z, 0.5f));
                }
                case TouchType.Cabecada:
                {
                    float x = toNet * Mathf.Clamp(4.5f + 3f * depth, 1.5f, 8.5f);
                    return new Vector3(x, groundY, ClampZ(lateral * 3.5f, 0.3f));
                }
                case TouchType.Ataque:
                {
                    float x = toNet * Mathf.Clamp(5.5f + 2.5f * depth, 2f, 8.6f);
                    return new Vector3(x, groundY, ClampZ(lateral * 3.8f, 0.2f));
                }
                case TouchType.Saque:
                {
                    float x = toNet * Mathf.Lerp(3.5f, 8f, Mathf.Clamp01(power));
                    return new Vector3(x, groundY, ClampZ(lateral * 3.5f, 0.3f));
                }
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), type, null);
            }
        }

        public static float ApexY(TouchType type, Vector3 contact, Vector3 target, float power)
        {
            TouchProfile profile = TouchProfiles.Get(type);
            float apex = Mathf.Max(contact.y, target.y) + profile.apexAbove;
            if (type == TouchType.Saque) apex = Mathf.Lerp(7.5f, 3.6f, Mathf.Clamp01(power));

            bool crossesNet = (contact.x < 0f) != (target.x < 0f);
            if (crossesNet && type != TouchType.Ataque)
                apex = Mathf.Max(apex, Court.NetHeight + 0.7f);
            return apex;
        }

        /// <summary>Raio do erro aleatório em volta do alvo. Saque forte demais erra mais.</summary>
        public static float ErrorRadius(TouchType type, float quality, float power)
        {
            if (type == TouchType.Saque)
                return TouchProfiles.Get(type).maxError + Mathf.Max(0f, power - 0.75f) * 10f;
            return TouchProfiles.Get(type).maxError * (1f - Mathf.Clamp01(quality));
        }

        public static Vector3 ApplyError(Vector3 target, float radius, System.Random rng)
        {
            if (radius <= 0f) return target;
            double angle = rng.NextDouble() * 2.0 * Math.PI;
            double r = radius * Math.Sqrt(rng.NextDouble());
            return target + new Vector3((float)(Math.Cos(angle) * r), 0f, (float)(Math.Sin(angle) * r));
        }

        /// <summary>Topspin: eixo perpendicular à direção do chute, fazendo a bola mergulhar.</summary>
        public static Vector3 Spin(TouchType type, Vector3 contact, Vector3 target)
        {
            float amount = TouchProfiles.Get(type).topspin;
            Vector3 dir = target - contact;
            dir.y = 0f;
            if (amount <= 0f || dir.sqrMagnitude < 1e-4f) return Vector3.zero;
            return Vector3.Cross(Vector3.up, dir.normalized) * amount;
        }

        static float OwnSideX(float x, int side) => side * Mathf.Clamp(Mathf.Abs(x), 0.8f, Court.HalfLength - 0.5f);
        static float ClampZ(float z, float margin) => Mathf.Clamp(z, -Court.HalfWidth + margin, Court.HalfWidth - margin);
    }
}
