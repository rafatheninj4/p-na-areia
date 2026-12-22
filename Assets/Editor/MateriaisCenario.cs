using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PeNaAreia.EditorTools
{
    /// <summary>
    /// Materiais e modelos do cenário. Os FBX (Assets/Art/Ambiente/Modelos) saem de Tools/Blender/ambiente/modelos.py e cada parte
    /// traz o nome do material; a aparência de cada nome está em Modelos/materiais.json, a mesma lista que a prévia do Blender usa.
    /// </summary>
    public static class MateriaisCenario
    {
        public const string PastaModelos = "Assets/Art/Ambiente/Modelos";
        const string Lista = PastaModelos + "/materiais.json", PastaMateriais = "Assets/Materials/Praia/Cenario";

        [Serializable] class Item
        {
            public string nome, tex, normal, texEmissao;
            public float[] cor, emissao;
            public float forca, liso, metal, recorte, alfa;
            public bool dupla, noite;
        }
        [Serializable] class Itens { public Item[] itens; }

        static Dictionary<string, Material> prontos;
        /// <summary>Materiais que acendem à noite (janelas, lâmpadas) e a cor deles acesos.</summary>
        public static readonly List<(Material material, Color cor)> Noturnos = new List<(Material, Color)>();

        /// <summary>Cria ou atualiza todos os materiais da lista. Chame uma vez por geração de cena.</summary>
        public static void Atualizar()
        {
            prontos = new Dictionary<string, Material>();
            Noturnos.Clear();
            if (!File.Exists(Lista)) { Debug.LogWarning("Pé na Areia: " + Lista + " não encontrado."); return; }
            foreach (Item i in JsonUtility.FromJson<Itens>(File.ReadAllText(Lista)).itens) prontos[i.nome] = Criar(i);
        }

        public static Material Pegar(string nome)
        {
            if (prontos == null) Atualizar();
            if (prontos.TryGetValue(nome, out Material m)) return m;
            Debug.LogWarning("Pé na Areia: material de cenário desconhecido: " + nome);
            return prontos[nome] = MateriaisURP.Material($"{PastaMateriais}/{nome}.mat", Color.gray);
        }

        /// <summary>Cópia de um material da lista com outra cor (lonas, pintura de carro).</summary>
        public static Material Tingido(string nome, string sufixo, Color cor)
        {
            string chave = nome + "_" + sufixo;
            if (prontos == null) Atualizar();
            if (prontos.TryGetValue(chave, out Material m) && m) return m;
            string caminho = $"{PastaMateriais}/{chave}.mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(caminho);
            if (!m) { m = new Material(Pegar(nome)); AssetDatabase.CreateAsset(m, caminho); }
            else m.CopyPropertiesFromMaterial(Pegar(nome));
            MateriaisURP.Cor(m, cor);
            EditorUtility.SetDirty(m);
            return prontos[chave] = m;
        }

        static Material Criar(Item i)
        {
            Color cor = Vetor(i.cor, i.alfa);
            Material m = MateriaisURP.Material($"{PastaMateriais}/{i.nome}.mat", cor, i.liso, i.metal);
            m.enableInstancing = true;
            m.SetTexture("_BaseMap", Textura(i.tex));
            Texture2D normal = Textura(i.normal);
            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_BumpScale", i.forca);
            if (normal) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");
            if (i.dupla) m.SetFloat("_Cull", (float)CullMode.Off);
            if (i.recorte > 0f) MateriaisURP.Recorte(m, i.recorte);
            if (i.alfa < 1f)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            if (i.noite)
            {
                Color aceso = Vetor(i.emissao, 1f);
                MateriaisURP.Emissao(m, Color.black);
                m.SetTexture("_EmissionMap", Textura(i.texEmissao));
                Noturnos.Add((m, aceso));
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static Color Vetor(float[] v, float a) => v != null && v.Length > 2 ? new Color(v[0], v[1], v[2], a) : new Color(1f, 1f, 1f, a);

        public static Texture2D Textura(string arquivo) =>
            string.IsNullOrEmpty(arquivo) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(MateriaisURP.PastaTexturas + "/" + arquivo);

        /// <summary>
        /// Põe um modelo na cena com os materiais certos. troca: nome do material no modelo → material a usar no lugar.
        /// Devolve nulo se o FBX não existir.
        /// </summary>
        public static GameObject Modelo(string nome, Transform pai, Vector3 posicao, float giro = 0f, float escala = 1f,
            bool estatico = true, bool sombra = true, Dictionary<string, Material> troca = null)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{PastaModelos}/{nome}.fbx");
            if (!fbx) { Debug.LogWarning("Pé na Areia: modelo " + nome + " não encontrado em " + PastaModelos); return null; }
            // Um objeto vazio por fora: a rotação que o FBX traz não atrapalha o giro pedido.
            var raiz = new GameObject(nome);
            raiz.transform.SetParent(pai, false);
            GameObject go = UnityEngine.Object.Instantiate(fbx, raiz.transform, false);
            go.name = "Malha";
            foreach (Renderer r in raiz.GetComponentsInChildren<Renderer>())
            {
                Material[] mats = r.sharedMaterials;
                for (int k = 0; k < mats.Length; k++)
                {
                    string n = mats[k] ? mats[k].name : "";
                    mats[k] = troca != null && troca.TryGetValue(n, out Material outro) ? outro : Pegar(n);
                }
                r.sharedMaterials = mats;
                r.shadowCastingMode = sombra ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
            raiz.transform.localPosition = posicao;
            raiz.transform.localRotation = Quaternion.Euler(0f, giro, 0f);
            raiz.transform.localScale = Vector3.one * escala;
            if (estatico) foreach (Transform t in raiz.GetComponentsInChildren<Transform>()) MarcarEstatico(t.gameObject);
            return raiz;
        }

        /// <summary>
        /// Parado para o batching e as sondas de reflexo, mas fora do bake de luz: a cena não usa lightmaps e, com o cenário
        /// inteiro marcado como ContributeGI, o Lightmapping.Bake() não terminava.
        /// </summary>
        public static void MarcarEstatico(GameObject go) =>
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic |
                                                       StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
    }

    /// <summary>Regras de importação dos modelos e das texturas do cenário.</summary>
    public class ImportacaoCenario : AssetPostprocessor
    {
        public override uint GetVersion() => 1;

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(MateriaisCenario.PastaModelos)) return;
            var imp = (ModelImporter)assetImporter;
            imp.animationType = ModelImporterAnimationType.None;
            imp.importAnimation = false;
            imp.importCameras = false;
            imp.importLights = false;
            imp.importBlendShapes = false;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; // só pelos nomes
            imp.importNormals = ModelImporterNormals.Import;
            imp.importTangents = ModelImporterTangents.CalculateMikk;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(MateriaisURP.PastaTexturas)) return;
            var imp = (TextureImporter)assetImporter;
            string nome = Path.GetFileNameWithoutExtension(assetPath);
            imp.mipmapEnabled = true;
            imp.wrapMode = nome.StartsWith("Bola") || nome.StartsWith("Folha") || nome.StartsWith("Marca") || nome.StartsWith("Morro") || nome == "Poeira"
                ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            if (nome.EndsWith("Normal")) imp.textureType = TextureImporterType.NormalMap;
            if (nome.StartsWith("Areia") || nome.StartsWith("Calcadao") || nome.StartsWith("Asfalto") || nome.StartsWith("Madeira")) imp.anisoLevel = 8;
            if (nome == "FolhaCor" || nome == "RedeMalha")
            {
                imp.alphaIsTransparency = true;
                imp.mipMapsPreserveCoverage = true;
                imp.alphaTestReferenceValue = nome == "RedeMalha" ? 0.35f : 0.4f;
                imp.anisoLevel = 4;
            }
            if (nome.StartsWith("Marca")) { imp.sRGBTexture = false; imp.textureCompression = TextureImporterCompression.Uncompressed; }
        }
    }
}
