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
    }
}
