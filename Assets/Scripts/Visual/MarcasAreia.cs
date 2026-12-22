using PeNaAreia.Core;
using PeNaAreia.Gameplay;
using UnityEngine;

namespace PeNaAreia.Visual
{
    /// <summary>
    /// Pegadas dos atletas e covas da bola na areia da quadra. As marcas vão para um mapa de altura (RenderTexture)
    /// que o shader PeNaAreia/Areia lê para sombrear; elas somem devagar, como areia fofa que desmancha.
    /// Só visual: não muda a física nem a jogabilidade.
    /// </summary>
    [DefaultExecutionOrder(100)] // depois de AtletaAnimacao: usa a posição final dos pés
    public class MarcasAreia : MonoBehaviour
    {
        public BallBody bola;
        public AthleteController[] atletas;
        [Tooltip("Solta areia dos pés de quem corre (opcional)")] public EfeitosAreia efeitos;
        [Tooltip("Shader Hidden/PeNaAreia/Carimbo")] public Shader carimbo;
        public Texture2D marcaPe, marcaBola;
        [Tooltip("Largura (x) e profundidade (z) da área marcada, centrada na quadra (m)")] public Vector2 area = new Vector2(24f, 14f);
        public int resolucao = 2048;
        [Tooltip("Tempo para uma marca quase sumir (s)")] public float duracao = 45f;

        static readonly int IdTex = Shader.PropertyToID("_PNA_MarcasTex");
        static readonly int IdArea = Shader.PropertyToID("_PNA_MarcasArea");
        static readonly int IdPasso = Shader.PropertyToID("_PNA_MarcasPasso");
        const float AlturaMarca = 0.05f, IntervaloDesgaste = 0.5f;

        class Pe
        {
            public AthleteController atleta;
            public Transform tornozelo, dedos;
            public bool direito, pisando;
            public Vector3 anterior;
        }

        RenderTexture mapa;
        Material material;
        Pe[] pes;
        float relogioDesgaste;
        bool[] noChao;

        public RenderTexture Mapa => mapa;

        void Awake()
        {
            if (!bola) bola = FindAnyObjectByType<BallBody>();
            if (atletas == null || atletas.Length == 0) atletas = FindObjectsByType<AthleteController>();
            noChao = new bool[atletas.Length];
            for (int i = 0; i < noChao.Length; i++) noChao[i] = true;
        }

        void OnEnable()
        {
            if (!carimbo || !carimbo.isSupported) { enabled = false; return; }
            material = new Material(carimbo) { hideFlags = HideFlags.HideAndDontSave };
            int h = Mathf.RoundToInt(resolucao * area.y / area.x);
            mapa = new RenderTexture(resolucao, h, 0, RenderTextureFormat.RHalf, RenderTextureReadWrite.Linear)
            { name = "MarcasAreia", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = false };
            mapa.Create();
            RenderTexture antes = RenderTexture.active;
            RenderTexture.active = mapa;
            GL.Clear(false, true, Color.clear);
            RenderTexture.active = antes;

            Shader.SetGlobalTexture(IdTex, mapa);
            Shader.SetGlobalVector(IdArea, new Vector4(-area.x / 2f, -area.y / 2f, 1f / area.x, 1f / area.y));
            Shader.SetGlobalVector(IdPasso, new Vector4(1f / mapa.width, 1f / mapa.height, area.x / mapa.width, area.y / mapa.height));
            QuadraJaUsada();
            if (bola) bola.BallEventRaised += AoEventoDaBola;
        }

        void OnDisable()
        {
            if (bola) bola.BallEventRaised -= AoEventoDaBola;
            Shader.SetGlobalVector(IdArea, Vector4.zero);
            if (mapa) { mapa.Release(); Destroy(mapa); }
            if (material) Destroy(material);
            mapa = null;
            pes = null;
        }

        /// <summary>A partida começa com a areia já pisada.</summary>
        void QuadraJaUsada()
        {
            var rng = new System.Random(3);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
            for (int trilha = 0; trilha < 34; trilha++)
            {
                Vector2 p = new Vector2(R(-10f, 10f), R(-5.5f, 5.5f));
                float ang = R(0f, 360f), forca = R(0.3f, 0.8f);
                for (int k = 0; k < 6; k++)
                {
                    Vector3 f = Quaternion.Euler(0f, ang, 0f) * Vector3.forward, l = Quaternion.Euler(0f, ang, 0f) * Vector3.right;
                    bool dir = k % 2 == 0;
                    Carimbar(marcaPe, new Vector3(p.x, 0f, p.y) + f * (k * 0.7f) + l * (dir ? 0.09f : -0.09f), ang, 0.44f, !dir, forca);
                    ang += R(-9f, 9f);
                }
            }
        }

        void AoEventoDaBola(BallEvent ev, Vector3 posicao)
        {
            if ((ev & BallEvent.HitGround) != 0) Carimbar(marcaBola, posicao, Random.Range(0f, 360f), 0.6f, false, 1f);
        }

        void LateUpdate()
        {
            if (!mapa) return;
            if (pes == null || pes.Length != atletas.Length * 2 || !pes[0].tornozelo) AcharPes();
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);

            foreach (Pe p in pes)
            {
                if (p == null || !p.tornozelo || !p.atleta) continue;
                Vector3 pos = p.tornozelo.position;
                float altura = pos.y - p.atleta.transform.position.y;
                float velocidade = (pos - p.anterior).magnitude / dt;
                p.anterior = pos;
                if (p.pisando) { if (altura > 0.17f || velocidade > 2.5f) p.pisando = false; continue; }
                if (altura > 0.135f || velocidade > 1.3f || !p.atleta.IsGrounded) continue;

                p.pisando = true;
                Vector3 frente = p.dedos ? p.dedos.position - pos : p.atleta.transform.forward;
                frente.y = 0f;
                float ang = Mathf.Atan2(frente.x, frente.z) * Mathf.Rad2Deg;
                Vector3 centro = pos + frente.normalized * 0.06f;
                Carimbar(marcaPe, centro, ang, 0.44f, !p.direito, 1f);
                if (efeitos) efeitos.Pisada(centro, p.atleta);
            }

            // Aterrissagem de pulo: marca mais funda e larga.
            for (int i = 0; i < atletas.Length; i++)
            {
                if (!atletas[i]) continue;
                bool chao = atletas[i].IsGrounded;
                if (chao && !noChao[i]) Carimbar(marcaBola, atletas[i].transform.position, Random.Range(0f, 360f), 0.85f, false, 0.8f);
                noChao[i] = chao;
            }

            relogioDesgaste += dt;
            if (relogioDesgaste >= IntervaloDesgaste)
            {
                // A cada meio segundo tudo volta um pouquinho para o plano.
                Desenhar(Texture2D.grayTexture, new Rect(0f, 0f, 1f, 1f), 0f, false, 1f - Mathf.Exp(-3f * relogioDesgaste / Mathf.Max(1f, duracao)), 0f);
                relogioDesgaste = 0f;
            }
        }

        void AcharPes()
        {
            pes = new Pe[atletas.Length * 2];
            for (int i = 0; i < atletas.Length; i++)
                for (int k = 0; k < 2; k++)
                {
                    var p = pes[i * 2 + k] = new Pe { atleta = atletas[i], direito = k == 1 };
                    Animator a = atletas[i] ? atletas[i].GetComponent<AtletaVisual>()?.Animator : null;
                    if (!a || !a.isHuman) continue;
                    p.tornozelo = a.GetBoneTransform(k == 1 ? HumanBodyBones.RightFoot : HumanBodyBones.LeftFoot);
                    p.dedos = a.GetBoneTransform(k == 1 ? HumanBodyBones.RightToes : HumanBodyBones.LeftToes);
                    if (p.tornozelo) p.anterior = p.tornozelo.position;
                }
        }

        /// <summary>Marca a areia no ponto do mundo. angulo: graus em volta de y (0 = +z).</summary>
        public void Carimbar(Texture2D marca, Vector3 ponto, float angulo, float tamanho, bool espelhar, float forca)
        {
            if (!mapa || !marca) return;
            float u = ponto.x / area.x + 0.5f, v = ponto.z / area.y + 0.5f;
            Desenhar(marca, new Rect(u, v, tamanho / area.x, tamanho / area.y), angulo, espelhar, forca, AlturaMarca);
        }

        void Desenhar(Texture tex, Rect r, float angulo, bool espelhar, float forca, float altura)
        {
            material.mainTexture = tex;
            material.SetFloat("_Altura", altura);
            material.SetFloat("_Forca", Mathf.Clamp01(forca));
            RenderTexture antes = RenderTexture.active;
            RenderTexture.active = mapa;
            GL.PushMatrix();
            GL.LoadOrtho();
            material.SetPass(0);
            GL.Begin(GL.QUADS);
            if (altura == 0f)
            {
                GL.TexCoord2(0f, 0f); GL.Vertex3(0f, 0f, 0f); GL.TexCoord2(0f, 1f); GL.Vertex3(0f, 1f, 0f);
                GL.TexCoord2(1f, 1f); GL.Vertex3(1f, 1f, 0f); GL.TexCoord2(1f, 0f); GL.Vertex3(1f, 0f, 0f);
            }
            else
            {
                float a = angulo * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
                Canto(-0.5f, -0.5f); Canto(-0.5f, 0.5f); Canto(0.5f, 0.5f); Canto(0.5f, -0.5f);
                void Canto(float x, float z)
                {
                    GL.TexCoord2(espelhar ? 0.5f - x : 0.5f + x, 0.5f + z);
                    // giro em volta de y no plano (x, z): direita = (c, -s), frente = (s, c)
                    GL.Vertex3(r.x + (x * c + z * s) * r.width, r.y + (-x * s + z * c) * r.height, 0f);
                }
            }
            GL.End();
            GL.PopMatrix();
            RenderTexture.active = antes;
        }
    }
}
