using UnityEditor;
using UnityEngine;

namespace PeNaAreia.EditorTools
{
    /// <summary>
    /// Configura automaticamente os FBX de atletas e peças (Assets/Art/Characters):
    /// esqueleto Humanoid nos corpos base, escala em metros, materiais extraídos do FBX e sem animações embutidas.
    /// Todas as peças compartilham o esqueleto "mixamo_unity" gerado por Tools/Blender/gerar_atletas.py.
    /// </summary>
    public class AtletaImportSettings : AssetPostprocessor
    {
        const string Pasta = "Assets/Art/Characters/";
        const float CorteCabelo = 0.38f;

        // Versão 2: reimporta os atletas no URP (materiais URP Lit e recorte por alfa).
        // Versão 3: pele neutra + mapa normal de poros (Tools/Blender/acabar_atletas.py).
        // Versão 4: brilho da pele (suor e areia), trama do tecido, detalhes brancos e textura dos cabelos achada pelo nome.
        // Versão 6: atletas prontos do gerador 3D (Base/Piloto_*), com cor e relevo próprios.
        // Versão 7: máscara da cor do time nos atletas prontos.
        public override uint GetVersion() => 7;

        /// <summary>Texturas "*_normal.png" dos atletas são mapas normais.</summary>
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Pasta)) return;
            var importer = (TextureImporter)assetImporter;
            if (assetPath.EndsWith("_normal.png")) importer.textureType = TextureImporterType.NormalMap;
            if (assetPath.EndsWith("_mascara.png")) importer.sRGBTexture = false;
            if (assetPath.EndsWith("_brilho.png")) importer.sRGBTexture = false;   // alfa = lisura, não é cor
            if (assetPath.StartsWith(Pasta + "Hair/"))
            {
                importer.alphaIsTransparency = true;
                importer.mipMapsPreserveCoverage = true;   // sem isso as mechas somem ou serrilham de longe
                importer.alphaTestReferenceValue = CorteCabelo;
                importer.anisoLevel = 4;
            }
        }

        /// <summary>Carrega uma textura garantindo que ela seja importada antes deste modelo.</summary>
        Texture2D Textura(string caminho)
        {
            if (!System.IO.File.Exists(caminho)) return null;
            context.DependsOnArtifact(caminho);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(caminho);
        }

        /// <summary>A base do cabelo aponta para um caminho que só existe na nuvem: usa a textura da pasta .fbm ao lado do FBX.</summary>
        void LigarTexturaDoCabelo(Material material)
        {
            if (!material.HasProperty("_BaseMap") || material.GetTexture("_BaseMap")) return;
            string pasta = System.IO.Path.ChangeExtension(assetPath, ".fbm");
            if (!System.IO.Directory.Exists(pasta)) return;
            foreach (string arquivo in System.IO.Directory.GetFiles(pasta, "*_diffuse.png"))
            {
                Texture2D t = Textura(arquivo.Replace('\\', '/'));
                if (!t) continue;
                material.SetTexture("_BaseMap", t);
                material.SetColor("_BaseColor", Color.white);
                return;
            }
        }

        /// <summary>Trama fina do pano no uniforme. As UVs vêm em metros, uma repetição a cada 10 cm.</summary>
        void LigarTrama(Material material)
        {
            Texture2D trama = Textura(Pasta + "Base/tecido_normal.png");
            if (!trama || !material.HasProperty("_BumpMap")) return;
            material.SetTexture("_BumpMap", trama);
            material.SetFloat("_BumpScale", 0.55f);
            material.EnableKeyword("_NORMALMAP");
        }

        /// <summary>Liga os mapas da pele (pele_&lt;id&gt;_normal.png e _brilho.png, ao lado do FBX) no material do corpo.</summary>
        void LigarMapasDaPele(Material material, string caminhoFbx)
        {
            string id = System.IO.Path.GetFileNameWithoutExtension(caminhoFbx).Replace("Atleta_", "");
            string pasta = System.IO.Path.ChangeExtension(caminhoFbx, ".fbm");
            var normal = Textura($"{pasta}/pele_{id}_normal.png");
            if (normal && material.HasProperty("_BumpMap"))
            {
                material.SetTexture("_BumpMap", normal);
                material.SetFloat("_BumpScale", 0.6f);
                material.EnableKeyword("_NORMALMAP");
            }
            Texture2D brilho = Textura($"{pasta}/pele_{id}_brilho.png");
            if (brilho && material.HasProperty("_MetallicGlossMap"))
            {
                material.SetTexture("_MetallicGlossMap", brilho);
                material.SetFloat("_Smoothness", 1f);      // multiplica o alfa do mapa
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
        }

        /// <summary>Atletas prontos: cada material usa &lt;material&gt;_cor.png e &lt;material&gt;_normal.png da pasta .fbm ao lado do FBX.</summary>
        void LigarTexturasDoAtletaPronto(Material material)
        {
            string pasta = System.IO.Path.ChangeExtension(assetPath, ".fbm");
            Texture2D cor = Textura($"{pasta}/{material.name}_cor.png");
            Texture2D normal = Textura($"{pasta}/{material.name}_normal.png");
            if (cor && material.HasProperty("_BaseMap"))
            {
                material.SetTexture("_BaseMap", cor);
                material.SetColor("_BaseColor", Color.white);
            }
            if (!normal || !material.HasProperty("_BumpMap")) return;
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", 1f);
            material.EnableKeyword("_NORMALMAP");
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
            float brilho = recorte ? 0.25f : n.EndsWith(".body") ? 0.42f : n.StartsWith("uniforme") || n.StartsWith("detalhe") ? 0.18f : 0.35f;
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", brilho);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", brilho);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            if (n.EndsWith(".body") && assetPath.StartsWith(Pasta + "Base/"))
                LigarMapasDaPele(material, assetPath);
            if (n.StartsWith("uniforme") || n.StartsWith("detalhe")) LigarTrama(material);
            if (assetPath.Contains("/Hair/")) LigarTexturaDoCabelo(material);
            if (assetPath.StartsWith(Pasta + "Base/Piloto_")) LigarTexturasDoAtletaPronto(material);
            if (!recorte) return;

            if (material.HasProperty("_AlphaClip"))
            {
                material.SetFloat("_AlphaClip", 1f);
                material.SetFloat("_Cutoff", CorteCabelo);
                material.SetFloat("_AlphaToMask", 1f);   // com MSAA (nível Alto) as pontas dos fios ficam suaves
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
