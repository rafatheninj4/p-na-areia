using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace PeNaAreia.EditorTools
{
    /// <summary>
    /// Importa os clipes de animação (Assets/Art/Animacoes, Universal Animation Library do Quaternius, CC0) como Humanoid,
    /// para funcionarem no esqueleto dos nossos atletas, e monta o Animator Controller dos atletas.
    /// </summary>
    public class AnimacoesAtleta : AssetPostprocessor
    {
        public const string Pasta = "Assets/Art/Animacoes/";
        public const string Biblioteca = Pasta + "UAL1_Standard.fbx";
        public const string CaminhoControlador = Pasta + "Atleta.controller";

        // Velocidades (m/s) em que cada clipe de locomoção fica 100%.
        static readonly (string clipe, float velocidade)[] Locomocao =
        {
            ("Idle_Loop", 0f), ("Walk_Loop", 1.4f), ("Jog_Fwd_Loop", 3.6f), ("Sprint_Loop", 6.5f),
        };
        const string ClipeNoAr = "Jump_Loop";
        const string ClipeComemoracao = "Dance_Loop";

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Pasta)) return;
            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.globalScale = 1f;
            importer.useFileScale = true;
        }

        void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(Pasta)) return;
            var importer = (ModelImporter)assetImporter;
            ModelImporterClipAnimation[] clipes = importer.defaultClipAnimations;
            foreach (ModelImporterClipAnimation c in clipes)
            {
                string nome = NomeCurto(c.name);
                c.name = nome;
                c.loopTime = nome.EndsWith("_Loop");
                c.loopPose = c.loopTime;
                // Sem movimento de raiz: quem anda é o CharacterController.
                c.lockRootRotation = true; c.keepOriginalOrientation = true;
                c.lockRootHeightY = true; c.keepOriginalPositionY = true;
                c.lockRootPositionXZ = true; c.keepOriginalPositionXZ = true;
            }
            importer.clipAnimations = clipes;
        }

        static string NomeCurto(string nome)
        {
            int i = nome.LastIndexOf('|');
            return i >= 0 ? nome.Substring(i + 1) : nome;
        }

        static Dictionary<string, AnimationClip> Clipes()
        {
            var d = new Dictionary<string, AnimationClip>();
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(Biblioteca))
                if (o is AnimationClip c && !c.name.StartsWith("__preview__")) d[NomeCurto(c.name)] = c;
            return d;
        }

        [MenuItem("Pé na Areia/Recriar animações dos atletas")]
        static void RecriarMenu() => Controlador(true);

        /// <summary>Animator Controller dos atletas (cria se não existir). Nulo se a biblioteca de clipes não estiver no projeto.</summary>
        public static RuntimeAnimatorController Controlador(bool recriar = false)
        {
            if (!File.Exists(Biblioteca)) { Debug.LogWarning("Pé na Areia: " + Biblioteca + " não encontrado; atletas ficam com animação procedural."); return null; }
            var existente = AssetDatabase.LoadAssetAtPath<AnimatorController>(CaminhoControlador);
            if (existente && !recriar) return existente;
            if (existente) AssetDatabase.DeleteAsset(CaminhoControlador);

            Dictionary<string, AnimationClip> clipes = Clipes();
            foreach (var (nome, _) in Locomocao)
                if (!clipes.ContainsKey(nome)) { Debug.LogWarning("Pé na Areia: clipe " + nome + " não encontrado."); return null; }

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(CaminhoControlador);
            ctrl.AddParameter("Velocidade", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("NoAr", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Comemorar", AnimatorControllerParameterType.Trigger);
            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

            AnimatorState locomocao = ctrl.CreateBlendTreeInController("Locomocao", out BlendTree arvore, 0);
            arvore.blendType = BlendTreeType.Simple1D;
            arvore.blendParameter = "Velocidade";
            arvore.useAutomaticThresholds = false;
            foreach (var (nome, velocidade) in Locomocao) arvore.AddChild(clipes[nome], velocidade);
            sm.defaultState = locomocao;

            if (clipes.TryGetValue(ClipeNoAr, out AnimationClip noArClipe))
            {
                AnimatorState noAr = sm.AddState("NoAr");
                noAr.motion = noArClipe;
                var ida = locomocao.AddTransition(noAr);
                ida.hasExitTime = false; ida.duration = 0.12f;
                ida.AddCondition(AnimatorConditionMode.If, 0f, "NoAr");
                var volta = noAr.AddTransition(locomocao);
                volta.hasExitTime = false; volta.duration = 0.15f;
                volta.AddCondition(AnimatorConditionMode.IfNot, 0f, "NoAr");
            }

            if (clipes.TryGetValue(ClipeComemoracao, out AnimationClip festaClipe))
            {
                AnimatorState festa = sm.AddState("Comemoracao");
                festa.motion = festaClipe;
                var ida = sm.AddAnyStateTransition(festa);
                ida.hasExitTime = false; ida.duration = 0.2f; ida.canTransitionToSelf = false;
                ida.AddCondition(AnimatorConditionMode.If, 0f, "Comemorar");
                var volta = festa.AddTransition(locomocao);
                volta.hasExitTime = true; volta.exitTime = 2f; volta.duration = 0.3f;
            }

            AssetDatabase.SaveAssets();
            Debug.Log("Pé na Areia: Animator dos atletas criado em " + CaminhoControlador);
            return ctrl;
        }
    }
}
