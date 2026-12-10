using UnityEngine;

namespace PeNaAreia.Visual
{
    /// <summary>
    /// Presets de luz da praia: manhã, tarde, pôr do sol e noite com refletores.
    /// Trocar o horário só muda luz, céu e neblina; a cena é a mesma.
    /// </summary>
    [ExecuteAlways]
    public class IluminacaoPraia : MonoBehaviour
    {
        public enum Horario { Manha, Tarde, PorDoSol, Noite }

        public Horario horario = Horario.PorDoSol;
        public Light sol;
        [Tooltip("Esfera do sol/lua no horizonte (opcional)")] public Renderer discoDoSol;
        [Tooltip("Refletores da quadra, ligados só à noite")] public Light[] refletores;
        [Tooltip("Material com o shader Skybox/Procedural")] public Material ceu;

        struct Preset
        {
            public float elevacao, azimute, intensidade, ambiente, neblina;
            public Color luz, ceu, horizonte, disco;
        }

        static Preset Dados(Horario h)
        {
            switch (h)
            {
                case Horario.Manha:
                    return new Preset { elevacao = 30f, azimute = 160f, intensidade = 1.1f, ambiente = 0.9f, neblina = 0.004f,
                        luz = new Color(1f, 0.95f, 0.88f), ceu = new Color(0.45f, 0.68f, 0.95f), horizonte = new Color(0.8f, 0.88f, 0.95f), disco = new Color(1f, 0.97f, 0.85f) };
                case Horario.Tarde:
                    return new Preset { elevacao = 55f, azimute = 200f, intensidade = 1.3f, ambiente = 1f, neblina = 0.003f,
                        luz = new Color(1f, 0.97f, 0.92f), ceu = new Color(0.35f, 0.6f, 0.95f), horizonte = new Color(0.75f, 0.85f, 0.95f), disco = new Color(1f, 1f, 0.92f) };
                case Horario.Noite:
                    return new Preset { elevacao = 35f, azimute = 220f, intensidade = 0.15f, ambiente = 0.35f, neblina = 0.006f,
                        luz = new Color(0.6f, 0.7f, 1f), ceu = new Color(0.03f, 0.05f, 0.12f), horizonte = new Color(0.08f, 0.1f, 0.2f), disco = new Color(0.85f, 0.9f, 1f) };
                default: // pôr do sol
                    return new Preset { elevacao = 12f, azimute = 165f, intensidade = 1.05f, ambiente = 0.85f, neblina = 0.0022f,
                        luz = new Color(1f, 0.7f, 0.45f), ceu = new Color(0.42f, 0.45f, 0.65f), horizonte = new Color(0.95f, 0.66f, 0.5f), disco = new Color(1f, 0.55f, 0.2f) };
            }
        }

        void OnEnable() => Aplicar();
        void OnValidate() => Aplicar();

        public void Aplicar()
        {
            Preset p = Dados(horario);

            // O sol fica no lado do mar (+z), atrás da quadra para quem olha da câmera de TV.
            Quaternion direcao = Quaternion.Euler(p.elevacao, p.azimute, 0f);
            if (sol)
            {
                sol.transform.rotation = direcao;
                sol.color = p.luz;
                sol.intensity = p.intensidade;
                sol.shadows = LightShadows.Soft;
            }
            if (discoDoSol)
            {
                Vector3 paraOSol = -(direcao * Vector3.forward);
                discoDoSol.transform.position = paraOSol * 380f + Vector3.up * (horario == Horario.PorDoSol ? 8f : 0f);
                var bloco = new MaterialPropertyBlock();
                bloco.SetColor("_Color", p.disco);
                bloco.SetColor("_EmissionColor", p.disco * 2f);
                discoDoSol.SetPropertyBlock(bloco);
            }
            if (refletores != null)
                foreach (Light l in refletores) if (l) l.enabled = horario == Horario.Noite;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = p.ceu * p.ambiente * 1.4f;
            RenderSettings.ambientEquatorColor = p.horizonte * p.ambiente;
            RenderSettings.ambientGroundColor = new Color(0.55f, 0.45f, 0.32f) * p.ambiente * 0.6f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = p.neblina;
            RenderSettings.fogColor = p.horizonte;
            RenderSettings.sun = sol;

            if (ceu)
            {
                // Céu procedural do Unity: segue a direção do sol sozinho.
                ceu.SetColor("_SkyTint", horario == Horario.Noite ? p.ceu : new Color(0.5f, 0.5f, 0.5f));
                ceu.SetColor("_GroundColor", p.horizonte * 0.8f);
                ceu.SetFloat("_AtmosphereThickness", horario == Horario.PorDoSol ? 1.4f : horario == Horario.Noite ? 0.6f : 1f);
                ceu.SetFloat("_Exposure", horario == Horario.Noite ? 0.12f : horario == Horario.PorDoSol ? 1.0f : 1.1f);
                ceu.SetFloat("_SunSize", horario == Horario.Noite ? 0.02f : 0.05f);
                RenderSettings.skybox = ceu;
            }

            Camera cam = Camera.main;
            if (cam)
            {
                cam.clearFlags = ceu ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
                cam.backgroundColor = p.horizonte;
            }
        }
    }
}
