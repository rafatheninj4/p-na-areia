using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PeNaAreia.EditorTools
{
    /// <summary>
    /// Ajudas para criar e ajustar materiais URP por código. As texturas do cenário saem de Tools/Blender/ambiente/texturas.py.
    /// </summary>
    public static class MateriaisURP
    {
        public const string PastaTexturas = "Assets/Art/Ambiente/Texturas";
        const string ShaderLit = "Universal Render Pipeline/Lit";

        static Shader Lit => Shader.Find(ShaderLit) ?? Shader.Find("Standard");

        /// <summary>Carrega ou cria um material URP Lit no caminho e aplica cor e acabamento.</summary>
        public static Material Material(string caminho, Color cor, float suavidade = 0.2f, float metal = 0f)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(caminho));
            var m = AssetDatabase.LoadAssetAtPath<Material>(caminho);
            if (!m)
            {
                m = new Material(Lit);
                AssetDatabase.CreateAsset(m, caminho);
            }
            else if (m.shader.name == "Standard" || m.shader.name.StartsWith("Hidden/InternalErrorShader")) m.shader = Lit;
            Cor(m, cor);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", suavidade);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", suavidade);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static void Cor(Material m, Color cor)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", cor);
            if (m.HasProperty("_Color")) m.SetColor("_Color", cor);
        }

        public static void Emissao(Material m, Color cor)
        {
            if (!m.HasProperty("_EmissionColor")) return;
            m.SetColor("_EmissionColor", cor);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }

        /// <summary>Recorte por alfa (rede, folhas): URP Lit com Alpha Clipping e duas faces.</summary>
        public static void Recorte(Material m, float corte = 0.5f)
        {
            if (m.HasProperty("_AlphaClip")) m.SetFloat("_AlphaClip", 1f);
            if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", corte);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", (float)CullMode.Off);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.renderQueue = (int)RenderQueue.AlphaTest;
        }

        /// <summary>Troca o shader Standard (pipeline antigo) por URP Lit em todos os .mat do projeto, mantendo cor e texturas.</summary>
        public static void ConverterMateriaisStandard()
        {
            Shader lit = Shader.Find(ShaderLit);
            if (!lit) { Debug.LogWarning("Pé na Areia: URP Lit não encontrado; materiais não convertidos."); return; }
            int n = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
            {
                string caminho = AssetDatabase.GUIDToAssetPath(guid);
                if (!caminho.EndsWith(".mat")) continue;
                var m = AssetDatabase.LoadAssetAtPath<Material>(caminho);
                if (!m || m.shader == null || m.shader.name != "Standard") continue;

                Color cor = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
                Texture tex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
                Texture normal = m.HasProperty("_BumpMap") ? m.GetTexture("_BumpMap") : null;
                float brilho = m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : 0.3f;
                float metal = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f;
                bool recorte = m.IsKeywordEnabled("_ALPHATEST_ON");
                Color emissao = m.IsKeywordEnabled("_EMISSION") && m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;

                m.shader = lit;
                m.SetColor("_BaseColor", cor);
                if (tex) m.SetTexture("_BaseMap", tex);
                if (normal) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
                m.SetFloat("_Smoothness", brilho);
                m.SetFloat("_Metallic", metal);
                if (recorte) Recorte(m);
                if (emissao.maxColorComponent > 0f) Emissao(m, emissao);
                EditorUtility.SetDirty(m);
                n++;
            }
            if (n > 0) Debug.Log($"Pé na Areia: {n} materiais convertidos de Standard para URP Lit.");
        }
    }
}
