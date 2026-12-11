using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace PeNaAreia.EditorTools
{
    /// <summary>
    /// Importa os clipes de animação (Assets/Art/Animacoes, Universal Animation Library 1 e 2 do Quaternius, CC0) como Humanoid,
    /// para funcionarem no esqueleto dos nossos atletas, e monta o Animator Controller dos atletas.
    /// </summary>
    public class AnimacoesAtleta : AssetPostprocessor
    {
        public const string Pasta = "Assets/Art/Animacoes/";
        public const string Biblioteca = Pasta + "UAL1_Standard.fbx";
        public const string Biblioteca2 = Pasta + "UAL2_Standard.fbx";
        public const string CaminhoControlador = Pasta + "Atleta.controller";

        // Velocidades (m/s) em que cada clipe de locomoção fica 100%.
        static readonly (string clipe, float velocidade)[] Locomocao =
        {
            ("Idle_Loop", 0f), ("Walk_Loop", 1.4f), ("Jog_Fwd_Loop", 3.6f), ("Sprint_Loop", 6.5f),
        };

        // Comemoração depois de um ponto do time (variante sorteada em runtime) e reação de quem perdeu o ponto.
        static readonly string[] Comemoracoes = { "Dance_Loop", "Yes", "Idle_Rail_Call" };
        static readonly string[] Lamentos = { "Idle_No_Loop", "Idle_FoldArms_Loop" };

        // Sobe quando mudar a regra de importação, para o Unity reimportar os clipes.
        public override uint GetVersion() => 2;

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
                c.lockRootRotation = true; c.keepOriginalOrientation = false; // orientação do corpo: o atleta olha para a frente do modelo, não para onde a animação foi gravada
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
            foreach (string biblioteca in new[] { Biblioteca, Biblioteca2 })
            {
                if (!File.Exists(biblioteca)) continue;
                foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(biblioteca))
                    if (o is AnimationClip c && !c.name.StartsWith("__preview__") && c.name != "A_TPose")
                        d[NomeCurto(c.name)] = c;
            }
            return d;
        }

        [MenuItem("Pé na Areia/Recriar animações dos atletas")]
        static void RecriarMenu() => Controlador(true);

        static AnimatorState Estado(AnimatorStateMachine sm, string nome, AnimationClip clipe)
        {
            AnimatorState s = sm.AddState(nome);
            s.motion = clipe;
            return s;
        }

        static AnimatorStateTransition Ir(AnimatorState de, AnimatorState para, float duracao, float saida = -1f)
        {
            AnimatorStateTransition t = de.AddTransition(para);
            t.hasExitTime = saida >= 0f;
            if (saida >= 0f) t.exitTime = saida;
            t.duration = duracao;
            return t;
        }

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
            ctrl.AddParameter("Lamentar", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Variante", AnimatorControllerParameterType.Int);
            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

            AnimatorState locomocao = ctrl.CreateBlendTreeInController("Locomocao", out BlendTree arvore, 0);
            arvore.blendType = BlendTreeType.Simple1D;
            arvore.blendParameter = "Velocidade";
            arvore.useAutomaticThresholds = false;
            foreach (var (nome, velocidade) in Locomocao) arvore.AddChild(clipes[nome], velocidade);
            sm.defaultState = locomocao;

            // Pulo em três tempos: impulso, no ar e aterrissagem (cai de volta na locomoção).
            if (clipes.TryGetValue("Jump_Start", out AnimationClip inicio) && clipes.TryGetValue("Jump_Loop", out AnimationClip noArClipe)
                && clipes.TryGetValue("Jump_Land", out AnimationClip pouso))
            {
                AnimatorState pInicio = Estado(sm, "PuloInicio", inicio);
                AnimatorState noAr = Estado(sm, "NoAr", noArClipe);
                AnimatorState pPouso = Estado(sm, "PuloPouso", pouso);

                AnimatorStateTransition t = Ir(locomocao, pInicio, 0.08f); t.AddCondition(AnimatorConditionMode.If, 0f, "NoAr");
                t = Ir(pPouso, pInicio, 0.08f); t.AddCondition(AnimatorConditionMode.If, 0f, "NoAr");
                t = Ir(pInicio, pPouso, 0.1f); t.AddCondition(AnimatorConditionMode.IfNot, 0f, "NoAr");
                Ir(pInicio, noAr, 0.1f, 0.85f).AddCondition(AnimatorConditionMode.If, 0f, "NoAr");
                t = Ir(noAr, pPouso, 0.08f); t.AddCondition(AnimatorConditionMode.IfNot, 0f, "NoAr");
                Ir(pPouso, locomocao, 0.15f, 0.7f);
            }
            else if (clipes.TryGetValue("Jump_Loop", out AnimationClip so))
            {
                AnimatorState noAr = Estado(sm, "NoAr", so);
                Ir(locomocao, noAr, 0.12f).AddCondition(AnimatorConditionMode.If, 0f, "NoAr");
                Ir(noAr, locomocao, 0.15f).AddCondition(AnimatorConditionMode.IfNot, 0f, "NoAr");
            }

            AdicionarVariantes(sm, locomocao, clipes, Comemoracoes, "Comemoracao", "Comemorar");
            AdicionarVariantes(sm, locomocao, clipes, Lamentos, "Lamento", "Lamentar");

            AssetDatabase.SaveAssets();
            Debug.Log("Pé na Areia: Animator dos atletas criado em " + CaminhoControlador + " (" + clipes.Count + " clipes disponíveis).");
            return ctrl;
        }

        /// <summary>Um estado por clipe, escolhido pelo parâmetro inteiro "Variante" quando o gatilho dispara.</summary>
        static void AdicionarVariantes(AnimatorStateMachine sm, AnimatorState volta, Dictionary<string, AnimationClip> clipes,
            string[] nomes, string prefixo, string gatilho)
        {
            int k = 0;
            foreach (string nome in nomes)
            {
                if (!clipes.TryGetValue(nome, out AnimationClip clipe)) { Debug.LogWarning("Pé na Areia: clipe " + nome + " não encontrado."); continue; }
                AnimatorState estado = Estado(sm, prefixo + "_" + nome, clipe);
                var ida = sm.AddAnyStateTransition(estado);
                ida.hasExitTime = false; ida.duration = 0.2f; ida.canTransitionToSelf = false;
                ida.AddCondition(AnimatorConditionMode.If, 0f, gatilho);
                ida.AddCondition(AnimatorConditionMode.Equals, k, "Variante");
                // Clipes em loop saem depois de 2 voltas; os de uma tocada só, ao terminar.
                Ir(estado, volta, 0.3f, nome.EndsWith("_Loop") ? 2f : 0.92f);
                k++;
            }
        }
    }
}
