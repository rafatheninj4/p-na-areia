using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PeNaAreia.EditorTools
{
    /// <summary>
    /// Materiais e texturas do cenário no URP. As texturas (areia, grãos, malha da rede) são geradas por código,
    /// sem baixar nada: ruído periódico, então elas repetem sem emenda.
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

        // ---------------------------------------------------------------- texturas geradas

        /// <summary>Areia de praia: ondulações do vento, marcas de pisadas e variação de cor. Gera cor + normal.</summary>
        public static void TexturasAreia(out Texture2D cor, out Texture2D normal, out Texture2D graos)
        {
            string pCor = PastaTexturas + "/AreiaCor.png", pNormal = PastaTexturas + "/AreiaNormal.png", pGraos = PastaTexturas + "/GraosNormal.png";
            if (!File.Exists(pCor) || !File.Exists(pNormal) || !File.Exists(pGraos))
            {
                Directory.CreateDirectory(PastaTexturas);
                const int N = 1024;
                var altura = new float[N * N];
                var variacao = new float[N * N];
                var rng = new System.Random(11);
                var ruidoA = new Ruido(8, rng); var ruidoB = new Ruido(32, rng); var ruidoC = new Ruido(128, rng);
                var ruidoD = new Ruido(4, rng); var ruidoE = new Ruido(16, rng);
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float u = (float)x / N, v = (float)y / N;
                        // Ondulações: senos com número inteiro de ciclos por tile, entortados por ruído (repete sem emenda).
                        float torcao = ruidoA.Valor(u, v) * 2.2f + ruidoE.Valor(u, v) * 0.5f;
                        float ond = Mathf.Sin((u * 9f + v * 4f) * Mathf.PI * 2f + torcao * 3f) * 0.5f + 0.5f;
                        ond = Mathf.Pow(ond, 1.6f) * (0.55f + 0.45f * ruidoD.Valor(u, v));
                        // Pisadas: cavidades rasas e irregulares.
                        float pis = Mathf.Max(0f, ruidoB.Valor(u, v) - 0.62f) * 2.5f;
                        float fino = ruidoC.Valor(u, v);
                        altura[y * N + x] = ond * 0.55f - pis * 0.8f + fino * 0.12f + ruidoE.Valor(u, v) * 0.35f;
                        variacao[y * N + x] = ruidoD.Valor(u, v) * 0.6f + ruidoE.Valor(u, v) * 0.4f;
                    }

                var c = new Texture2D(N, N, TextureFormat.RGB24, false);
                var pix = new Color32[N * N];
                Color clara = new Color(0.93f, 0.84f, 0.67f), escura = new Color(0.78f, 0.66f, 0.49f), umida = new Color(0.70f, 0.58f, 0.43f);
                for (int i = 0; i < pix.Length; i++)
                {
                    float h = altura[i];
                    Color k = Color.Lerp(escura, clara, Mathf.Clamp01(0.55f + h * 0.6f));
                    k = Color.Lerp(k, umida, Mathf.Clamp01((variacao[i] - 0.55f) * 0.8f));
                    double r = rng.NextDouble();
                    if (r < 0.025) k *= 0.72f;            // grão escuro
                    else if (r < 0.05) k = Color.Lerp(k, Color.white, 0.35f); // grão claro (quartzo)
                    pix[i] = k;
                }
                c.SetPixels32(pix);
                File.WriteAllBytes(pCor, c.EncodeToPNG());
                File.WriteAllBytes(pNormal, NormalDeAltura(altura, N, 6f).EncodeToPNG());

                const int G = 512;
                var alturaG = new float[G * G];
                var ruidoG = new Ruido(256, rng); var ruidoG2 = new Ruido(64, rng);
                for (int y = 0; y < G; y++)
                    for (int x = 0; x < G; x++)
                        alturaG[y * G + x] = ruidoG.Valor((float)x / G, (float)y / G) * 0.7f + ruidoG2.Valor((float)x / G, (float)y / G) * 0.3f;
                File.WriteAllBytes(pGraos, NormalDeAltura(alturaG, G, 3f).EncodeToPNG());
                AssetDatabase.Refresh();
            }
            Importar(pCor, false, true);
            Importar(pNormal, true, true);
            Importar(pGraos, true, true);
            cor = AssetDatabase.LoadAssetAtPath<Texture2D>(pCor);
            normal = AssetDatabase.LoadAssetAtPath<Texture2D>(pNormal);
            graos = AssetDatabase.LoadAssetAtPath<Texture2D>(pGraos);
        }

        /// <summary>Uma célula da malha da rede (fios nas bordas, miolo transparente). O material repete a célula.</summary>
        public static Texture2D TexturaRede()
        {
            string p = PastaTexturas + "/RedeMalha.png";
            if (!File.Exists(p))
            {
                Directory.CreateDirectory(PastaTexturas);
                const int N = 64;
                var t = new Texture2D(N, N, TextureFormat.RGBA32, false);
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float dx = Mathf.Min(x, N - 1 - x), dy = Mathf.Min(y, N - 1 - y);
                        float d = Mathf.Min(dx, dy);
                        float a = Mathf.Clamp01(3.5f - d); // fio com ~3 px
                        float sombra = 0.75f + 0.25f * Mathf.Clamp01(d / 3f);
                        t.SetPixel(x, y, new Color(sombra, sombra, sombra, a));
                    }
                File.WriteAllBytes(p, t.EncodeToPNG());
                AssetDatabase.Refresh();
            }
            var imp = (TextureImporter)AssetImporter.GetAtPath(p);
            if (imp && (!imp.alphaIsTransparency || !imp.mipMapsPreserveCoverage))
            {
                imp.alphaIsTransparency = true;
                imp.mipMapsPreserveCoverage = true;
                imp.alphaTestReferenceValue = 0.5f;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.anisoLevel = 4;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }

        static void Importar(string caminho, bool normal, bool repetir)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(caminho);
            if (!imp) return;
            var tipo = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (imp.textureType == tipo && imp.anisoLevel == 8) return;
            imp.textureType = tipo;
            imp.wrapMode = repetir ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            imp.anisoLevel = 8;
            imp.mipmapEnabled = true;
            imp.SaveAndReimport();
        }

        static Texture2D NormalDeAltura(float[] h, int n, float forca)
        {
            var t = new Texture2D(n, n, TextureFormat.RGB24, false);
            var pix = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = h[y * n + (x + 1) % n] - h[y * n + (x - 1 + n) % n];
                    float dy = h[((y + 1) % n) * n + x] - h[((y - 1 + n) % n) * n + x];
                    var nv = new Vector3(-dx * forca, -dy * forca, 1f).normalized;
                    pix[y * n + x] = new Color(nv.x * 0.5f + 0.5f, nv.y * 0.5f + 0.5f, nv.z * 0.5f + 0.5f);
                }
            t.SetPixels32(pix);
            return t;
        }

        /// <summary>Ruído de valor periódico (repete a cada 1 unidade de u/v).</summary>
        class Ruido
        {
            readonly int n;
            readonly float[] grade;
            public Ruido(int periodo, System.Random rng)
            {
                n = periodo;
                grade = new float[n * n];
                for (int i = 0; i < grade.Length; i++) grade[i] = (float)rng.NextDouble();
            }
            public float Valor(float u, float v)
            {
                float x = u * n, y = v * n;
                int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
                float fx = x - x0, fy = y - y0;
                fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
                float a = G(x0, y0), b = G(x0 + 1, y0), c = G(x0, y0 + 1), d = G(x0 + 1, y0 + 1);
                return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
            }
            float G(int x, int y) => grade[((y % n + n) % n) * n + ((x % n + n) % n)];
        }
    }
}
