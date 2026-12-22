using System.Collections.Generic;
using PeNaAreia.Core;
using PeNaAreia.Gameplay;
using UnityEngine;

namespace PeNaAreia.Visual
{
    /// <summary>
    /// Rede de pano: uma malha de pontos ligados por fios (integração de Verlet) presa nas cordas de cima e de baixo.
    /// Balança com o vento, estufa quando a bola bate e volta oscilando. É só visual: quem decide o quique é a BallSim,
    /// que continua determinística para o jogo online.
    /// </summary>
    public class RedeFisica : MonoBehaviour
    {
        public BallBody bola;
        public MeshFilter malha, faixas;
        [Tooltip("Comprimento (z) e altura do pano (m)")] public Vector2 tamanho = new Vector2(10f, 1f);
        public float topo = 2.2f;
        [Tooltip("Lado de cada quadrado da malha (m)")] public float celula = 0.1f;
        public float larguraFaixa = 0.07f, espessuraFaixa = 0.012f;
        [Tooltip("Força do vento (m/s²)")] public float vento = 1.1f;
        [Tooltip("Quanto da velocidade da bola vai para a rede")] public float impacto = 0.55f;

        const int NZ = 57, NY = 9, Iteracoes = 5;
        const float Passo = 1f / 90f;

        Vector3[] p, antes, repouso;
        float[] solto; // 0 = preso, 1 = livre
        Mesh meshMalha, meshFaixas;
        Vector3[] vMalha, vFaixas;
        float acumulado, tempo;

        /// <summary>Maior afastamento do plano da rede neste momento (m). Usado nos testes.</summary>
        public float Deslocamento
        {
            get { float m = 0f; if (p != null) foreach (Vector3 q in p) m = Mathf.Max(m, Mathf.Abs(q.x)); return m; }
        }

        static int I(int z, int y) => z * NY + y;

        void OnEnable()
        {
            Construir();
            if (!bola) bola = FindAnyObjectByType<BallBody>();
            if (bola) bola.BallEventRaised += AoEventoDaBola;
        }

        void OnDisable() { if (bola) bola.BallEventRaised -= AoEventoDaBola; }

        /// <summary>Monta pontos e malhas na posição de repouso. O editor também chama, para a rede aparecer na cena sem Play.</summary>
        public void Construir()
        {
            int n = NZ * NY;
            p = new Vector3[n]; antes = new Vector3[n]; repouso = new Vector3[n]; solto = new float[n];
            for (int z = 0; z < NZ; z++)
                for (int y = 0; y < NY; y++)
                {
                    float u = (float)z / (NZ - 1), v = (float)y / (NY - 1);
                    // A corda de cima faz uma barriga leve; a de baixo, um pouco mais.
                    float barriga = 4f * u * (1f - u) * Mathf.Lerp(0.012f, 0.03f, v);
                    int i = I(z, y);
                    repouso[i] = new Vector3(0f, topo - larguraFaixa * 0.5f - v * (tamanho.y - larguraFaixa) - barriga, (u - 0.5f) * tamanho.x);
                    p[i] = antes[i] = repouso[i];
                    bool ponta = z == 0 || z == NZ - 1;
                    solto[i] = ponta ? (y == 0 || y == NY - 1 ? 0f : 0.35f) : y == 0 ? 0.25f : y == NY - 1 ? 0.6f : 1f;
                }
            CriarMalha();
            CriarFaixas();
            Atualizar();
        }

        void CriarMalha()
        {
            meshMalha = new Mesh { name = "RedeMalha" };
            meshMalha.MarkDynamic();
            vMalha = (Vector3[])p.Clone();
            var uv = new Vector2[p.Length];
            var tri = new List<int>();
            for (int z = 0; z < NZ; z++)
                for (int y = 0; y < NY; y++)
                {
                    int i = I(z, y);
                    uv[i] = new Vector2(repouso[i].z / celula, (repouso[i].y - topo) / celula);
                    if (z == NZ - 1 || y == NY - 1) continue;
                    tri.AddRange(new[] { i, I(z, y + 1), I(z + 1, y + 1), i, I(z + 1, y + 1), I(z + 1, y) });
                }
            meshMalha.vertices = vMalha; meshMalha.uv = uv; meshMalha.SetTriangles(tri, 0);
            meshMalha.RecalculateNormals(); meshMalha.RecalculateTangents();
            meshMalha.bounds = new Bounds(new Vector3(0f, topo - tamanho.y / 2f, 0f), new Vector3(2f, tamanho.y + 1f, tamanho.x + 1f));
            if (malha) malha.sharedMesh = meshMalha;
        }

        // Quatro faixas (cima, baixo e as duas laterais): cada uma é uma tira com frente, verso e bordas.
        readonly List<int[]> trilhos = new List<int[]>();

        void CriarFaixas()
        {
            trilhos.Clear();
            var cima = new int[NZ]; var baixo = new int[NZ]; var esq = new int[NY]; var dir = new int[NY];
            for (int z = 0; z < NZ; z++) { cima[z] = I(z, 0); baixo[z] = I(z, NY - 1); }
            for (int y = 0; y < NY; y++) { esq[y] = I(0, y); dir[y] = I(NZ - 1, y); }
            trilhos.Add(cima); trilhos.Add(baixo); trilhos.Add(esq); trilhos.Add(dir);

            var uv = new List<Vector2>(); var tri = new List<int>(); int total = 0;
            foreach (int[] t in trilhos)
            {
                float comp = 0f;
                for (int k = 0; k < t.Length; k++)
                {
                    if (k > 0) comp += Vector3.Distance(repouso[t[k]], repouso[t[k - 1]]);
                    float u = comp / 0.5f;
                    for (int lado = 0; lado < 4; lado++) // cada lado tem vértices próprios: quina viva
                    {
                        bool fino = lado % 2 == 1;
                        uv.Add(new Vector2(u, fino ? 0.02f : lado == 0 ? 0f : 1f)); uv.Add(new Vector2(u, fino ? 0.06f : lado == 0 ? 1f : 0f));
                        if (k == t.Length - 1) continue;
                        int a = total + k * 8 + lado * 2;
                        tri.AddRange(new[] { a, a + 1, a + 9, a, a + 9, a + 8 });
                    }
                }
                total += t.Length * 8;
            }
            vFaixas = new Vector3[total];
            meshFaixas = new Mesh { name = "RedeFaixas" };
            meshFaixas.MarkDynamic();
            PreencherFaixas();
            meshFaixas.vertices = vFaixas; meshFaixas.SetUVs(0, uv); meshFaixas.SetTriangles(tri, 0);
            meshFaixas.RecalculateNormals(); meshFaixas.RecalculateTangents();
            meshFaixas.bounds = meshMalha.bounds;
            if (faixas) faixas.sharedMesh = meshFaixas;
        }

        void PreencherFaixas()
        {
            int o = 0;
            for (int f = 0; f < trilhos.Count; f++)
            {
                int[] t = trilhos[f];
                for (int k = 0; k < t.Length; k++)
                {
                    Vector3 d = p[t[Mathf.Min(k + 1, t.Length - 1)]] - p[t[Mathf.Max(k - 1, 0)]];
                    // "Atravessado" segue o pano; a espessura é perpendicular aos dois.
                    int viz = f == 0 ? t[k] + 1 : f == 1 ? t[k] - 1 : f == 2 ? t[k] + NY : t[k] - NY;
                    Vector3 w = p[viz] - p[t[k]];
                    if (f == 0 || f == 3) w = -w;
                    d.Normalize(); w = (w - d * Vector3.Dot(w, d)).normalized;
                    Vector3 e = Vector3.Cross(w, d) * (espessuraFaixa * 0.5f);
                    w *= larguraFaixa * 0.5f;
                    Vector3 c = p[t[k]], a0 = c - w + e, a1 = c + w + e, b0 = c - w - e, b1 = c + w - e;
                    vFaixas[o++] = a0; vFaixas[o++] = a1;   // frente
                    vFaixas[o++] = a1; vFaixas[o++] = b1;   // borda de cima
                    vFaixas[o++] = b1; vFaixas[o++] = b0;   // verso
                    vFaixas[o++] = b0; vFaixas[o++] = a0;   // borda de baixo
                }
            }
        }

        void AoEventoDaBola(BallEvent ev, Vector3 posicao)
        {
            if ((ev & BallEvent.HitNet) == 0) return;
            // A BallSim já inverteu a velocidade: a rede foi empurrada para o lado contrário de onde a bola volta.
            float vx = bola.State.velocity.x / Mathf.Max(0.05f, bola.Parameters.netRestitution);
            Bater(posicao, -vx);
        }

        /// <summary>Empurra a rede em volta do ponto com a velocidade dada (m/s no eixo x).</summary>
        public void Bater(Vector3 ponto, float velocidade)
        {
            if (p == null) return;
            velocidade = Mathf.Clamp(velocidade, -22f, 22f) * impacto;
            Vector3 local = ponto - transform.position;
            for (int i = 0; i < p.Length; i++)
            {
                float dy = p[i].y - local.y, dz = p[i].z - local.z;
                float g = Mathf.Exp(-(dy * dy + dz * dz) / (0.26f * 0.26f)) * solto[i];
                antes[i].x -= velocidade * g * Passo;
            }
        }

        void LateUpdate()
        {
            if (p == null) return;
            acumulado = Mathf.Min(acumulado + Time.deltaTime, 0.1f);
            if (acumulado < Passo) return;
            while (acumulado >= Passo) { Simular(); acumulado -= Passo; }
            Atualizar();
        }

        /// <summary>Um passo fixo do pano.</summary>
        public void Simular()
        {
            tempo += Passo;
            float dz = tamanho.x / (NZ - 1), dy = (tamanho.y - larguraFaixa) / (NY - 1);
            for (int i = 0; i < p.Length; i++)
            {
                if (solto[i] <= 0f) continue;
                Vector3 q = p[i];
                float rajada = Mathf.PerlinNoise(q.z * 0.35f + tempo * 0.9f, tempo * 0.45f) - 0.45f;
                var a = new Vector3(rajada * vento, 0f, 0f);
                // As cordas têm tensão própria: puxam cada ponto de volta para o plano da rede.
                a += (repouso[i] - q) * Mathf.Lerp(420f, 38f, solto[i]);
                Vector3 v = (q - antes[i]) * 0.972f;
                antes[i] = q;
                p[i] = q + v + a * (Passo * Passo);
            }
            for (int it = 0; it < Iteracoes; it++)
                for (int z = 0; z < NZ; z++)
                    for (int y = 0; y < NY; y++)
                    {
                        int i = I(z, y);
                        if (z + 1 < NZ) Esticar(i, I(z + 1, y), dz * (y == 0 ? 1.002f : 1.02f));
                        if (y + 1 < NY) Esticar(i, i + 1, dy * 1.02f);
                    }
        }

        // Fio só puxa quando estica além do comprimento; frouxo, não empurra.
        void Esticar(int a, int b, float comprimento)
        {
            Vector3 d = p[b] - p[a];
            float dist = d.magnitude;
            if (dist <= comprimento || dist < 1e-6f) return;
            float wa = solto[a], wb = solto[b], soma = wa + wb;
            if (soma <= 0f) return;
            d *= (dist - comprimento) / dist / soma;
            p[a] += d * wa;
            p[b] -= d * wb;
        }

        void Atualizar()
        {
            System.Array.Copy(p, vMalha, p.Length);
            meshMalha.vertices = vMalha;
            meshMalha.RecalculateNormals();
            PreencherFaixas();
            meshFaixas.vertices = vFaixas;
            meshFaixas.RecalculateNormals();
        }
    }
}
