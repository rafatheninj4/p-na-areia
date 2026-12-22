using System.Collections.Generic;
using PeNaAreia.Core;
using PeNaAreia.Gameplay;
using UnityEngine;

namespace PeNaAreia.Visual
{
    /// <summary>
    /// Monta o visual do atleta a partir de uma AparenciaAtleta: corpo base, cabelo (religado ao esqueleto do corpo),
    /// tom de pele e cor do uniforme da dupla. Fica no mesmo objeto do AthleteController e não mexe na jogabilidade.
    /// </summary>
    [DisallowMultipleComponent]
    public class AtletaVisual : MonoBehaviour
    {
        public CatalogoAtletas catalogo;
        public AparenciaAtleta aparencia = new AparenciaAtleta(CorpoBase.Masculino, 1);
        [Tooltip("Cor principal do uniforme (normalmente a cor da dupla)")]
        public Color corUniforme = new Color(0.2f, 0.45f, 0.95f);
        [Tooltip("Objetos de marcação (cápsula antiga) escondidos quando o modelo carrega")]
        public GameObject[] esconderAoMontar;

        public Animator Animator { get; private set; }
        public Transform Modelo { get; private set; }

        static readonly int CorId = Shader.PropertyToID("_Color");      // shader Standard (pipeline antigo)
        static readonly int CorBaseId = Shader.PropertyToID("_BaseColor"); // URP Lit
        AparenciaAtleta montada;
        Color corMontada;
        bool montado;

        void Awake() => Montar();

        void Update()
        {
            if (!montado || !aparencia.Equals(montada)) Montar();
            else if (corMontada != corUniforme) AplicarCores();
        }

        /// <summary>Remonta o atleta. Chame depois de trocar a aparência (menu de personalização, online).</summary>
        public void Montar()
        {
            montado = true;
            montada = aparencia;
            if (!catalogo) return;
            CatalogoAtletas.Cabelo cabelo = catalogo.BuscarCabelo(aparencia.cabelo);
            GameObject atletaPronto = cabelo?.AtletaPronto(aparencia.corpo);
            GameObject prefabCorpo = atletaPronto ? atletaPronto : catalogo.ModeloDoCorpo(aparencia.corpo);
            if (!prefabCorpo) return;

            if (Modelo) Apagar(Modelo.gameObject);
            Modelo = Instantiate(prefabCorpo, transform).transform;
            Modelo.name = "Modelo";
            Modelo.localPosition = Vector3.zero;
            Modelo.localRotation = Quaternion.identity;
            Animator = Modelo.GetComponentInChildren<Animator>();
            if (Animator) Animator.applyRootMotion = false;
            AlinharFrente();

            GameObject prefabCabelo = atletaPronto ? null : cabelo?.Para(aparencia.corpo);
            if (prefabCabelo) VestirCabelo(prefabCabelo);

            if (esconderAoMontar != null)
                foreach (GameObject go in esconderAoMontar) if (go) go.SetActive(false);

            AplicarCores();
            var anim = GetComponent<AtletaAnimacao>();
            if (anim) anim.Reiniciar();
        }

        /// <summary>Gira o modelo para olhar para a frente do atleta, descobrindo a frente pelos quadris.</summary>
        public void AlinharFrente()
        {
            if (!Animator || !Animator.isHuman) return;
            Transform l = Animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            Transform r = Animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            if (!l || !r) return;
            Vector3 direita = r.position - l.position;
            direita.y = 0f;
            if (direita.sqrMagnitude < 1e-6f) return;
            Vector3 frenteModelo = Vector3.Cross(direita.normalized, Vector3.up);
            Modelo.rotation = Quaternion.FromToRotation(frenteModelo, transform.forward) * Modelo.rotation;
        }

        void VestirCabelo(GameObject prefab)
        {
            var ossos = new Dictionary<string, Transform>();
            foreach (Transform t in Modelo.GetComponentsInChildren<Transform>(true))
                if (!ossos.ContainsKey(t.name)) ossos.Add(t.name, t);

            GameObject temp = Instantiate(prefab);
            foreach (SkinnedMeshRenderer smr in temp.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var novos = new Transform[smr.bones.Length];
                for (int i = 0; i < novos.Length; i++)
                    novos[i] = smr.bones[i] && ossos.TryGetValue(smr.bones[i].name, out Transform o) ? o : null;
                if (smr.rootBone && ossos.TryGetValue(smr.rootBone.name, out Transform raiz)) smr.rootBone = raiz;
                smr.bones = novos;
                smr.transform.SetParent(Modelo, false);
                smr.transform.localPosition = Vector3.zero;
                smr.transform.localRotation = Quaternion.identity;
                smr.gameObject.name = "Cabelo";
                smr.updateWhenOffscreen = true;
            }
            Apagar(temp);
        }

        static void Apagar(Object o)
        {
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }

        void AplicarCores()
        {
            corMontada = corUniforme;
            if (!Modelo) return;
            Color pele = Hex(TonsDePele.Multiplicadores[Mathf.Clamp(aparencia.tomPele, 0, TonsDePele.Quantidade - 1)]);
            foreach (Renderer r in Modelo.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!mats[i]) continue;
                    string n = mats[i].name;
                    Color? cor = null;
                    if (n.StartsWith("Uniforme")) cor = corUniforme;
                    else if (n.EndsWith(".body")) cor = pele;
                    else if (r.name == "Cabelo" && aparencia.corCabelo != 0) cor = TingirCabelo(Hex(aparencia.corCabelo));
                    if (cor == null) continue;
                    var bloco = new MaterialPropertyBlock();
                    r.GetPropertyBlock(bloco, i);
                    bloco.SetColor(CorId, cor.Value);
                    bloco.SetColor(CorBaseId, cor.Value);
                    r.SetPropertyBlock(bloco, i);
                }
                if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = true;
            }
        }

        /// <summary>Cor média das texturas de cabelo (COR_MEDIA em Tools/Blender/gerar_cabelos.py).</summary>
        static readonly Color CorMediaCabelo = new Color(66f / 255f, 45f / 255f, 32f / 255f);

        /// <summary>A textura já é castanha e a cor multiplica: divide pela média para o cabelo sair na cor pedida, até loiro.</summary>
        static Color TingirCabelo(Color c) => new Color(c.r / CorMediaCabelo.r, c.g / CorMediaCabelo.g, c.b / CorMediaCabelo.b, 1f);

        static Color Hex(uint rgb) => new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);
    }
}
