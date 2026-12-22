using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PeNaAreia.EditorTools
{
    /// <summary>
    /// Configura o pipeline gráfico do jogo: URP com cor linear, HDR, sombras suaves, oclusão de ambiente (SSAO)
    /// e três níveis de qualidade (Leve, Médio, Alto). O nível Médio é o padrão e foi pensado para vídeo integrado
    /// (Ryzen com Radeon Vega). Tudo é recriado por código: menu Pé na Areia → Configurar gráficos.
    /// </summary>
    public static class GraficosURP
    {
        public const string Pasta = "Assets/Settings/Graficos";
        public const string PerfilPos = Pasta + "/PosPraia.asset";
        public const string PerfilCinema = Pasta + "/PosCinema.asset";

        struct Nivel
        {
            public string nome;
            public float escala, distanciaSombra;
            public int resolucaoSombra, cascatas, msaa;
            public bool ssao, sombrasSuaves;
        }

        static readonly Nivel[] Niveis =
        {
            new Nivel { nome = "Leve", escala = 0.8f, distanciaSombra = 35f, resolucaoSombra = 1024, cascatas = 1, msaa = 1, ssao = false, sombrasSuaves = true },
            new Nivel { nome = "Médio", escala = 1f, distanciaSombra = 45f, resolucaoSombra = 2048, cascatas = 2, msaa = 1, ssao = true, sombrasSuaves = true },
            new Nivel { nome = "Alto", escala = 1f, distanciaSombra = 70f, resolucaoSombra = 4096, cascatas = 4, msaa = 4, ssao = true, sombrasSuaves = true },
        };
        public const int NivelPadrao = 1;

        [MenuItem("Pé na Areia/Configurar gráficos (URP)")]
        public static void ConfigurarMenu() => Configurar();

        /// <summary>Idempotente: pode rodar quantas vezes quiser.</summary>
        public static void Configurar()
        {
            Directory.CreateDirectory(Pasta);
            PlayerSettings.colorSpace = ColorSpace.Linear;

            UniversalRendererData comSsao = Renderer("RendererComSSAO", true);
            UniversalRendererData semSsao = Renderer("RendererSemSSAO", false);

            var assets = new UniversalRenderPipelineAsset[Niveis.Length];
            for (int i = 0; i < Niveis.Length; i++)
                assets[i] = Pipeline(Niveis[i], Niveis[i].ssao ? comSsao : semSsao, i);

            GraphicsSettings.defaultRenderPipeline = assets[NivelPadrao];
            ConfigurarQualidade(assets);
            CriarPerfilPos();
            CriarPerfilCinema();
            MateriaisURP.ConverterMateriaisStandard();
            AssetDatabase.SaveAssets();
            Debug.Log("Pé na Areia: gráficos configurados (URP, cor linear, níveis Leve/Médio/Alto).");
        }

        static UniversalRendererData Renderer(string nome, bool ssao)
        {
            string caminho = $"{Pasta}/{nome}.asset";
            var dados = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(caminho);
            if (!dados)
            {
                dados = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(dados, caminho);
            }

            var so = new SerializedObject(dados);
            Definir(so, "m_RenderingMode", 0); // Forward
            Definir(so, "m_CopyDepthMode", 0);
            var pos = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            if (pos) { var p = so.FindProperty("postProcessData"); if (p != null) p.objectReferenceValue = pos; }
            so.ApplyModifiedPropertiesWithoutUndo();

            if (ssao && !dados.rendererFeatures.Exists(f => f && f.GetType().Name == "ScreenSpaceAmbientOcclusion"))
            {
                // A classe do SSAO é interna no URP: cria pelo nome.
                Type tipo = typeof(UniversalRendererData).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
                if (tipo != null)
                {
                    var feature = (ScriptableRendererFeature)ScriptableObject.CreateInstance(tipo);
                    feature.name = "SSAO";
                    AssetDatabase.AddObjectToAsset(feature, dados);
                    dados.rendererFeatures.Add(feature);
                    var sof = new SerializedObject(feature);
                    Definir(sof, "m_Settings.Intensity", 0.7f);
                    Definir(sof, "m_Settings.Radius", 0.35f);
                    Definir(sof, "m_Settings.DirectLightingStrength", 0.35f);
                    Definir(sof, "m_Settings.Downsample", true);
                    Definir(sof, "m_Settings.AfterOpaque", false);
                    Definir(sof, "m_Settings.Source", 1); // DepthNormals
                    sof.ApplyModifiedPropertiesWithoutUndo();

                    var so2 = new SerializedObject(dados);
                    SerializedProperty mapa = so2.FindProperty("m_RendererFeatureMap");
                    if (mapa != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long id))
                    {
                        mapa.arraySize++;
                        mapa.GetArrayElementAtIndex(mapa.arraySize - 1).longValue = id;
                    }
                    so2.ApplyModifiedPropertiesWithoutUndo();
                }
                else Debug.LogWarning("Pé na Areia: SSAO não encontrado nesta versão do URP.");
            }
            EditorUtility.SetDirty(dados);
            return dados;
        }

        static UniversalRenderPipelineAsset Pipeline(Nivel n, UniversalRendererData renderer, int indice)
        {
            string caminho = $"{Pasta}/URP_{indice}_{SemAcento(n.nome)}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(caminho);
            if (!asset)
            {
                asset = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(asset, caminho);
            }

            var so = new SerializedObject(asset);
            SerializedProperty lista = so.FindProperty("m_RendererDataList");
            if (lista != null) { lista.arraySize = 1; lista.GetArrayElementAtIndex(0).objectReferenceValue = renderer; }
            Definir(so, "m_DefaultRendererIndex", 0);
            Definir(so, "m_SupportsHDR", true);
            Definir(so, "m_HDRColorBufferPrecision", 0); // 32 bits
            Definir(so, "m_ColorGradingMode", 1); // HDR
            Definir(so, "m_ColorGradingLutSize", 32);
            Definir(so, "m_MSAA", n.msaa);
            Definir(so, "m_RenderScale", n.escala);
            Definir(so, "m_UpscalingFilter", 0);
            Definir(so, "m_RequireDepthTexture", true);
            Definir(so, "m_RequireOpaqueTexture", false);
            Definir(so, "m_MainLightRenderingMode", 1); // per pixel
            Definir(so, "m_MainLightShadowsSupported", true);
            Definir(so, "m_MainLightShadowmapResolution", n.resolucaoSombra);
            Definir(so, "m_AdditionalLightsRenderingMode", 1);
            Definir(so, "m_AdditionalLightsPerObjectLimit", 4);
            Definir(so, "m_AdditionalLightShadowsSupported", false);
            Definir(so, "m_ShadowDistance", n.distanciaSombra);
            Definir(so, "m_ShadowCascadeCount", n.cascatas);
            Definir(so, "m_Cascade2Split", 0.3f);
            Definir(so, "m_Cascade4Split", new Vector3(0.08f, 0.22f, 0.5f));
            Definir(so, "m_ShadowDepthBias", 0.35f);
            Definir(so, "m_ShadowNormalBias", 0.25f);
            Definir(so, "m_SoftShadowsSupported", n.sombrasSuaves);
            Definir(so, "m_SoftShadowQuality", 2); // médio
            Definir(so, "m_SupportsDynamicBatching", false);
            Definir(so, "m_UseSRPBatcher", true);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        static string SemAcento(string s) => s.Replace("é", "e").Replace("É", "E");

        /// <summary>Troca os 6 níveis padrão do Unity por Leve / Médio / Alto, cada um com o seu asset do URP.</summary>
        static void ConfigurarQualidade(UniversalRenderPipelineAsset[] assets)
        {
            UnityEngine.Object[] objs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset");
            if (objs.Length == 0) return;
            var so = new SerializedObject(objs[0]);
            SerializedProperty lista = so.FindProperty("m_QualitySettings");
            if (lista.arraySize < Niveis.Length) return;

            // Usa o nível "Medium" do Unity como base de todos e apaga os outros.
            int baseIndice = Mathf.Min(2, lista.arraySize - 1);
            while (lista.arraySize > Niveis.Length)
            {
                int apagar = lista.arraySize - 1 == baseIndice ? 0 : lista.arraySize - 1;
                lista.DeleteArrayElementAtIndex(apagar);
                if (apagar < baseIndice) baseIndice--;
            }
            for (int i = 0; i < Niveis.Length; i++)
            {
                SerializedProperty q = lista.GetArrayElementAtIndex(i);
                q.FindPropertyRelative("name").stringValue = Niveis[i].nome;
                SerializedProperty rp = q.FindPropertyRelative("customRenderPipeline");
                if (rp != null) rp.objectReferenceValue = assets[i];
                Rel(q, "vSyncCount", 1);
                Rel(q, "antiAliasing", 0);
                Rel(q, "anisotropicTextures", 2);
                Rel(q, "lodBias", i == 0 ? 1f : 2f);
                Rel(q, "skinWeights", 4);
                Rel(q, "globalTextureMipmapLimit", 0);
                Rel(q, "realtimeReflectionProbes", 1);
                Rel(q, "softParticles", 1);
            }
            Definir(so, "m_CurrentQuality", NivelPadrao);
            SerializedProperty porPlataforma = so.FindProperty("m_PerPlatformDefaultQuality");
            if (porPlataforma != null)
                for (int i = 0; i < porPlataforma.arraySize; i++)
                {
                    SerializedProperty v = porPlataforma.GetArrayElementAtIndex(i).FindPropertyRelative("second");
                    if (v != null) v.intValue = NivelPadrao;
                }
            so.ApplyModifiedPropertiesWithoutUndo();
            QualitySettings.SetQualityLevel(NivelPadrao, true);
        }

        /// <summary>Pós-processamento do pôr do sol: ACES, bloom no reflexo do sol, cor quente e vinheta leve.</summary>
        static void CriarPerfilPos()
        {
            var perfil = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PerfilPos);
            if (!perfil)
            {
                perfil = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(perfil, PerfilPos);
            }

            var tone = Componente<Tonemapping>(perfil);
            tone.mode.Override(TonemappingMode.ACES);

            var bloom = Componente<Bloom>(perfil);
            bloom.threshold.Override(1.1f);
            bloom.intensity.Override(0.45f);
            bloom.scatter.Override(0.72f);
            bloom.tint.Override(new Color(1f, 0.93f, 0.85f));
            bloom.highQualityFiltering.Override(false);

            var cor = Componente<ColorAdjustments>(perfil);
            cor.postExposure.Override(0.25f);
            cor.contrast.Override(14f);
            cor.saturation.Override(6f); // vivo, mas natural: com mais que isso a areia fica laranja

            var branco = Componente<WhiteBalance>(perfil);
            branco.temperature.Override(0f);
            branco.tint.Override(0f);

            var smh = Componente<ShadowsMidtonesHighlights>(perfil);
            smh.shadows.Override(new Vector4(0.94f, 0.97f, 1.08f, 0f)); // sombras levemente azuladas
            smh.highlights.Override(new Vector4(1.06f, 1.0f, 0.92f, 0f)); // luz quente

            var vinheta = Componente<Vignette>(perfil);
            vinheta.intensity.Override(0.22f);
            vinheta.smoothness.Override(0.45f);

            EditorUtility.SetDirty(perfil);
        }

        /// <summary>Desfoque de fundo (gaussiano, barato) só para os closes de cinema; a câmera liga o peso deste volume.</summary>
        static void CriarPerfilCinema()
        {
            var perfil = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PerfilCinema);
            if (!perfil)
            {
                perfil = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(perfil, PerfilCinema);
            }
            var dof = Componente<DepthOfField>(perfil);
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(7f);
            dof.gaussianEnd.Override(26f);
            dof.gaussianMaxRadius.Override(1.5f);
            dof.highQualitySampling.Override(false);
            var vinheta = Componente<Vignette>(perfil);
            vinheta.intensity.Override(0.32f);
            vinheta.smoothness.Override(0.5f);
            EditorUtility.SetDirty(perfil);
        }

        static T Componente<T>(VolumeProfile perfil) where T : VolumeComponent
        {
            if (perfil.TryGet(out T existente)) return existente;
            T c = perfil.Add<T>(true);
            c.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(c, perfil);
            return c;
        }

        // ---------- utilidades de SerializedObject (nomes de campo mudam entre versões do URP: só avisa) ----------

        static void Rel(SerializedProperty q, string nome, float valor)
        {
            SerializedProperty p = q.FindPropertyRelative(nome);
            if (p == null) return;
            if (p.propertyType == SerializedPropertyType.Float) p.floatValue = valor;
            else p.intValue = (int)valor;
        }

        static void Definir(SerializedObject so, string caminho, object valor)
        {
            SerializedProperty p = so.FindProperty(caminho);
            if (p == null) { Debug.LogWarning($"Pé na Areia: campo {caminho} não existe em {so.targetObject.GetType().Name}"); return; }
            switch (valor)
            {
                case bool b: p.boolValue = b; break;
                case int i:
                    if (p.propertyType == SerializedPropertyType.Float) p.floatValue = i;
                    else if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = i != 0;
                    else p.intValue = i;
                    break;
                case float f: p.floatValue = f; break;
                case Vector3 v: p.vector3Value = v; break;
            }
        }
    }
}
