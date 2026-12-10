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

        /// <summary>Cabelo, sobrancelha e cílios usam textura com transparência: viram "Cutout" no shader Standard.</summary>
        void OnPostprocessMaterial(Material material)
        {
            if (!assetPath.StartsWith(Pasta)) return;
            string n = material.name.ToLowerInvariant();
            bool recorte = assetPath.Contains("/Hair/") || n.Contains("eyebrow") || n.Contains("eyelash");
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", recorte ? 0.25f : 0.35f);
            if (!recorte || !material.HasProperty("_Mode")) return;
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
