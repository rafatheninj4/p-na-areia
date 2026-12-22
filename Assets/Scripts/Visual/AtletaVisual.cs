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
        static readonly int MapaBaseId = Shader.PropertyToID("_BaseMap");
        AparenciaAtleta montada;
        Color corMontada;
        bool montado;
        readonly List<RenderTexture> pinturas = new List<RenderTexture>();

        void Awake() => Montar();

        void Update()
        {
            if (!montado || !aparencia.Equals(montada)) Montar();
            else if (corMontada != corUniforme || pinturas.Exists(p => !p || !p.IsCreated())) AplicarCores();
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
            PintarAtletaPronto();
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

        void OnDestroy() => SoltarPinturas();

        void SoltarPinturas()
        {
            foreach (RenderTexture p in pinturas)
            {
                if (!p) continue;
                p.Release();
                Apagar(p);
            }
            pinturas.Clear();
        }

        /// <summary>
        /// Atletas prontos têm roupa, pele e cabelo nas mesmas texturas. As máscaras dizem o que é cada coisa: o tecido principal
        /// recebe a cor da dupla, a onda recebe a cor de detalhe e a pele recebe o tom escolhido, mantendo dobras e sombras.
        /// </summary>
        void PintarAtletaPronto()
        {
            SoltarPinturas();
            CatalogoAtletas.Cabelo item = catalogo ? catalogo.BuscarCabelo(aparencia.cabelo) : null;
            if (item == null || !item.AtletaPronto(aparencia.corpo) || !catalogo.shaderUniforme) return;
            Texture2D[] mascaras = item.Mascaras(aparencia.corpo);
            if (mascaras == null || mascaras.Length == 0) return;

            var pintor = new Material(catalogo.shaderUniforme);
            pintor.SetColor("_CorPrincipal", corUniforme);
            pintor.SetColor("_CorDetalhe", CorDetalhe(corUniforme));
            pintor.SetVector("_TomPele", FatorDaPele(aparencia.tomPele));
            foreach (Renderer r in Modelo.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!mats[i] || !mats[i].HasProperty(MapaBaseId)) continue;
                    Texture original = mats[i].GetTexture(MapaBaseId);
                    Texture2D mascara = System.Array.Find(mascaras, m => m && m.name.StartsWith(mats[i].name.Split(' ')[0] + "_"));
                    if (!original || !mascara) continue;
                    var bloco = new MaterialPropertyBlock();
                    r.GetPropertyBlock(bloco, i);
                    bloco.SetTexture(MapaBaseId, Pintar(pintor, original, mascara));
                    r.SetPropertyBlock(bloco, i);
                }
            }
            Apagar(pintor);
        }

        RenderTexture Pintar(Material pintor, Texture original, Texture2D mascara)
        {
            var pintura = new RenderTexture(original.width, original.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                name = "Pintura_" + original.name, useMipMap = true, autoGenerateMips = true, anisoLevel = 4, filterMode = FilterMode.Trilinear,
            };
            pintor.SetTexture("_Mascara", mascara);
            RenderTexture ativa = RenderTexture.active;
            Graphics.Blit(original, pintura, pintor);
            RenderTexture.active = ativa;
            pinturas.Add(pintura);
            return pintura;
        }

        /// <summary>Tom de pele (índice em TonsDePele) com que as texturas dos atletas prontos foram pintadas.</summary>
        public const byte TomDoAtletaPronto = 3;

        /// <summary>Quanto multiplicar a pele pintada (em luz linear) para ela chegar ao tom pedido.</summary>
        static Vector4 FatorDaPele(byte tom)
        {
            Color alvo = Hex(TonsDePele.Multiplicadores[Mathf.Clamp(tom, 0, TonsDePele.Quantidade - 1)]).linear;
            Color pintado = Hex(TonsDePele.Multiplicadores[TomDoAtletaPronto]).linear;
            return new Vector4(alvo.r / pintado.r, alvo.g / pintado.g, alvo.b / pintado.b, 1f);
        }

        /// <summary>Detalhe que combina com a dupla: laranja sobre cores frias, dourado sobre cores quentes.</summary>
        static Color CorDetalhe(Color time) => time.r > time.b ? new Color(1f, 0.78f, 0.25f) : new Color(1f, 0.5f, 0.16f);

        /// <summary>Cor média das texturas de cabelo (COR_MEDIA em Tools/Blender/gerar_cabelos.py).</summary>
        static readonly Color CorMediaCabelo = new Color(66f / 255f, 45f / 255f, 32f / 255f);

        /// <summary>A textura já é castanha e a cor multiplica: divide pela média para o cabelo sair na cor pedida, até loiro.</summary>
        static Color TingirCabelo(Color c) => new Color(c.r / CorMediaCabelo.r, c.g / CorMediaCabelo.g, c.b / CorMediaCabelo.b, 1f);

        static Color Hex(uint rgb) => new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);
    }
}
