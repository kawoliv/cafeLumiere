using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CafeLumiere.EditorTools
{
    /// <summary>
    /// Menu "Café Lumière > Adicionar gato na janela".
    /// Alarga o peitoril interno da janela frontal (que tinha só 10 cm e deixava os vasinhos flutuando)
    /// e coloca um gato laranja dormindo enrolado numa almofada, entre os dois vasinhos do lado da porta.
    /// O comportamento (respirar, rabo, "z z z", acordar, miar, ronronar) fica no script Gato.
    /// Pode ser executado de novo: apaga o gato e o peitoril anteriores e refaz.
    /// </summary>
    public static class MontarGato
    {
        const string RaizCena = "CafeLumiere_Cena";
        const string NomeGato = "Gato_Janela";
        const string NomePeitoril = "Peitoril_Estendido";
        const string PastaMat = "Assets/CafeLumiere/Materiais";
        const string PastaModelos = "Assets/CafeLumiere/Modelos";
        const string CaminhoMalhas = PastaModelos + "/Gato_Malhas.asset";

        const float ProfPeitoril = 0.42f;   // do vidro para dentro (o original tinha 0,10)
        const float AlturaAlmofada = 0.035f;

        static readonly DadosMateriais.Mat[] Novos =
        {
            new DadosMateriais.Mat("Pelo_Laranja", "#d9823b", 0.85f, 0f, 1f, null, 0f),
            new DadosMateriais.Mat("Pelo_Laranja_Escuro", "#a9561f", 0.85f, 0f, 1f, null, 0f),
            new DadosMateriais.Mat("Pelo_Creme", "#f3e2c8", 0.85f, 0f, 1f, null, 0f),
            new DadosMateriais.Mat("Focinho_Rosa", "#d9888c", 0.5f, 0f, 1f, null, 0f),
            new DadosMateriais.Mat("Olho_Verde", "#a9c93a", 0.1f, 0f, 1f, null, 0f),
            new DadosMateriais.Mat("Pupila", "#141414", 0.1f, 0f, 1f, null, 0f),
        };

        static Dictionary<string, Material> mats;
        static Mesh mPiramide;

        [MenuItem("Café Lumière/Adicionar gato na janela", false, 7)]
        static void Menu()
        {
            var raizGo = GameObject.Find(RaizCena);
            if (raizGo == null)
            {
                EditorUtility.DisplayDialog("Café Lumière",
                    "Não encontrei 'CafeLumiere_Cena' na cena atual. Rode 'Montar cena completa' primeiro.", "OK");
                return;
            }
            try
            {
                var g = Criar(raizGo.transform);
                EditorSceneManager.MarkSceneDirty(raizGo.scene);
                Selection.activeGameObject = g;
                EditorGUIUtility.PingObject(g);
                EditorUtility.DisplayDialog("Café Lumière",
                    "Gato adicionado na janela da frente!\n\nNo jogo: mire nele e aperte E para acordar; E de novo para fazer carinho.\n" +
                    "Pressione Ctrl+S para salvar a cena.", "OK");
            }
            catch (Exception e)
            {
                Debug.LogError("Café Lumière: erro ao criar o gato — " + e);
                EditorUtility.DisplayDialog("Café Lumière", "Deu erro ao criar o gato. Veja a aba Console.\n\n" + e.Message, "OK");
            }
        }

        /// <summary>Cria (ou recria) o peitoril e o gato. Também é chamado pelo "Montar cena completa".</summary>
        public static GameObject Criar(Transform raiz)
        {
            foreach (var nome in new[] { NomeGato, NomePeitoril })
            {
                var antigo = raiz.Find(nome);
                if (antigo != null) UnityEngine.Object.DestroyImmediate(antigo.gameObject);
            }
            PrepararMateriais();
            PrepararMalhas();

            // --- medidas a partir do modelo (valores do FBX já no Unity como reserva)
            float xJanelaMin = -5.5f, xJanelaMax = -2.3f, yPeitoril = 0.60f, zVidro = 0.0f;
            float xGato = -3.14f;
            var janela = Achar(raiz, "Janela_Frontal");
            if (janela != null)
            {
                var b = Limites(janela);
                if (b.size.sqrMagnitude > 0.01f) { xJanelaMin = b.min.x; xJanelaMax = b.max.x; yPeitoril = b.min.y + 0.06f; }
            }
            var vasinhos = Achar(raiz, "Vasinhos_Janela");
            if (vasinhos != null)
            {
                var b = Limites(vasinhos);
                if (b.size.sqrMagnitude > 0.001f)
                {
                    yPeitoril = b.min.y;
                    // vasinhos a cada 0,70 m; o gato fica entre o 1º e o 2º do lado da porta
                    float primeiro = b.max.x - 0.062f;
                    xGato = primeiro - 0.35f;
                }
            }

            // --- peitoril alargado, com mãos-francesas
            var peit = new GameObject(NomePeitoril).transform;
            peit.SetParent(raiz, false);
            peit.position = Vector3.zero;          // as medidas abaixo são em coordenadas do mundo
            peit.rotation = Quaternion.identity;
            float xa = xJanelaMin + 0.35f, xb = xJanelaMax - 0.10f;   // livra a planta do canto e o revisteiro
            Caixa("Tabua", peit, new Vector3(xa, yPeitoril - 0.04f, zVidro - ProfPeitoril), new Vector3(xb, yPeitoril, zVidro - 0.10f), "Madeira_Escura");
            Caixa("Borda", peit, new Vector3(xa, yPeitoril - 0.055f, zVidro - ProfPeitoril), new Vector3(xb, yPeitoril - 0.04f, zVidro - ProfPeitoril + 0.02f), "Madeira_Escura");
            var rotMao = Quaternion.Euler(-66.8f, 0f, 0f);
            foreach (float x in new[] { xa + 0.15f, (xa + xb) * 0.5f, xb - 0.15f })
                CaixaGirada("Mao_Francesa", peit, new Vector3(x, yPeitoril - 0.10f, zVidro - 0.16f), new Vector3(0.03f, 0.305f, 0.03f), rotMao, "Madeira_Escura");
            var colPeit = peit.gameObject.AddComponent<BoxCollider>();
            colPeit.center = new Vector3((xa + xb) * 0.5f, yPeitoril - 0.02f, zVidro - (ProfPeitoril + 0.10f) * 0.5f);
            colPeit.size = new Vector3(xb - xa, 0.04f, ProfPeitoril - 0.10f);

            // --- almofada
            float zGato = zVidro - 0.235f;
            var gato = new GameObject(NomeGato).transform;
            gato.SetParent(raiz, false);
            gato.position = Vector3.zero;
            gato.rotation = Quaternion.identity;
            var alm = Primitiva(PrimitiveType.Cylinder, "Almofada", gato, "Tecido_Azul");
            alm.position = new Vector3(xGato, yPeitoril + AlturaAlmofada * 0.5f, zGato);
            alm.localScale = new Vector3(0.46f, AlturaAlmofada * 0.5f, 0.34f);

            // --- gato (frente/barriga virada para dentro do café)
            var g = new GameObject("Gato").transform;
            g.SetParent(gato, false);
            g.position = new Vector3(xGato, yPeitoril + AlturaAlmofada, zGato);
            g.rotation = Quaternion.Euler(0f, 192f, 0f);
            MontarCorpo(g, out Transform corpo);
            var cabeca = MontarCabeca(g, out Transform orelhaE, out Transform orelhaD, out GameObject abertos, out GameObject fechados);
            var rabo = MontarRabo(g);

            var col = g.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.09f, 0.02f);
            col.size = new Vector3(0.48f, 0.2f, 0.36f);

            var c = g.gameObject.AddComponent<Gato>();
            c.corpo = corpo;
            c.cabeca = cabeca;
            c.orelhaE = orelhaE;
            c.orelhaD = orelhaD;
            c.olhosAbertos = abertos;
            c.olhosFechados = fechados;
            c.rabo = rabo;
            try { c.fonteZ = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
            catch (Exception) { /* sem fonte: só não aparecem os "z" */ }

            AssetDatabase.SaveAssets();
            return gato.gameObject;
        }

        // ------------------------------------------------------------------ partes do gato
        static void MontarCorpo(Transform g, out Transform corpo)
        {
            // pivô na base: a respiração "infla" o corpo para cima
            corpo = new GameObject("Corpo").transform;
            corpo.SetParent(g, false);
            Esfera("Tronco", corpo, new Vector3(0f, 0.07f, 0f), new Vector3(0.30f, 0.14f, 0.25f), "Pelo_Laranja");
            Esfera("Quadril", corpo, new Vector3(-0.075f, 0.08f, -0.02f), new Vector3(0.2f, 0.16f, 0.21f), "Pelo_Laranja");
            Esfera("Barriga", corpo, new Vector3(0.03f, 0.045f, 0.075f), new Vector3(0.24f, 0.08f, 0.12f), "Pelo_Creme");
            Esfera("Pata_Traseira", corpo, new Vector3(-0.04f, 0.025f, 0.105f), new Vector3(0.1f, 0.045f, 0.06f), "Pelo_Laranja");
            var p1 = Esfera("Pata_Frente_E", corpo, new Vector3(0.165f, 0.018f, 0.06f), new Vector3(0.075f, 0.036f, 0.05f), "Pelo_Creme");
            p1.localRotation = Quaternion.Euler(0f, -30f, 0f);
            var p2 = Esfera("Pata_Frente_D", corpo, new Vector3(0.15f, 0.018f, 0.105f), new Vector3(0.075f, 0.036f, 0.05f), "Pelo_Creme");
            p2.localRotation = Quaternion.Euler(0f, -30f, 0f);
        }

        static Transform MontarCabeca(Transform g, out Transform orelhaE, out Transform orelhaD, out GameObject abertos, out GameObject fechados)
        {
            var cab = new GameObject("Cabeca").transform;   // pivô do pescoço; olha para +X
            cab.SetParent(g, false);
            cab.localPosition = new Vector3(0.105f, 0.08f, 0.05f);
            cab.localRotation = Quaternion.Euler(0f, -50f, -12f);
            cab.localScale = Vector3.one * 1.2f;

            Esfera("Cranio", cab, new Vector3(0.05f, 0.012f, 0f), new Vector3(0.12f, 0.105f, 0.125f), "Pelo_Laranja");
            Esfera("Bochechas", cab, new Vector3(0.06f, -0.012f, 0f), new Vector3(0.1f, 0.07f, 0.135f), "Pelo_Laranja");
            Esfera("Focinho", cab, new Vector3(0.1f, -0.012f, 0f), new Vector3(0.05f, 0.042f, 0.06f), "Pelo_Creme");
            Esfera("Nariz", cab, new Vector3(0.124f, 0.004f, 0f), new Vector3(0.012f, 0.01f, 0.017f), "Focinho_Rosa");
            foreach (float z in new[] { -0.018f, 0f, 0.018f })   // o "M" de gato rajado na testa
                Esfera("Listra_Testa", cab, new Vector3(0.068f, 0.058f, z), new Vector3(0.045f, 0.012f, 0.009f), "Pelo_Laranja_Escuro");

            orelhaE = Orelha(cab, "Orelha_E", +1f);
            orelhaD = Orelha(cab, "Orelha_D", -1f);

            var oa = new GameObject("Olhos_Abertos").transform;
            oa.SetParent(cab, false);
            oa.localPosition = new Vector3(0.098f, 0.028f, 0f);
            var of = new GameObject("Olhos_Fechados").transform;
            of.SetParent(cab, false);
            of.localPosition = new Vector3(0.1f, 0.026f, 0f);
            foreach (float z in new[] { 0.03f, -0.03f })
            {
                Esfera("Olho", oa, new Vector3(0f, 0f, z), new Vector3(0.022f, 0.026f, 0.026f), "Olho_Verde");
                Esfera("Pupila", oa, new Vector3(0.011f, 0f, z), new Vector3(0.006f, 0.022f, 0.008f), "Pupila");
                var f = Caixa("Olho_Fechado", of, Vector3.zero, Vector3.zero, "Pupila");
                f.localPosition = new Vector3(0f, 0f, z);
                f.localScale = new Vector3(0.004f, 0.004f, 0.022f);
                f.localRotation = Quaternion.Euler(z > 0 ? 12f : -12f, 0f, 0f);
            }
            abertos = oa.gameObject;
            fechados = of.gameObject;
            abertos.SetActive(false);

            // bigodes: 3 de cada lado
            foreach (float lado in new[] { 1f, -1f })
                for (int k = 0; k < 3; k++)
                {
                    var b = Caixa("Bigode", cab, Vector3.zero, Vector3.zero, "Louca_Branca");
                    b.localPosition = new Vector3(0.112f, -0.016f + k * 0.007f, 0.055f * lado);
                    b.localRotation = Quaternion.Euler((k - 1) * 7f * lado, 15f * lado, 0f);
                    b.localScale = new Vector3(0.0015f, 0.0015f, 0.075f);
                }
            return cab;
        }

        static Transform Orelha(Transform cab, string nome, float lado)
        {
            var o = new GameObject(nome).transform;
            o.SetParent(cab, false);
            o.localPosition = new Vector3(0.03f, 0.05f, 0.035f * lado);
            o.localRotation = Quaternion.Euler(18f * lado, 0f, -10f);
            var ext = Peca("Externa", o, mPiramide, "Pelo_Laranja");
            ext.localScale = new Vector3(0.04f, 0.055f, 0.045f);
            var inte = Peca("Interna", o, mPiramide, "Focinho_Rosa");
            inte.localPosition = new Vector3(0.008f, 0.004f, 0f);
            inte.localScale = new Vector3(0.022f, 0.04f, 0.028f);
            return o;
        }

        static Transform[] MontarRabo(Transform g)
        {
            const int n = 14;
            var pai = new GameObject("Rabo").transform;
            pai.SetParent(g, false);
            var segs = new Transform[n];
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)(n - 1);
                float d = Mathf.Lerp(0.05f, 0.032f, u);
                float ang = Mathf.Lerp(190f, 35f, u) * Mathf.Deg2Rad;
                var p = new Vector3(Mathf.Cos(ang) * 0.17f, 0.025f, Mathf.Sin(ang) * 0.15f);
                segs[i] = Esfera("Rabo_" + (i + 1), pai, p, new Vector3(d, d * 0.9f, d), (i / 2) % 2 == 0 ? "Pelo_Laranja" : "Pelo_Laranja_Escuro");
            }
            return segs;
        }

        // ------------------------------------------------------------------ primitivas
        static Transform Primitiva(PrimitiveType tipo, string nome, Transform pai, string mat)
        {
            var go = GameObject.CreatePrimitive(tipo);
            go.name = nome;
            var col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
            go.transform.SetParent(pai, false);
            go.GetComponent<MeshRenderer>().sharedMaterial = Mat(mat);
            return go.transform;
        }

        /// <summary>Caixa entre dois cantos, em coordenadas do mundo (pai sem rotação/escala) ou locais.</summary>
        static Transform Caixa(string nome, Transform pai, Vector3 min, Vector3 max, string mat)
        {
            var t = Primitiva(PrimitiveType.Cube, nome, pai, mat);
            t.localPosition = (min + max) * 0.5f;
            t.localScale = max - min;
            return t;
        }

        static Transform CaixaGirada(string nome, Transform pai, Vector3 centro, Vector3 tamanho, Quaternion rot, string mat)
        {
            var t = Primitiva(PrimitiveType.Cube, nome, pai, mat);
            t.localPosition = centro;
            t.localRotation = rot;
            t.localScale = tamanho;
            return t;
        }

        static Transform Esfera(string nome, Transform pai, Vector3 centro, Vector3 tamanho, string mat)
        {
            var t = Primitiva(PrimitiveType.Sphere, nome, pai, mat);
            t.localPosition = centro;
            t.localScale = tamanho;
            return t;
        }

        static Transform Peca(string nome, Transform pai, Mesh malha, string mat)
        {
            var go = new GameObject(nome);
            go.transform.SetParent(pai, false);
            go.AddComponent<MeshFilter>().sharedMesh = malha;
            go.AddComponent<MeshRenderer>().sharedMaterial = Mat(mat);
            return go.transform;
        }

        // ------------------------------------------------------------------ materiais e malhas
        static Material Mat(string nome)
        {
            Material m;
            if (mats.TryGetValue(nome, out m)) return m;
            m = AssetDatabase.LoadAssetAtPath<Material>(PastaMat + "/" + nome + ".mat");
            if (m == null) throw new Exception("material não encontrado: " + PastaMat + "/" + nome + ".mat");
            mats[nome] = m;
            return m;
        }

        static void PrepararMateriais()
        {
            mats = new Dictionary<string, Material>();
            var referencia = AssetDatabase.LoadAssetAtPath<Material>(PastaMat + "/Madeira_Media.mat");
            Shader sh = referencia != null ? referencia.shader : null;
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            foreach (var d in Novos)
            {
                string caminho = PastaMat + "/" + d.nome + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(caminho);
                if (m == null)
                {
                    m = new Material(sh) { name = d.nome };
                    AssetDatabase.CreateAsset(m, caminho);
                }
                MontarCena.Configurar(m, d);
                EditorUtility.SetDirty(m);
                mats[d.nome] = m;
            }
        }

        static void PrepararMalhas()
        {
            if (!AssetDatabase.IsValidFolder(PastaModelos)) AssetDatabase.CreateFolder("Assets/CafeLumiere", "Modelos");
            if (AssetDatabase.LoadAssetAtPath<Mesh>(CaminhoMalhas) != null) AssetDatabase.DeleteAsset(CaminhoMalhas);
            mPiramide = Piramide();
            AssetDatabase.CreateAsset(mPiramide, CaminhoMalhas);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Pirâmide de base quadrada (lado 1, base em y = 0, ponta em y = 1), para as orelhas.</summary>
        static Mesh Piramide()
        {
            var topo = new Vector3(0f, 1f, 0f);
            var b = new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(-0.5f, 0f, 0.5f) };
            var vs = new List<Vector3>();
            var tri = new List<int>();
            for (int i = 0; i < 4; i++)   // faces laterais (vértices separados para sombreamento facetado)
            {
                Vector3 a = b[i], c = b[(i + 1) % 4];
                int o = vs.Count;
                vs.Add(a); vs.Add(topo); vs.Add(c);
                tri.AddRange(new[] { o, o + 1, o + 2 });
            }
            int ob = vs.Count;                // base
            vs.AddRange(b);
            tri.AddRange(new[] { ob, ob + 1, ob + 2, ob, ob + 2, ob + 3 });   // virada para baixo
            var m = new Mesh { name = "Gato_Orelha" };
            m.SetVertices(vs);
            m.SetTriangles(tri, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // ------------------------------------------------------------------ utilidades
        static Transform Achar(Transform raiz, string nome)
        {
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
                if (t.name == nome) return t;
            return null;
        }

        static Bounds Limites(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }
    }
}
