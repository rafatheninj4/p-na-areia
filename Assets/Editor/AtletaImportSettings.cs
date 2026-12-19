using UnityEditor;
using UnityEngine;

namespace PeNaAreia.EditorTools
{
    /// <summary>
    /// Configura automaticamente os FBX de atletas e peÃ§as (Assets/Art/Characters):
    /// esqueleto Humanoid nos corpos base, escala em metros, materiais extraÃ­dos do FBX e sem animaÃ§Ãµes embutidas.
    /// Todas as peÃ§as compartilham o esqueleto "mixamo_unity" gerado por Tools/Blender/gerar_atletas.py.
    /// </summary>
    public class AtletaImportSettings : AssetPostprocessor
    {
        const string Pasta = "Assets/Art/Characters/";

        // Versão 2: reimporta os atletas no URP (materiais URP Lit e recorte por alfa).
        // Versão 3: pele neutra + mapa normal de poros (Tools/Blender/acabar_atletas.py).
        public override uint GetVersion() => 3;

        /// <summary>Texturas "*_normal.png" dos atletas são mapas normais.</summary>
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Pasta) || !assetPath.EndsWith("_normal.png")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.NormalMap;
        }

        /// <summary>Liga o mapa normal da pele (pele_&lt;id&gt;_normal.png, ao lado do FBX) no material do corpo.</summary>
        static void LigarNormalDaPele(Material material, string caminhoFbx)
        {
            string id = System.IO.Path.GetFileNameWithoutExtension(caminhoFbx).Replace("Atleta_", "");
            string pasta = System.IO.Path.ChangeExtension(caminhoFbx, ".fbm");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{pasta}/pele_{id}_normal.png");
            if (!normal) return;
            if (material.HasProperty("_BumpMap"))
            {
                material.SetTexture("_BumpMap", normal);
                material.SetFloat("_BumpScale", 1f);
                material.EnableKeyword("_NORMALMAP");
            }
        }

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Pasta)) return;
            var importer = (ModelImporter)assetImporter;
            importer.globalScale = 1f;
            importer.useFileScale = true;
            // Corpos base viram Humanoid. Cabelos e outras peças ficam Generic: em jogo, os ossos delas
            // são religados ao esqueleto do corpo pelo nome, então não precisam de Avatar próprio.
            bool corpoBase = assetPath.StartsWith(Pasta + "Base/");
            importer.animationType = corpoBase ? ModelImporterAnimationType.Human : ModelImporterAnimationType.Generic;
            importer.avatarSetup = corpoBase ? ModelImporterAvatarSetup.CreateFromThisModel : ModelImporterAvatarSetup.NoAvatar;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.optimizeGameObjects = false;
        }

        /// <summary>
        /// Cabelo, sobrancelha e cílios usam textura com transparência: viram recorte por alfa (URP Lit com Alpha Clipping;
        /// no pipeline antigo, "Cutout" do Standard). Pele e roupa ficam com acabamento acetinado.
        /// </summary>
        void OnPostprocessMaterial(Material material)
        {
            if (!assetPath.StartsWith(Pasta)) return;
            string n = material.name.ToLowerInvariant();
            bool recorte = assetPath.Contains("/Hair/") || n.Contains("eyebrow") || n.Contains("eyelash");
            float brilho = recorte ? 0.25f : n.EndsWith(".body") ? 0.42f : 0.35f;
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", brilho);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", brilho);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            if (n.EndsWith(".body") && assetPath.StartsWith(Pasta + "Base/") && material.HasProperty("_BumpMap") && !material.GetTexture("_BumpMap"))
                LigarNormalDaPele(material, assetPath);
            if (!recorte) return;

            if (material.HasProperty("_AlphaClip"))
            {
                material.SetFloat("_AlphaClip", 1f);
                material.SetFloat("_Cutoff", 0.45f);
                material.SetFloat("_Surface", 0f);
                material.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
                material.EnableKeyword("_ALPHATEST_ON");
                material.SetOverrideTag("RenderType", "TransparentCutout");
                material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                return;
            }
            if (!material.HasProperty("_Mode")) return;
            material.SetFloat("_Mode", 1f);
            material.SetFloat("_Cutoff", 0.45f);
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.EnableKeyword("_ALPHATEST_ON");
            material.DisableKeyword("_ALPHABLEND_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
            material.SetInt("_ZWrite", 1);
            material.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        }
    }
}
