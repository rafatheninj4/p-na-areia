using System.IO;
using PeNaAreia.Visual;
using UnityEditor;
using UnityEngine;

namespace PeNaAreia.EditorTools
{
    /// <summary>
    /// Entorno da praia urbana do Rio, feito com formas simples enquanto não há modelos:
    /// mar, calçadão, coqueiros, barracas, prédios ao longe e o céu de pôr do sol.
    /// A câmera de TV olha para o mar (+z); o calçadão fica atrás dela (-z).
    /// </summary>
    public static class CenarioPraiaBuilder
    {
        const string Pasta = "Assets/Materials/Praia";

        public static IluminacaoPraia Montar(Light sol)
        {
            Directory.CreateDirectory(Pasta);
            var raiz = new GameObject("CenarioPraia").transform;

            Material mar = MaterialMar();
            Material areiaFora = MaterialAreia("AreiaFora", 220f, 70f);
            Material calcadao = Mat("Calcadao", new Color(0.88f, 0.86f, 0.82f), 0.1f);
            Material tronco = Mat("TroncoCoqueiro", new Color(0.42f, 0.33f, 0.24f), 0.05f);
            Material folha = Mat("FolhaCoqueiro", new Color(0.16f, 0.36f, 0.12f), 0.25f);
            Material lona = Mat("LonaBarraca", new Color(0.95f, 0.45f, 0.15f), 0.1f);
            Material lona2 = Mat("LonaBarraca2", new Color(0.15f, 0.55f, 0.85f), 0.1f);
            Material mastro = Mat("Mastro", new Color(0.9f, 0.9f, 0.88f), 0.3f);
            Material[] predios =
            {
                Mat("Predio1", new Color(0.92f, 0.86f, 0.76f), 0.2f), Mat("Predio2", new Color(0.82f, 0.74f, 0.66f), 0.2f),
                Mat("Predio3", new Color(0.7f, 0.72f, 0.74f), 0.3f), Mat("Predio4", new Color(0.95f, 0.92f, 0.88f), 0.2f),
            };

            // Faixa de areia larga em volta da quadra e o mar no horizonte.
            Cubo(raiz, "AreiaLarga", new Vector3(0f, -0.52f, 8f), new Vector3(220f, 1f, 70f), areiaFora);
            // Areia molhada e escura na beira, mais lisa (reflete o céu), e uma faixa de transição.
            Material molhada = MaterialAreia("AreiaMolhada", 220f, 6f);
            MateriaisURP.Cor(molhada, new Color(0.62f, 0.52f, 0.42f));
            molhada.SetFloat("_Smoothness", 0.62f);
            Material umida = MaterialAreia("AreiaUmida", 220f, 4f);
            MateriaisURP.Cor(umida, new Color(0.82f, 0.72f, 0.6f));
            umida.SetFloat("_Smoothness", 0.3f);
            Cubo(raiz, "AreiaUmida", new Vector3(0f, -0.512f, 35f), new Vector3(220f, 1f, 4f), umida).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Cubo(raiz, "AreiaMolhada", new Vector3(0f, -0.508f, 40.2f), new Vector3(220f, 1f, 6.4f), molhada).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // O mar começa um pouco antes da areia acabar: a espuma do shader marca a linha da praia (z = 43).
            var marGo = Cubo(raiz, "Mar", new Vector3(0f, -0.08f, 241f), new Vector3(1600f, 0.1f, 400f), mar);
            marGo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Calçadão com ondas pretas e brancas (faixas alternadas) atrás da câmera.
            Material pedraPreta = Mat("PedraPreta", new Color(0.12f, 0.12f, 0.12f), 0.1f);
            Cubo(raiz, "Calcadao", new Vector3(0f, -0.4f, -28f), new Vector3(220f, 1f, 8f), calcadao);
            for (int i = -22; i <= 22; i++)
                Cubo(raiz, "Onda", new Vector3(i * 5f, 0.11f, -28f + Mathf.Sin(i) * 1.5f), new Vector3(2.4f, 0.02f, 0.6f), pedraPreta);

            // Coqueiros e barracas ao longo da areia.
            var rng = new System.Random(7);
            for (int i = 0; i < 14; i++)
            {
                float x = -65f + i * 10f + (float)rng.NextDouble() * 3f;
                if (Mathf.Abs(x) < 14f) continue; // não tapa a quadra
                Coqueiro(raiz, new Vector3(x, 0f, -21f + (float)rng.NextDouble() * 2f), tronco, folha, rng);
            }
            // Coqueiros também nas laterais, do lado do mar, para a câmera de TV ver.
            foreach (float x in new[] { -34f, -27f, -19f, 21f, 29f, 37f })
                Coqueiro(raiz, new Vector3(x + (float)rng.NextDouble() * 2f, 0f, 14f + (float)rng.NextDouble() * 9f), tronco, folha, rng);

            for (int i = 0; i < 10; i++)
            {
                float x = -48f + i * 11f;
                if (Mathf.Abs(x) < 13f) continue;
                Barraca(raiz, new Vector3(x, 0f, 22f + (float)rng.NextDouble() * 6f), i % 2 == 0 ? lona : lona2, mastro);
            }

            // Morros ao longe, à direita: silhueta de pedras altas e uma serra baixa, já azuladas pela distância.
            Material morro = Mat("Morro", new Color(0.36f, 0.38f, 0.46f), 0f);
            Material morroPerto = Mat("MorroPerto", new Color(0.24f, 0.3f, 0.28f), 0f);
            var pedra = Primitiva(raiz, PrimitiveType.Sphere, "Morro", new Vector3(190f, -30f, 380f), new Vector3(50f, 120f, 50f), morro);
            pedra.transform.rotation = Quaternion.Euler(0f, 0f, -8f);
            var pedra2 = Primitiva(raiz, PrimitiveType.Sphere, "Morro", new Vector3(150f, -22f, 395f), new Vector3(36f, 66f, 38f), morro);
            pedra2.transform.rotation = Quaternion.Euler(0f, 0f, 10f);
            for (int i = 0; i < 6; i++)
            {
                var serra = Primitiva(raiz, PrimitiveType.Sphere, "Serra", new Vector3(-340f + i * 75f, -22f, 600f + (i % 2) * 40f),
                    new Vector3(150f, 52f + (i % 3) * 14f, 80f), morro);
                serra.transform.rotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 6f : -5f));
            }
            var ilha = Primitiva(raiz, PrimitiveType.Sphere, "Ilha", new Vector3(-90f, -6f, 210f), new Vector3(40f, 22f, 24f), morroPerto);
            ilha.transform.rotation = Quaternion.Euler(0f, 15f, 0f);

            // Prédios nas pontas da orla, longe da câmera.
            for (int i = 0; i < 24; i++)
            {
                float x = (i < 12 ? -1f : 1f) * (75f + (i % 12) * 9f);
                float h = 18f + (float)rng.NextDouble() * 30f;
                Cubo(raiz, "Predio", new Vector3(x, h / 2f - 0.5f, -45f - (float)rng.NextDouble() * 10f),
                    new Vector3(8f, h, 10f), predios[i % predios.Length]);
            }

            // Refletores para o horário da noite.
            var refletores = new Light[4];
            // Dois do lado do mar e dois atrás da câmera de TV, para não tapar a quadra.
            Vector3[] cantos = { new Vector3(-12f, 9f, -18f), new Vector3(12f, 9f, -18f), new Vector3(-12f, 9f, 10f), new Vector3(12f, 9f, 10f) };
            for (int i = 0; i < 4; i++)
            {
                Cubo(raiz, "PosteRefletor", new Vector3(cantos[i].x, 4.5f, cantos[i].z), new Vector3(0.2f, 9f, 0.2f), mastro);
                var go = new GameObject("Refletor");
                go.transform.SetParent(raiz, false);
                go.transform.position = cantos[i];
                go.transform.LookAt(Vector3.zero);
                var l = go.AddComponent<Light>();
                l.type = LightType.Spot;
                l.range = 30f;
                l.spotAngle = 75f;
                l.intensity = 2.2f;
                l.color = new Color(1f, 0.96f, 0.88f);
                l.enabled = false;
                refletores[i] = l;
            }

            string caminhoCeu = Pasta + "/CeuPraia.mat";
            var ceu = AssetDatabase.LoadAssetAtPath<Material>(caminhoCeu);
            Shader shaderCeu = Shader.Find("PeNaAreia/Ceu") ?? Shader.Find("Skybox/Procedural");
            if (!ceu)
            {
                ceu = new Material(shaderCeu);
                AssetDatabase.CreateAsset(ceu, caminhoCeu);
            }
            else ceu.shader = shaderCeu;

            var preenchimentoGo = new GameObject("LuzPreenchimento");
            preenchimentoGo.transform.SetParent(raiz, false);
            var preenchimento = preenchimentoGo.AddComponent<Light>();
            preenchimento.type = LightType.Directional;
            preenchimento.shadows = LightShadows.None;

            var ilum = sol.gameObject.AddComponent<IluminacaoPraia>();
            ilum.sol = sol;
            ilum.preenchimento = preenchimento;
            ilum.refletores = refletores;
            ilum.ceu = ceu;
            ilum.mar = mar;
            ilum.horario = IluminacaoPraia.Horario.PorDoSol;
            ilum.Aplicar();
            return ilum;
        }

        /// <summary>Coqueiro com tronco curvo que afina e folhas caídas em vários segmentos.</summary>
        static void Coqueiro(Transform raiz, Vector3 base_, Material tronco, Material folha, System.Random rng)
        {
            var c = new GameObject("Coqueiro").transform;
            c.SetParent(raiz, false);
            c.position = base_;
            float altura = 7f + (float)rng.NextDouble() * 3.5f;
            float curva = 0.8f + (float)rng.NextDouble() * 1.6f;
            Vector3 lado = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f) * Vector3.right;

            const int segmentos = 8;
            Vector3 anterior = base_;
            for (int i = 1; i <= segmentos; i++)
            {
                float t = (float)i / segmentos;
                Vector3 ponto = base_ + Vector3.up * altura * t + lado * curva * t * t;
                Vector3 meio = (anterior + ponto) * 0.5f;
                float raio = Mathf.Lerp(0.42f, 0.24f, t);
                var seg = Primitiva(c, PrimitiveType.Cylinder, "Tronco", meio, new Vector3(raio, (ponto - anterior).magnitude * 0.55f, raio), tronco);
                seg.transform.up = (ponto - anterior).normalized;
                anterior = ponto;
            }
            Vector3 topo = anterior;
            Primitiva(c, PrimitiveType.Sphere, "Cocos", topo - Vector3.up * 0.35f, Vector3.one * 0.7f, tronco);

            int folhas = 9;
            for (int f = 0; f < folhas; f++)
            {
                float giro = f * 360f / folhas + (float)rng.NextDouble() * 18f;
                float queda = (float)rng.NextDouble() * 20f;
                Vector3 p = topo;
                for (int s = 0; s < 4; s++)
                {
                    // Sai levemente para cima e vai caindo a cada segmento (Euler x positivo inclina para baixo).
                    Quaternion dir = Quaternion.Euler(-25f + queda + s * 24f, giro, (s % 2 == 0 ? 6f : -6f));
                    float comp = 1.05f - s * 0.12f, largura = 0.95f - s * 0.18f;
                    Vector3 frente = dir * Vector3.forward;
                    var folhaGo = Primitiva(c, PrimitiveType.Cube, "Folha", p + frente * comp * 0.5f, new Vector3(largura, 0.03f, comp), folha);
                    folhaGo.transform.rotation = dir;
                    p += frente * comp * 0.95f;
                }
            }
        }

        static void Barraca(Transform raiz, Vector3 base_, Material lona, Material mastro)
        {
            var b = new GameObject("Barraca").transform;
            b.SetParent(raiz, false);
            Primitiva(b, PrimitiveType.Cylinder, "Mastro", base_ + Vector3.up * 1.2f, new Vector3(0.06f, 1.2f, 0.06f), mastro);
            Primitiva(b, PrimitiveType.Cylinder, "Guarda-sol", base_ + Vector3.up * 2.35f, new Vector3(2.6f, 0.12f, 2.6f), lona);
            Primitiva(b, PrimitiveType.Cube, "Cadeira", base_ + new Vector3(0.9f, 0.25f, -0.6f), new Vector3(0.5f, 0.5f, 0.6f), mastro);
        }

        static GameObject Cubo(Transform pai, string nome, Vector3 pos, Vector3 escala, Material mat) =>
            Primitiva(pai, PrimitiveType.Cube, nome, pos, escala, mat);

        static GameObject Primitiva(Transform pai, PrimitiveType tipo, string nome, Vector3 pos, Vector3 escala, Material mat)
        {
            var go = GameObject.CreatePrimitive(tipo);
            go.name = nome;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(pai, false);
            go.transform.position = pos;
            go.transform.localScale = escala;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = escala.magnitude > 60f ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            go.isStatic = true;
            return go;
        }

        static Material Mat(string nome, Color cor, float brilho) => MateriaisURP.Material($"{Pasta}/{nome}.mat", cor, brilho);

        /// <summary>Areia com textura gerada: o tiling acompanha o tamanho do objeto (1 repetição a cada 4 m).</summary>
        public static Material MaterialAreia(string nome, float largura, float profundidade)
        {
            Material m = MateriaisURP.Material($"{Pasta}/{nome}.mat", Color.white, 0.12f);
            MateriaisURP.TexturasAreia(out Texture2D cor, out Texture2D normal, out Texture2D graos);
            m.SetTexture("_BaseMap", cor);
            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_BumpScale", 0.8f);
            m.EnableKeyword("_NORMALMAP");
            m.SetTextureScale("_BaseMap", new Vector2(largura / 4f, profundidade / 4f));
            if (m.HasProperty("_DetailNormalMap"))
            {
                m.SetTexture("_DetailNormalMap", graos);
                m.SetFloat("_DetailNormalMapScale", 0.6f);
                m.SetTextureScale("_DetailAlbedoMap", new Vector2(largura / 0.6f, profundidade / 0.6f));
                m.EnableKeyword("_DETAIL_MULX2");
            }
            m.SetFloat("_Smoothness", 0.12f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material MaterialMar()
        {
            string caminho = Pasta + "/Mar.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(caminho);
            Shader shader = Shader.Find("PeNaAreia/Mar");
            if (!shader) return Mat("Mar", new Color(0.12f, 0.42f, 0.55f), 0.9f);
            if (!m)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, caminho);
            }
            m.shader = shader;
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
