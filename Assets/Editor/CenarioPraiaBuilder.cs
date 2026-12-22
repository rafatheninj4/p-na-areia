using System.Collections.Generic;
using System.IO;
using PeNaAreia.Core;
using PeNaAreia.Visual;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PeNaAreia.EditorTools
{
    /// <summary>
    /// Praia urbana do Rio em volta da quadra: areia com relevo, mar, guarda-sóis, quiosques, posto, coqueiros, calçadão,
    /// prédios e morros. Os modelos vêm de Tools/Blender/ambiente (feitos por código).
    /// A câmera de TV olha para o mar (+z); o calçadão fica atrás dela (-z).
    /// </summary>
    public static class CenarioPraiaBuilder
    {
        const string Pasta = "Assets/Materials/Praia";
        const float ZCalcada = -28.2f, AlturaCalcada = 0.35f, LinhaDaAgua = 43f;

        static System.Random rng;
        static float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());

        static readonly (Color a, Color b)[] CoresLona =
        {
            (new Color(0.95f, 0.95f, 0.92f), new Color(0.88f, 0.20f, 0.12f)), (new Color(0.97f, 0.78f, 0.14f), new Color(0.05f, 0.40f, 0.62f)),
            (new Color(0.95f, 0.95f, 0.92f), new Color(0.04f, 0.45f, 0.42f)), (new Color(0.96f, 0.48f, 0.10f), new Color(0.96f, 0.48f, 0.10f)),
            (new Color(0.95f, 0.95f, 0.92f), new Color(0.08f, 0.28f, 0.66f)), (new Color(0.93f, 0.36f, 0.46f), new Color(0.97f, 0.88f, 0.76f)),
        };

        public static IluminacaoPraia Montar(Light sol)
        {
            Directory.CreateDirectory(Pasta);
            rng = new System.Random(7);
            MateriaisCenario.Atualizar();
            var raiz = new GameObject("CenarioPraia").transform;

            Material mar = MaterialMar();
            Areia(raiz);
            // O mar começa um pouco antes da areia acabar: a espuma do shader marca a linha da praia (z = 43).
            GameObject marGo = Cubo(raiz, "Mar", new Vector3(0f, -0.08f, 41f + 800f), new Vector3(4400f, 0.1f, 1600f), mar);
            marGo.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            Orla(raiz);
            Praia(raiz);
            Horizonte(raiz);
            Light[] refletores = TorresDeLuz(raiz);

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
            ilum.acendemANoite = new Material[MateriaisCenario.Noturnos.Count];
            ilum.corAcesa = new Color[MateriaisCenario.Noturnos.Count];
            for (int i = 0; i < ilum.acendemANoite.Length; i++) (ilum.acendemANoite[i], ilum.corAcesa[i]) = MateriaisCenario.Noturnos[i];
            ilum.horario = IluminacaoPraia.Horario.PorDoSol;
            ilum.Aplicar();
            return ilum;
        }

        // ---------------------------------------------------------------- areia

        /// <summary>Altura da areia no ponto. Plana na quadra (onde o atleta pisa); montinhos em volta; desce para o mar.</summary>
        public static float Altura(float x, float z)
        {
            float fora = Mathf.Max(Mathf.Abs(x) - 13f, Mathf.Abs(z) - 8.5f);
            float k = Mathf.SmoothStep(0f, 1f, fora / 7f) * (1f - Mathf.SmoothStep(0f, 1f, (z - 32f) / 6f));
            float n = (Mathf.PerlinNoise(x * 0.11f + 40f, z * 0.13f + 40f) - 0.42f) * 0.42f
                    + (Mathf.PerlinNoise(x * 0.37f + 90f, z * 0.41f + 20f) - 0.5f) * 0.16f;
            float lombo = 0.26f * Mathf.Exp(-Mathf.Pow((z - 28f) / 4.5f, 2f));
            float mar = z > 31f ? -0.03f * (z - 31f) / 12f - 0.075f * Mathf.Max(0f, z - LinhaDaAgua) : 0f;
            float muro = 0.12f * Mathf.SmoothStep(0f, 1f, (-z - 17f) / 6f);
            return k * n + lombo + mar + muro;
        }

        static void Areia(Transform raiz)
        {
            // Malha fina perto da quadra e larga nas pontas da praia.
            var xs = new List<float>();
            for (float x = 0f; x < 46f; x += 0.9f) xs.Add(x);
            for (float x = 46f, passo = 1.5f; x < 430f; passo *= 1.12f, x += passo) xs.Add(x);
            var todos = new List<float>();
            for (int i = xs.Count - 1; i > 0; i--) todos.Add(-xs[i]);
            todos.AddRange(xs);
            var zs = new List<float>();
            for (float z = -24.6f; z < 60f; z += 0.9f) zs.Add(z);

            int nx = todos.Count, nz = zs.Count;
            var v = new Vector3[nx * nz];
            var tri = new List<int>(nx * nz * 6);
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    v[j * nx + i] = new Vector3(todos[i], Altura(todos[i], zs[j]), zs[j]);
                    if (i == nx - 1 || j == nz - 1) continue;
                    int a = j * nx + i;
                    tri.AddRange(new[] { a, a + nx, a + nx + 1, a, a + nx + 1, a + 1 });
                }
            string caminho = MateriaisCenario.PastaModelos + "/AreiaPraia.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(caminho);
            bool nova = !mesh;
            if (nova) mesh = new Mesh { name = "AreiaPraia" };
            mesh.Clear();
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = v;
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (nova) AssetDatabase.CreateAsset(mesh, caminho); else EditorUtility.SetDirty(mesh);

            var go = new GameObject("AreiaDaPraia");
            go.transform.SetParent(raiz, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = MaterialAreia();
            r.shadowCastingMode = ShadowCastingMode.Off;
            MateriaisCenario.MarcarEstatico(go);
        }

        /// <summary>Areia com shader próprio (PeNaAreia/Areia): sem repetição visível, molhada perto do mar, com as pegadas da partida.</summary>
        public static Material MaterialAreia()
        {
            string caminho = Pasta + "/AreiaDaPraia.mat";
            Shader shader = Shader.Find("PeNaAreia/Areia");
            var m = AssetDatabase.LoadAssetAtPath<Material>(caminho);
            if (!m) { m = new Material(shader); AssetDatabase.CreateAsset(m, caminho); }
            m.shader = shader;
            m.SetTexture("_BaseMap", MateriaisCenario.Textura("AreiaCor.jpg"));
            m.SetTexture("_BumpMap", MateriaisCenario.Textura("AreiaNormal.png"));
            m.SetTexture("_GraoMap", MateriaisCenario.Textura("GraosNormal.png"));
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------------------------------------------------------------- orla (atrás da câmera de TV)

        static void Orla(Transform raiz)
        {
            var orla = Grupo(raiz, "Orla");
            for (int i = -13; i <= 13; i++) MateriaisCenario.Modelo("TrechoOrla", orla, new Vector3(i * 20f, AlturaCalcada, ZCalcada), sombra: false);
            for (int i = -7; i <= 7; i++)
            {
                float x = i * 18f + 6f;
                MateriaisCenario.Modelo("PosteOrla", orla, new Vector3(x, AlturaCalcada, ZCalcada - 3.4f));
                MateriaisCenario.Modelo("Banco", orla, new Vector3(x + 6f, AlturaCalcada, ZCalcada - 2.2f));
                if (i % 2 == 0) MateriaisCenario.Modelo("Lixeira", orla, new Vector3(x + 9f, AlturaCalcada, ZCalcada - 2.4f));
            }
            // Coqueiros plantados na areia, encostados no calçadão. Nenhum na frente da câmera de TV.
            string[] tipos = { "CoqueiroA", "CoqueiroB", "CoqueiroC" };
            for (int i = 0; i < 26; i++)
            {
                float x = -125f + i * 10f + R(-2.5f, 2.5f);
                if (Mathf.Abs(x) < 14f) continue;
                Pousar(tipos[rng.Next(3)], orla, x, R(-22.5f, -18.5f), R(0f, 360f), R(0.9f, 1.15f));
                Pousar("Restinga", orla, x + R(-2f, 2f), R(-23f, -20f), R(0f, 360f), R(0.9f, 1.5f), sombra: false);
            }
            Pousar("Quiosque", orla, -30f, -18.5f, 0f, 1f);
            Pousar("Quiosque", orla, 38f, -18.5f, 20f, 1f);

            Color[] pinturas = { new Color(0.78f, 0.79f, 0.8f), new Color(0.08f, 0.09f, 0.1f), new Color(0.55f, 0.06f, 0.05f), new Color(0.1f, 0.2f, 0.4f), new Color(0.92f, 0.92f, 0.9f) };
            for (int i = 0; i < 18; i++)
            {
                int c = rng.Next(pinturas.Length);
                MateriaisCenario.Modelo("Carro", orla, new Vector3(-104f + i * 12f + R(-3f, 3f), AlturaCalcada - 0.16f, ZCalcada - (i % 2 == 0 ? 9.6f : 16.6f)),
                    i % 2 == 0 ? 90f : -90f, sombra: false, troca: new Dictionary<string, Material> { ["PinturaCarro"] = MateriaisCenario.Tingido("PinturaCarro", c.ToString(), pinturas[c]) });
            }

            // Paredão de prédios da avenida.
            (string nome, float largura)[] predios = { ("PredioA", 20.4f), ("PredioD", 17f), ("PredioC", 23.8f), ("PredioB", 13.6f), ("PredioE", 17f) };
            float px = -300f;
            for (int i = 0; px < 300f; i++)
            {
                (string nome, float largura) = predios[(i * 2 + rng.Next(2)) % predios.Length];
                MateriaisCenario.Modelo(nome, orla, new Vector3(px + largura / 2f, AlturaCalcada, ZCalcada - 33.5f), sombra: false);
                px += largura + R(1.2f, 4.5f);
            }
        }

        // ---------------------------------------------------------------- vida na areia

        static void Praia(Transform raiz)
        {
            var praia = Grupo(raiz, "Praia");
            string[] tipos = { "CoqueiroA", "CoqueiroB", "CoqueiroC" };
            // Coqueiros nas laterais, do lado do mar, para a câmera de TV ver.
            foreach (float x in new[] { -41f, -34f, -27f, -20f, 21f, 30f, 37f, 45f })
                Pousar(tipos[rng.Next(3)], praia, x + R(-1f, 1f), R(13f, 20f), R(0f, 360f), R(0.95f, 1.15f));

            // Guarda-sóis em grupos, com cadeiras viradas para o mar, caixa térmica e prancha.
            for (int i = 0; i < 34; i++)
            {
                float x = -76f + i * 4.6f + R(-1.3f, 1.3f), z = Mathf.Abs(x) < 15f ? R(20.5f, 31f) : R(16f, 32f);
                if (Mathf.Abs(x - 25f) < 4f && z > 22f) continue; // lugar do posto
                (Color a, Color b) = CoresLona[rng.Next(CoresLona.Length)];
                int k = System.Array.IndexOf(CoresLona, (a, b));
                var lona = new Dictionary<string, Material> { ["LonaA"] = MateriaisCenario.Tingido("LonaA", k.ToString(), a), ["LonaB"] = MateriaisCenario.Tingido("LonaB", k.ToString(), b) };
                Pousar(i % 9 == 4 ? "GuardaSolFechado" : "GuardaSol", praia, x, z, R(0f, 360f), R(0.95f, 1.1f), troca: lona);
                int cadeiras = 1 + rng.Next(3);
                for (int c = 0; c < cadeiras; c++)
                {
                    int cor = rng.Next(4);
                    Color[] listra = { new Color(0.1f, 0.36f, 0.66f), new Color(0.88f, 0.3f, 0.12f), new Color(0.12f, 0.48f, 0.34f), new Color(0.93f, 0.9f, 0.84f) };
                    Pousar("Cadeira", praia, x - 0.9f + c * 0.95f + R(-0.1f, 0.1f), z - 0.5f + R(-0.3f, 0.3f), R(-28f, 28f), 1f,
                        troca: new Dictionary<string, Material> { ["LonaListra"] = MateriaisCenario.Tingido("LonaListra", cor.ToString(), listra[cor]) });
                }
                if (i % 3 == 0) Pousar("CaixaTermica", praia, x + 0.55f, z - 1.25f, R(0f, 360f), 1f);
                if (i % 5 == 2) Pousar("Prancha", praia, x + 1.7f, z + 0.4f, R(0f, 360f), 1f, afunda: 0.18f);
            }
            Pousar("PostoSalvaVidas", praia, 25f, 27f, 0f, 1f);
        }

        static void Horizonte(Transform raiz)
        {
            var h = Grupo(raiz, "Horizonte");
            void Longe(string nome, float x, float z, float giro, float escala) => MateriaisCenario.Modelo(nome, h, new Vector3(x, -0.5f, z), giro, escala, sombra: false);
            Longe("MorroPao", 205f, 560f, 8f, 0.85f);
            Longe("MorroDois", 395f, 330f, -35f, 1f);
            Longe("MorroDois", -430f, 260f, 40f, 0.8f);
            Longe("Serra", -250f, 820f, -6f, 1.1f);
            Longe("Serra", 480f, 860f, 12f, 1.2f);
            Longe("Ilha", -92f, 270f, 14f, 1f);
            Longe("Ilha", 60f, 640f, 160f, 1.3f);
            Longe("Veleiro", -48f, 128f, 60f, 1f);
            Longe("Veleiro", 36f, 210f, -75f, 1.1f);
            Longe("Veleiro", 92f, 165f, 100f, 1f);
        }

        static Light[] TorresDeLuz(Transform raiz)
        {
            // Duas torres do lado do mar e duas atrás da câmera de TV, para não tapar a quadra.
            Vector3[] cantos = { new Vector3(-13.5f, 0f, -18.5f), new Vector3(13.5f, 0f, -18.5f), new Vector3(-13.5f, 0f, 11.5f), new Vector3(13.5f, 0f, 11.5f) };
            var luzes = new Light[4];
            for (int i = 0; i < 4; i++)
            {
                Vector3 c = cantos[i];
                float giro = Mathf.Atan2(-c.x, -c.z) * Mathf.Rad2Deg;
                Pousar("TorreLuz", raiz, c.x, c.z, giro, 1f);
                var go = new GameObject("Refletor");
                go.transform.SetParent(raiz, false);
                go.transform.position = new Vector3(c.x, 9.1f, c.z) + Quaternion.Euler(0f, giro, 0f) * new Vector3(0f, 0f, 0.4f);
                go.transform.LookAt(Vector3.zero);
                var l = go.AddComponent<Light>();
                l.type = LightType.Spot;
                l.range = 34f;
                l.spotAngle = 75f;
                l.intensity = 2.2f;
                l.color = new Color(1f, 0.96f, 0.88f);
                l.enabled = false;
                luzes[i] = l;
            }
            return luzes;
        }

        // ---------------------------------------------------------------- ajudas

        static Transform Grupo(Transform pai, string nome)
        {
            var t = new GameObject(nome).transform;
            t.SetParent(pai, false);
            return t;
        }

        /// <summary>Põe um modelo em cima da areia, na altura do relevo.</summary>
        static GameObject Pousar(string nome, Transform pai, float x, float z, float giro, float escala, bool sombra = true, float afunda = 0.02f, Dictionary<string, Material> troca = null) =>
            MateriaisCenario.Modelo(nome, pai, new Vector3(x, Altura(x, z) - afunda, z), giro, escala, sombra: sombra, troca: troca);

        static GameObject Cubo(Transform pai, string nome, Vector3 pos, Vector3 escala, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nome;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(pai, false);
            go.transform.position = pos;
            go.transform.localScale = escala;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            MateriaisCenario.MarcarEstatico(go);
            return go;
        }

        static Material MaterialMar()
        {
            string caminho = Pasta + "/Mar.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(caminho);
            Shader shader = Shader.Find("PeNaAreia/Mar");
            if (!shader) return MateriaisURP.Material(caminho, new Color(0.12f, 0.42f, 0.55f), 0.9f);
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
