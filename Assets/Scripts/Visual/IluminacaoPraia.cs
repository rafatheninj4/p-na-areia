using UnityEngine;
using UnityEngine.Rendering;

namespace PeNaAreia.Visual
{
    /// <summary>
    /// Presets de luz da praia: manhã, tarde, pôr do sol e noite com refletores.
    /// Trocar o horário muda sol, céu (shader PeNaAreia/Ceu), reflexo do mar, luz ambiente e neblina; a cena é a mesma.
    /// Valores pensados para cor linear + tonemapping ACES (URP).
    /// </summary>
    [ExecuteAlways]
    public class IluminacaoPraia : MonoBehaviour
    {
        public enum Horario { Manha, Tarde, PorDoSol, Noite }

        public Horario horario = Horario.PorDoSol;
        public Light sol;
        [Tooltip("Luz de preenchimento sem sombra, do lado da câmera de TV: o atleta não fica em silhueta contra o sol")]
        public Light preenchimento;
        [Tooltip("Refletores da quadra, ligados só à noite")] public Light[] refletores;
        [Tooltip("Material do céu (shader PeNaAreia/Ceu)")] public Material ceu;
        [Tooltip("Material do mar (shader PeNaAreia/Mar): recebe as cores do céu para o reflexo combinar")] public Material mar;

        [Tooltip("Materiais que acendem à noite (janelas dos prédios, lâmpadas)")] public Material[] acendemANoite;
        [Tooltip("Cor de cada um deles aceso, na mesma ordem")] public Color[] corAcesa;

        public struct Preset
        {
            public float elevacao, azimute, intensidade, ambiente, neblina, nuvens, exposicaoCeu;
            public Color luz, zenite, meio, horizonte, corSol, nuvemClara, nuvemEscura, chao;
        }

        public static Preset Dados(Horario h)
        {
            switch (h)
            {
                case Horario.Manha:
                    return new Preset { elevacao = 28f, azimute = 140f, intensidade = 2.6f, ambiente = 1f, neblina = 0.0016f, nuvens = 0.35f, exposicaoCeu = 1f,
                        luz = new Color(1f, 0.93f, 0.84f), zenite = new Color(0.16f, 0.36f, 0.78f), meio = new Color(0.5f, 0.68f, 0.88f), horizonte = new Color(0.72f, 0.82f, 0.92f),
                        corSol = new Color(1f, 0.85f, 0.65f), nuvemClara = new Color(1f, 0.97f, 0.94f), nuvemEscura = new Color(0.62f, 0.68f, 0.78f),
                        chao = new Color(0.62f, 0.52f, 0.38f) };
                case Horario.Tarde:
                    return new Preset { elevacao = 52f, azimute = 150f, intensidade = 3.0f, ambiente = 1.05f, neblina = 0.0012f, nuvens = 0.3f, exposicaoCeu = 1f,
                        luz = new Color(1f, 0.96f, 0.9f), zenite = new Color(0.12f, 0.32f, 0.8f), meio = new Color(0.44f, 0.65f, 0.9f), horizonte = new Color(0.66f, 0.8f, 0.95f),
                        corSol = new Color(1f, 0.92f, 0.78f), nuvemClara = new Color(1f, 1f, 1f), nuvemEscura = new Color(0.6f, 0.66f, 0.76f),
                        chao = new Color(0.66f, 0.55f, 0.4f) };
                case Horario.Noite:
                    return new Preset { elevacao = 35f, azimute = 220f, intensidade = 0.25f, ambiente = 0.35f, neblina = 0.004f, nuvens = 0.4f, exposicaoCeu = 0.5f,
                        luz = new Color(0.6f, 0.7f, 1f), zenite = new Color(0.01f, 0.015f, 0.04f), meio = new Color(0.025f, 0.035f, 0.08f), horizonte = new Color(0.05f, 0.06f, 0.12f),
                        corSol = new Color(0.5f, 0.6f, 0.9f), nuvemClara = new Color(0.12f, 0.13f, 0.18f), nuvemEscura = new Color(0.03f, 0.03f, 0.05f),
                        chao = new Color(0.08f, 0.07f, 0.06f) };
                default: // fim de tarde (hora dourada): sol baixo do lado esquerdo do mar, céu ainda azul em cima
                    return new Preset { elevacao = 20f, azimute = 125f, intensidade = 2.6f, ambiente = 1.05f, neblina = 0.0016f, nuvens = 0.42f, exposicaoCeu = 1f,
                        luz = new Color(1f, 0.87f, 0.71f), zenite = new Color(0.13f, 0.34f, 0.7f), meio = new Color(0.62f, 0.74f, 0.86f), horizonte = new Color(1f, 0.8f, 0.62f),
                        corSol = new Color(1.25f, 0.8f, 0.46f), nuvemClara = new Color(1.1f, 0.93f, 0.82f), nuvemEscura = new Color(0.56f, 0.58f, 0.68f),
                        chao = new Color(0.72f, 0.56f, 0.38f) };
            }
        }

        void OnEnable() => Aplicar();
        void OnValidate() => Aplicar();

        public void Aplicar()
        {
            Preset p = Dados(horario);

            // O sol fica do lado do mar (+z), à esquerda de quem olha pela câmera de TV: luz lateral nos atletas.
            Quaternion direcao = Quaternion.Euler(p.elevacao, p.azimute, 0f);
            Vector3 paraOSol = -(direcao * Vector3.forward);
            if (sol)
            {
                sol.transform.rotation = direcao;
                sol.color = p.luz;
                sol.intensity = p.intensidade;
                sol.shadows = LightShadows.Soft;
                sol.shadowStrength = horario == Horario.Noite ? 0.5f : 0.92f;
            }
            if (preenchimento)
            {
                // Vem de trás da câmera (-z), um pouco de cima: simula o céu e a areia rebatendo luz no rosto.
                preenchimento.transform.rotation = Quaternion.Euler(25f, -15f, 0f);
                preenchimento.color = Color.Lerp(p.meio, p.horizonte, 0.6f);
                preenchimento.intensity = horario == Horario.Noite ? 0.1f : 0.75f;
                preenchimento.shadows = LightShadows.None;
            }
            if (refletores != null)
                foreach (Light l in refletores) if (l) l.enabled = horario == Horario.Noite;
            if (acendemANoite != null && corAcesa != null)
                for (int i = 0; i < acendemANoite.Length && i < corAcesa.Length; i++)
                    if (acendemANoite[i]) acendemANoite[i].SetColor("_EmissionColor", horario == Horario.Noite ? corAcesa[i] : Color.black);

            // Luz ambiente em três faixas (céu, horizonte, chão) e a sonda de ambiente montada à mão,
            // para funcionar mesmo sem "bake" de iluminação.
            Color ceuAmb = Color.Lerp(p.zenite, p.meio, 0.5f) * p.ambiente;
            Color horAmb = p.horizonte * 0.55f * p.ambiente;
            Color chaoAmb = p.chao * 0.45f * p.ambiente;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ceuAmb;
            RenderSettings.ambientEquatorColor = horAmb;
            RenderSettings.ambientGroundColor = chaoAmb;
            var sh = new SphericalHarmonicsL2();
            sh.AddAmbientLight(horAmb.linear);
            sh.AddDirectionalLight(Vector3.up, ((ceuAmb - horAmb) * 1.6f).linear, 1f);
            sh.AddDirectionalLight(Vector3.down, ((chaoAmb - horAmb) * 1.6f).linear, 1f);
            RenderSettings.ambientProbe = sh;
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.reflectionIntensity = 0.8f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = p.neblina;
            RenderSettings.fogColor = Color.Lerp(p.horizonte, p.meio, 0.5f) * 0.9f;
            RenderSettings.sun = sol;

            if (ceu)
            {
                AplicarCeu(ceu, p, paraOSol);
                if (ceu.HasProperty("_Exposicao")) ceu.SetFloat("_Exposicao", p.exposicaoCeu);
                if (ceu.HasProperty("_TamanhoSol")) ceu.SetFloat("_TamanhoSol", horario == Horario.Noite ? 0.6f : 1f);
                RenderSettings.skybox = ceu;
            }
            if (mar) AplicarCeu(mar, p, paraOSol);

            Camera cam = Camera.main;
            if (cam)
            {
                cam.clearFlags = ceu ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
                cam.backgroundColor = p.horizonte;
            }
        }

        static void AplicarCeu(Material m, Preset p, Vector3 paraOSol)
        {
            m.SetColor("_CorZenite", p.zenite);
            m.SetColor("_CorMeio", p.meio);
            m.SetColor("_CorHorizonte", p.horizonte);
            m.SetColor("_CorSol", p.corSol);
            m.SetColor("_NuvemClara", p.nuvemClara);
            m.SetColor("_NuvemEscura", p.nuvemEscura);
            if (m.HasProperty("_DirecaoSol")) m.SetVector("_DirecaoSol", paraOSol);
            m.SetFloat("_Cobertura", p.nuvens);
        }
    }
}
