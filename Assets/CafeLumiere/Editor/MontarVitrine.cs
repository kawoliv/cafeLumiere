using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace CafeLumiere.EditorTools
{
    /// <summary>
    /// Menu "Café Lumière > Adicionar vitrine de doces".
    /// Continua o Balcao_L a partir da ponta de trás dele (mesma largura, tampo, molduras e tubo de
    /// latão) e, na sala dos fundos, dobra para o lado do banheiro virando a vitrine de doces, com a
    /// frente para a porta de entrada. Junto com o L do balcão, o conjunto forma um S visto de cima.
    /// A ponta da vitrine fica afastada da parede do banheiro e há espaço atrás para o atendente,
    /// que chega pelo corredor de trás do balcão. No braço longo a frente é de vidro, com caixilho de madeira escura,
    /// fundo espelhado e dois níveis iluminados por LED com doces. Em cima ficam um boleiro com
    /// cúpula, um pote de biscoitos e uma plaquinha de lousa. Apertando E abre a lista de doces.
    /// Pode ser executado de novo: apaga a anterior e refaz.
    ///
    /// Eixos locais (iguais aos do mundo): X = do lado do armário para o lado do banheiro;
    /// Y = altura; Z = frente da vitrine, virada para a porta (a conexão sobe em +Z até o Balcao_L).
    /// O vaso Planta_Vaso_02, que ficava na frente do vidro, é movido para o lado da vitrine.
    /// Para mudar de lugar depois, basta mover/girar o objeto "Vitrine_Doces" na cena.
    /// </summary>
    public static class MontarVitrine
    {
        const string RaizCena = "CafeLumiere_Cena";
        const string NomeVitrine = "Vitrine_Doces";
        const string PastaMat = "Assets/CafeLumiere/Materiais";
        const string PastaModelos = "Assets/CafeLumiere/Modelos";
        const string CaminhoMalhas = PastaModelos + "/Vitrine_Malhas.asset";
        public const string MaterialLed = "LED_Vitrine";

        // medidas copiadas do Balcao_L do cafe_lumiere.fbx (metros)
        const float Prof = 0.62f;            // profundidade do corpo do braço longo (tampo = 0,70, como o Balcao_L)
        const float LargConexao = 0.61f;     // largura do corpo do Balcao_L (a conexão continua com a mesma largura)
        const float FolgaParedeLateral = 0.60f;  // espaço livre entre a ponta da vitrine e a parede do banheiro
        const float DistParedeFundo = 1.10f;     // da parede do fundo até as costas da vitrine
        const float Aba = 0.08f;             // tampo sobra 8 cm na frente
        const float AbaLado = 0.04f;         // e 4 cm na ponta
        const float AlturaBalcao = 1.05f;    // altura final do tampo
        const float EspTampo = 0.05f;
        const float AlturaRodape = 0.10f;
        const float RecuoRodape = 0.05f;
        const float PerfilMoldura = 0.04f;   // largura do friso das molduras
        const float RelevoMoldura = 0.015f;
        const float CompVitrine = 1.00f;     // trecho com frente de vidro
        const float YDeck = 0.42f, YPrateleira = 0.69f;

        // materiais novos (só LED e doces; o móvel usa os materiais do balcão)
        static readonly DadosMateriais.Mat[] Novos =
        {
            new DadosMateriais.Mat(MaterialLed, "#fff1d6", 0.4f, 0f, 1f, "#ffd9a0", 5f),
            new DadosMateriais.Mat("Massa_Dourada", "#d6994c", 0.55f, 0f, 1f, null, 0f),
            new DadosMateriais.Mat("Massa_Tostada", "#a5612b", 0.6f, 0f, 1f, null, 0f),
            new DadosMateriais.Mat("Chocolate", "#3e2218", 0.3f, 0f, 1f, null, 0f),
            new DadosMateriais.Mat("Creme_Chantilly", "#f6eedd", 0.5f, 0f, 1f, null, 0f),
            new DadosMateriais.Mat("Frutas_Vermelhas", "#a51d33", 0.2f, 0f, 1f, null, 0f),
            new DadosMateriais.Mat("Glace_Rosa", "#e9a9b7", 0.45f, 0f, 1f, null, 0f),
            new DadosMateriais.Mat("Pistache", "#b4c98c", 0.5f, 0f, 1f, null, 0f),
            new DadosMateriais.Mat("Forminha_Papel", "#d9bb8f", 0.8f, 0f, 1f, null, 0f),
        };

        static Dictionary<string, Material> mats;
        static Mesh mHemisferio, mToro;
        static System.Random rnd;
        static float comp;        // comprimento do corpo do braço da vitrine (da quina até a ponta)
        static float zEmenda;     // z local onde o corpo encosta no fim do Balcao_L
        static float zEmendaTampo;// z local onde o tampo encosta no tampo do Balcao_L
        static float xVidro0 => LargConexao;               // início do trecho de vidro (logo após a quina)
        static float xVidro1 => LargConexao + CompVitrine; // fim do trecho de vidro

        // ------------------------------------------------------------------ menu
        [MenuItem("Café Lumière/Adicionar vitrine de doces", false, 4)]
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
                var amb = UnityEngine.Object.FindAnyObjectByType<Ambiente>();
                var v = Criar(raizGo.transform, amb);
                EditorSceneManager.MarkSceneDirty(raizGo.scene);
                Selection.activeGameObject = v;
                EditorGUIUtility.PingObject(v);
                EditorUtility.DisplayDialog("Café Lumière",
                    "Vitrine de doces criada nos fundos, de frente para a porta de entrada!\n\nSe quiser ajustar a posição, mova o objeto 'Vitrine_Doces'.\n" +
                    "Pressione Ctrl+S para salvar a cena.", "OK");
            }
            catch (Exception e)
            {
                Debug.LogError("Café Lumière: erro ao criar a vitrine — " + e);
                EditorUtility.DisplayDialog("Café Lumière", "Deu erro ao criar a vitrine. Veja a aba Console.\n\n" + e.Message, "OK");
            }
        }

        /// <summary>Cria (ou recria) a vitrine dentro de <paramref name="raiz"/>. Também é chamado pelo "Montar cena completa".</summary>
        public static GameObject Criar(Transform raiz, Ambiente amb)
        {
            var antiga = raiz.Find(NomeVitrine);
            if (antiga != null) UnityEngine.Object.DestroyImmediate(antiga.gameObject);

            PrepararMateriais();
            PrepararMalhas();
            rnd = new System.Random(42);

            // --- posição: encostada na parede lateral do banheiro, do fundo até a quina
            Vector3 origem = Posicionar(raiz);

            var v = new GameObject(NomeVitrine).transform;
            v.SetParent(raiz, false);
            v.position = origem;
            v.rotation = Quaternion.identity;   // frente do braço longo (+Z local) virada para a porta de entrada

            var luzes = new List<Light>();
            MontarBalcao(v);
            MontarVitrineVidro(v, luzes);
            MontarDoces(v);
            MontarDecoracaoTampo(v);
            MontarColisores(v);
            AfastarVasoDaFrente(raiz, v);

            var painel = v.gameObject.AddComponent<Cardapio>();
            painel.textoAcao = "Ver os doces";
            painel.titulo = "Vitrine de Doces";
            painel.texto =
                "CROISSANT DE MANTEIGA ............ R$ 9,00\n" +
                "BRIOCHE ................................... R$ 7,00\n" +
                "CUPCAKE (vários sabores) .......... R$ 11,00\n" +
                "DONUT CONFEITADO ................. R$ 10,00\n" +
                "MACARON (unidade) .................. R$ 6,00\n" +
                "TORTINHA DE FRUTAS VERMELHAS . R$ 14,00\n" +
                "FATIA DE BOLO DA CASA ............ R$ 15,00\n\n" +
                "Tudo feito aqui, toda manhã.";

            // luzes da vitrine obedecem ao interruptor e ao ciclo dia/noite
            if (amb != null)
            {
                var lista = new List<Light>();
                if (amb.luzesInternas != null)
                    foreach (var l in amb.luzesInternas) if (l != null) lista.Add(l);
                lista.AddRange(luzes);
                amb.luzesInternas = lista.ToArray();

                var emiss = new List<string>(amb.materiaisEmissivos ?? new string[0]);
                if (!emiss.Contains(MaterialLed)) emiss.Add(MaterialLed);
                amb.materiaisEmissivos = emiss.ToArray();
                EditorUtility.SetDirty(amb);
            }

            AssetDatabase.SaveAssets();
            return v.gameObject;
        }

        /// <summary>
        /// Formato em S junto com o Balcao_L: o corpo do balcão continua a partir da ponta de trás dele
        /// (mesma largura, mesmo alinhamento) e, na sala dos fundos, dobra para o lado do banheiro
        /// virando a vitrine, com a frente para a porta de entrada.
        /// Origem local = canto de trás/externo da quina (lado do atendente).
        /// </summary>
        static Vector3 Posicionar(Transform raiz)
        {
            // valores do cafe_lumiere.fbx já convertidos para o Unity (usados se algo não for encontrado)
            float xParede = -2.10f, zFundo = -11.0f, chao = 0f;
            float xFrenteTampoBalcao = -3.84f, zFimTampoBalcao = -8.02f;

            var paredes = AcharNoModelo(raiz, "Paredes_Internas");
            if (paredes != null)
            {
                var b = Limites(paredes);
                if (b.size.sqrMagnitude > 0.01f) xParede = b.min.x;
            }
            var piso = AcharNoModelo(raiz, "Piso_Madeira");
            if (piso != null)
            {
                var b = Limites(piso);
                if (b.size.sqrMagnitude > 0.01f) { zFundo = b.min.z; chao = b.max.y; }
            }
            var balcao = AcharNoModelo(raiz, "Balcao_L");
            if (balcao != null)
            {
                var b = Limites(balcao);
                if (b.size.sqrMagnitude > 0.01f) { xFrenteTampoBalcao = b.max.x; zFimTampoBalcao = b.min.z; }
            }

            // corpo do Balcao_L: frente 8 cm atrás da borda do tampo, 61 cm de largura; termina 4 cm antes do tampo
            float xCostasBalcao = xFrenteTampoBalcao - Aba - LargConexao;
            var origem = new Vector3(xCostasBalcao, chao, zFundo + DistParedeFundo);
            zEmenda = (zFimTampoBalcao + AbaLado) - origem.z;
            zEmendaTampo = zFimTampoBalcao - origem.z;
            float xPontaEsquerda = xParede - FolgaParedeLateral;
            comp = Mathf.Max(xVidro1 + 0.12f, xPontaEsquerda - AbaLado - origem.x);
            return origem;
        }

        /// <summary>O vaso Planta_Vaso_02 ficava na passagem, bem na frente do vidro: vai para o lado da vitrine.</summary>
        static void AfastarVasoDaFrente(Transform raiz, Transform v)
        {
            var vaso = AcharNoModelo(raiz, "Planta_Vaso_02");
            if (vaso == null) return;
            var b = Limites(vaso);
            // vai para o vão entre a ponta da vitrine e a parede do banheiro (fecha a área do atendente)
            var alvo = v.TransformPoint(new Vector3(comp + AbaLado + 0.3f, 0f, Prof * 0.4f));
            var desloc = new Vector3(alvo.x - b.center.x, 0f, alvo.z - b.center.z);
            Undo.RecordObject(vaso, "Mover vaso");
            vaso.position += desloc;
        }

        // ------------------------------------------------------------------ corpo no estilo do Balcao_L
        static void MontarBalcao(Transform v)
        {
            var g = Grupo(v, "Balcao");
            float yTopoCorpo = AlturaBalcao - EspTampo;
            float W = LargConexao;

            // rodapé recuado (só nas faces viradas para o cliente)
            Caixa("Rodape_Conexao", g, new Vector3(0.03f, 0f, 0.02f), new Vector3(W - RecuoRodape, AlturaRodape, zEmenda + 0.03f), "Madeira_Escura");
            Caixa("Rodape_Vitrine", g, new Vector3(W - RecuoRodape, 0f, 0.02f), new Vector3(comp - RecuoRodape, AlturaRodape, Prof - RecuoRodape), "Madeira_Escura");

            // corpo: conexão (continua o Balcao_L até a quina), trecho cheio e a parte de baixo da vitrine
            Caixa("Corpo_Conexao", g, new Vector3(0f, AlturaRodape, 0f), new Vector3(W, yTopoCorpo, zEmenda), "Madeira_Media");
            Caixa("Corpo_Ponta", g, new Vector3(xVidro1, AlturaRodape, 0f), new Vector3(comp, yTopoCorpo, Prof), "Madeira_Media");
            Caixa("Corpo_Vitrine", g, new Vector3(xVidro0, AlturaRodape, 0f), new Vector3(xVidro1, 0.38f, Prof), "Madeira_Media");

            // tampo: emenda exatamente na ponta do tampo do Balcao_L (sem sobrepor) e dobra na quina
            Caixa("Tampo_Vitrine", g, new Vector3(-AbaLado, yTopoCorpo, 0f), new Vector3(comp + AbaLado, AlturaBalcao, Prof + Aba), "Tampo_Balcao");
            Caixa("Tampo_Conexao", g, new Vector3(-AbaLado, yTopoCorpo, Prof + Aba), new Vector3(W + Aba, AlturaBalcao, zEmendaTampo), "Tampo_Balcao");

            // molduras de madeira escura (friso de 4 cm, 1,5 cm de relevo), no mesmo ritmo do Balcao_L
            var mol = Grupo(g, "Molduras");
            // na frente da conexão: continua a sequência do balcão (0,8 m de moldura + 0,2 m de vão)
            for (float zb = zEmenda - 0.07f; zb - 0.8f >= Prof + 0.08f; zb -= 1.0f)
                MolduraX(mol, W, +1f, zb - 0.8f, zb, 0.2f, 0.9f);
            MolduraZ(mol, Prof, +1f, xVidro0 + 0.08f, (xVidro0 + xVidro1) * 0.5f - 0.04f, 0.16f, 0.34f);           // embaixo do vidro
            MolduraZ(mol, Prof, +1f, (xVidro0 + xVidro1) * 0.5f + 0.04f, xVidro1 - 0.08f, 0.16f, 0.34f);
            if (comp - xVidro1 > 0.3f) MolduraZ(mol, Prof, +1f, xVidro1 + 0.08f, comp - 0.08f, 0.2f, 0.9f);       // trecho cheio
            MolduraX(mol, comp, +1f, 0.08f, Prof - 0.08f, 0.2f, 0.9f);                                            // ponta do lado do banheiro

            // apoio de pés em latão: continua o tubo do Balcao_L e dobra a quina junto com o S
            var apoio = Grupo(g, "Apoio_Pes");
            const float afast = 0.06f, yTubo = 0.22f, dTubo = 0.04f;
            float xCanto = W + afast, zCanto = Prof + afast;
            float xFim = comp - afast, zIni = zEmenda + 0.08f;   // encosta no tubo que já existe no Balcao_L
            TuboZ("Tubo_Conexao", apoio, zCanto, zIni, yTubo, xCanto, dTubo, "Latao");
            TuboX("Tubo_Vitrine", apoio, xCanto, xFim, yTubo, zCanto, dTubo, "Latao");
            Esfera("Cotovelo", apoio, new Vector3(xCanto, yTubo, zCanto), Vector3.one * dTubo, "Latao");
            Esfera("Ponteira", apoio, new Vector3(xFim, yTubo, zCanto), Vector3.one * 0.046f, "Latao");
            int n = Mathf.Max(2, Mathf.RoundToInt((xFim - xCanto) / 0.6f) + 1);
            for (int i = 0; i < n; i++)
            {
                float x = Mathf.Lerp(xCanto + 0.15f, xFim - 0.06f, i / (float)(n - 1));
                Caixa("Suporte", apoio, new Vector3(x - 0.012f, yTubo - 0.012f, Prof), new Vector3(x + 0.012f, yTubo + 0.012f, zCanto + 0.005f), "Latao");
            }
            for (float z = zCanto + 0.15f; z < zEmenda - 0.1f; z += 0.6f)
                Caixa("Suporte", apoio, new Vector3(W, yTubo - 0.012f, z - 0.012f), new Vector3(xCanto + 0.005f, yTubo + 0.012f, z + 0.012f), "Latao");
        }

        /// <summary>Moldura numa face perpendicular a Z (plano z = zFace), com relevo para o lado <paramref name="sentido"/> (+1 ou -1).</summary>
        static void MolduraZ(Transform pai, float zFace, float sentido, float xa, float xb, float ya, float yb)
        {
            float p = PerfilMoldura, z0 = Mathf.Min(zFace, zFace + sentido * RelevoMoldura), z1 = Mathf.Max(zFace, zFace + sentido * RelevoMoldura);
            Caixa("Friso", pai, new Vector3(xa, ya, z0), new Vector3(xb, ya + p, z1), "Madeira_Escura");
            Caixa("Friso", pai, new Vector3(xa, yb - p, z0), new Vector3(xb, yb, z1), "Madeira_Escura");
            Caixa("Friso", pai, new Vector3(xa, ya + p, z0), new Vector3(xa + p, yb - p, z1), "Madeira_Escura");
            Caixa("Friso", pai, new Vector3(xb - p, ya + p, z0), new Vector3(xb, yb - p, z1), "Madeira_Escura");
        }

        /// <summary>Moldura numa face perpendicular a X (plano x = xFace), com relevo para o lado <paramref name="sentido"/> (+1 ou -1).</summary>
        static void MolduraX(Transform pai, float xFace, float sentido, float za, float zb, float ya, float yb)
        {
            float p = PerfilMoldura, x0 = Mathf.Min(xFace, xFace + sentido * RelevoMoldura), x1 = Mathf.Max(xFace, xFace + sentido * RelevoMoldura);
            Caixa("Friso", pai, new Vector3(x0, ya, za), new Vector3(x1, ya + p, zb), "Madeira_Escura");
            Caixa("Friso", pai, new Vector3(x0, yb - p, za), new Vector3(x1, yb, zb), "Madeira_Escura");
            Caixa("Friso", pai, new Vector3(x0, ya + p, za), new Vector3(x1, yb - p, za + p), "Madeira_Escura");
            Caixa("Friso", pai, new Vector3(x0, ya + p, zb - p), new Vector3(x1, yb - p, zb), "Madeira_Escura");
        }

        // ------------------------------------------------------------------ frente de vidro embutida no balcão
        static void MontarVitrineVidro(Transform v, List<Light> luzes)
        {
            var g = Grupo(v, "Vitrine_Vidro");
            g.localPosition = new Vector3(xVidro0, 0f, 0f);
            float L = CompVitrine, P = Prof, yTopo = AlturaBalcao - EspTampo;

            Caixa("Base", g, new Vector3(0f, 0.38f, 0f), new Vector3(L, YDeck, P), "Madeira_Escura");
            Caixa("Fundo_Espelhado", g, new Vector3(0f, YDeck, 0f), new Vector3(L, yTopo, 0.01f), "Espelho");
            Caixa("Costas", g, new Vector3(0f, 0.38f, -0.015f), new Vector3(L, yTopo, 0f), "Madeira_Media");   // lado do atendente

            // caixilho de madeira escura: travessas e montantes (com um montante no meio)
            Caixa("Travessa_Baixo", g, new Vector3(0f, 0.38f, P - 0.04f), new Vector3(L, YDeck + 0.01f, P + RelevoMoldura), "Madeira_Escura");
            Caixa("Travessa_Cima", g, new Vector3(0f, yTopo - 0.045f, P - 0.04f), new Vector3(L, yTopo, P + RelevoMoldura), "Madeira_Escura");
            foreach (float x in new[] { 0f, L * 0.5f - 0.02f, L - 0.04f })
                Caixa("Montante", g, new Vector3(x, YDeck, P - 0.04f), new Vector3(x + 0.04f, yTopo - 0.045f, P + RelevoMoldura), "Madeira_Escura");

            foreach (var faixa in new[] { new Vector2(0.04f, L * 0.5f - 0.02f), new Vector2(L * 0.5f + 0.02f, L - 0.04f) })
                Caixa("Vidro_Frente", g, new Vector3(faixa.x, YDeck + 0.01f, P - 0.022f), new Vector3(faixa.y, yTopo - 0.045f, P - 0.014f), "Vidro");

            // prateleira de vidro com friso de latão + fitas de LED
            Caixa("Prateleira", g, new Vector3(0f, YPrateleira, 0.012f), new Vector3(L, YPrateleira + 0.01f, P - 0.05f), "Vidro");
            Caixa("Friso_Latao", g, new Vector3(0f, YPrateleira - 0.006f, P - 0.065f), new Vector3(L, YPrateleira + 0.014f, P - 0.05f), "Latao");
            Caixa("LED_Prateleira", g, new Vector3(0.02f, YPrateleira - 0.016f, P - 0.12f), new Vector3(L - 0.02f, YPrateleira - 0.006f, P - 0.095f), MaterialLed);
            Caixa("LED_Topo", g, new Vector3(0.02f, yTopo - 0.01f, P - 0.1f), new Vector3(L - 0.02f, yTopo, P - 0.075f), MaterialLed);

            // luzinhas internas (sem sombra, alcance curto)
            var corLed = new Color(1f, 0.85f, 0.62f);
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject("Luz_Vitrine_" + (i + 1));
                go.transform.SetParent(g, false);
                go.transform.localPosition = new Vector3(L * (0.27f + 0.46f * i), 0.82f, P * 0.55f);
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = corLed;
                l.intensity = 0.5f;
                l.range = 0.9f;
                l.shadows = LightShadows.None;
                luzes.Add(l);
            }
        }

        // ------------------------------------------------------------------ doces
        static void MontarDoces(Transform v)
        {
            var g = Grupo(v, "Doces");
            g.localPosition = new Vector3(xVidro0, 0f, 0f);

            // nível de baixo: croissants, brioches e macarons
            var n1 = Grupo(g, "Nivel_1");
            float y1 = YDeck;
            Caixa("Tabua_Croissants", n1, new Vector3(0.04f, y1, 0.07f), new Vector3(0.36f, y1 + 0.015f, 0.51f), "Madeira_Media");
            for (int lin = 0; lin < 3; lin++)
                for (int c = 0; c < 2; c++)
                    Croissant(n1, new Vector3(0.12f + c * 0.155f, y1 + 0.015f, 0.15f + lin * 0.14f), Rand(-20f, 20f));
            Caixa("Tabua_Brioches", n1, new Vector3(0.40f, y1, 0.07f), new Vector3(0.70f, y1 + 0.015f, 0.51f), "Madeira_Media");
            for (int lin = 0; lin < 4; lin++)
                for (int c = 0; c < 3; c++)
                {
                    var p = new Vector3(0.455f + c * 0.095f + Rand(-0.006f, 0.006f), y1 + 0.015f, 0.13f + lin * 0.105f);
                    Domo("Brioche", n1, p, 0.082f, 0.055f, "Massa_Tostada");
                    Esfera("Brioche_Topo", n1, p + new Vector3(0f, 0.05f, 0f), new Vector3(0.034f, 0.028f, 0.034f), "Massa_Tostada");
                }
            string[] cores = { "Glace_Rosa", "Pistache", "Creme_Chantilly", "Chocolate" };
            Caixa("Bandeja_Macarons", n1, new Vector3(0.74f, y1, 0.07f), new Vector3(CompVitrine - 0.04f, y1 + 0.01f, 0.51f), "Louca_Branca");
            for (int lin = 0; lin < 4; lin++)
                for (int c = 0; c < 4; c++)
                    Macaron(n1, new Vector3(0.78f + c * 0.055f, y1 + 0.01f, 0.13f + lin * 0.105f), cores[(lin + c % 2) % cores.Length]);

            // prateleira: cupcakes na frente, donuts, tortinhas e um bolo atrás
            var n2 = Grupo(g, "Nivel_2");
            float y2 = YPrateleira + 0.01f;
            string[] coberturas = { "Glace_Rosa", "Creme_Chantilly", "Chocolate", "Pistache" };
            for (int i = 0; i < 8; i++)
                Cupcake(n2, new Vector3(0.08f + i * 0.118f, y2, 0.47f), coberturas[i % coberturas.Length], i % 2 == 0);
            Cilindro("Prato_Donuts", n2, new Vector3(0.24f, y2, 0.22f), 0.36f, 0.012f, "Louca_Branca");
            string[] glaces = { "Chocolate", "Glace_Rosa", "Creme_Chantilly" };
            int k = 0;
            foreach (var off in new[] { new Vector2(-0.095f, -0.055f), new Vector2(0f, -0.065f), new Vector2(0.095f, -0.055f),
                                        new Vector2(-0.05f, 0.06f), new Vector2(0.05f, 0.06f) })
                Donut(n2, new Vector3(0.24f + off.x, y2 + 0.012f, 0.22f + off.y), glaces[k++ % glaces.Length]);
            Tortinha(n2, new Vector3(0.52f, y2, 0.17f));
            Tortinha(n2, new Vector3(0.64f, y2, 0.27f));
            Bolo(n2, new Vector3(0.84f, y2, 0.22f), 0.17f, "Chocolate", "Frutas_Vermelhas", true);
        }

        // ------------------------------------------------------------------ decoração do tampo
        static void MontarDecoracaoTampo(Transform v)
        {
            var g = Grupo(v, "Tampo_Decoracao");
            float y = AlturaBalcao;

            // boleiro na quina, pote de biscoitos na conexão; plaquinha na ponta da vitrine
            Boleiro(g, new Vector3(LargConexao * 0.55f, y, Prof * 0.55f), "Creme_Chantilly", "Frutas_Vermelhas");
            PoteBiscoitos(g, new Vector3(LargConexao * 0.55f, y, Mathf.Min(Prof + 0.45f, zEmendaTampo - 0.15f)));

            // plaquinha de lousa apoiada no tampo, com moldura de madeira escura
            float xPlaca = comp - 0.16f, zPlaca = Prof - 0.02f;
            var placa = new GameObject("Plaquinha").transform;
            placa.SetParent(g, false);
            placa.localPosition = new Vector3(xPlaca, y, zPlaca);
            placa.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            Caixa("Moldura", placa, new Vector3(-0.085f, 0f, -0.006f), new Vector3(0.085f, 0.25f, 0.006f), "Madeira_Escura");
            Caixa("Lousa", placa, new Vector3(-0.073f, 0.012f, 0.006f), new Vector3(0.073f, 0.238f, 0.009f), "Lousa");
            CaixaGirada("Pe_Apoio", g, new Vector3(xPlaca, y + 0.085f, zPlaca - 0.071f), new Vector3(0.02f, 0.18f, 0.01f), Quaternion.Euler(18.8f, 0f, 0f), "Madeira_Escura");

            try
            {
                var fonte = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (fonte != null)
                {
                    var tgo = new GameObject("Texto");
                    tgo.transform.SetParent(placa, false);
                    tgo.transform.localPosition = new Vector3(0f, 0.135f, 0.0105f);
                    tgo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    var tm = tgo.AddComponent<TextMesh>();
                    tm.font = fonte;
                    tm.text = "DOCES\nDO DIA";
                    tm.fontSize = 64;
                    tm.characterSize = 0.0045f;
                    tm.anchor = TextAnchor.MiddleCenter;
                    tm.alignment = TextAlignment.Center;
                    tm.color = new Color(0.94f, 0.89f, 0.78f);
                    tgo.GetComponent<MeshRenderer>().sharedMaterial = fonte.material;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("Café Lumière: texto da plaquinha não criado — " + e.Message);
            }
        }

        static void MontarColisores(Transform v)
        {
            var g = Grupo(v, "Colisores");
            void Box(string nome, Vector3 min, Vector3 max)
            {
                var go = new GameObject(nome);
                go.transform.SetParent(g, false);
                var b = go.AddComponent<BoxCollider>();
                b.center = (min + max) * 0.5f;
                b.size = max - min;
            }
            Box("Colisor_Vitrine", new Vector3(-AbaLado, 0f, 0f), new Vector3(comp + AbaLado, AlturaBalcao, Prof + Aba));
            Box("Colisor_Conexao", new Vector3(-AbaLado, 0f, Prof + Aba), new Vector3(LargConexao + Aba, AlturaBalcao, zEmenda));
        }

        // ------------------------------------------------------------------ peças de confeitaria
        static void Croissant(Transform pai, Vector3 p, float giro)
        {
            var c = new GameObject("Croissant").transform;
            c.SetParent(pai, false);
            c.localPosition = p;
            c.localRotation = Quaternion.Euler(0f, giro, 0f);
            Esfera("Meio", c, new Vector3(0f, 0.022f, 0f), new Vector3(0.06f, 0.046f, 0.058f), "Massa_Dourada");
            Esfera("Gomo_E", c, new Vector3(-0.037f, 0.018f, -0.01f), new Vector3(0.046f, 0.036f, 0.044f), "Massa_Dourada");
            Esfera("Gomo_D", c, new Vector3(0.037f, 0.018f, -0.01f), new Vector3(0.046f, 0.036f, 0.044f), "Massa_Dourada");
            Esfera("Ponta_E", c, new Vector3(-0.064f, 0.012f, -0.028f), new Vector3(0.03f, 0.024f, 0.03f), "Massa_Tostada");
            Esfera("Ponta_D", c, new Vector3(0.064f, 0.012f, -0.028f), new Vector3(0.03f, 0.024f, 0.03f), "Massa_Tostada");
        }

        static void Cupcake(Transform pai, Vector3 p, string cobertura, bool cereja)
        {
            var c = new GameObject("Cupcake").transform;
            c.SetParent(pai, false);
            c.localPosition = p;
            Cilindro("Forminha", c, Vector3.zero, 0.058f, 0.042f, "Forminha_Papel");
            Domo("Massa", c, new Vector3(0f, 0.042f, 0f), 0.064f, 0.022f, "Massa_Dourada");
            Domo("Cobertura", c, new Vector3(0f, 0.05f, 0f), 0.058f, 0.045f, cobertura);
            Domo("Cobertura_Topo", c, new Vector3(0f, 0.082f, 0f), 0.032f, 0.028f, cobertura);
            if (cereja) Esfera("Cereja", c, new Vector3(0f, 0.112f, 0f), Vector3.one * 0.018f, "Frutas_Vermelhas");
        }

        static void Donut(Transform pai, Vector3 p, string glace)
        {
            var d = new GameObject("Donut").transform;
            d.SetParent(pai, false);
            d.localPosition = p;
            d.localRotation = Quaternion.Euler(0f, Rand(0f, 360f), 0f);
            var massa = Peca("Massa", d, mToro, "Massa_Dourada");
            massa.localScale = new Vector3(0.09f, 0.09f, 0.09f);
            massa.localPosition = new Vector3(0f, 0.0135f, 0f);
            var cob = Peca("Cobertura", d, mToro, glace);
            cob.localScale = new Vector3(0.088f, 0.06f, 0.088f);
            cob.localPosition = new Vector3(0f, 0.02f, 0f);
        }

        static void Tortinha(Transform pai, Vector3 p)
        {
            var t = new GameObject("Tortinha").transform;
            t.SetParent(pai, false);
            t.localPosition = p;
            Cilindro("Massa", t, Vector3.zero, 0.095f, 0.026f, "Massa_Dourada");
            Cilindro("Creme", t, new Vector3(0f, 0.026f, 0f), 0.08f, 0.005f, "Creme_Chantilly");
            for (int i = 0; i < 7; i++)
            {
                float a = i * Mathf.PI * 2f / 6f;
                var q = i == 6 ? Vector3.zero : new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.024f;
                Esfera("Fruta", t, q + new Vector3(0f, 0.036f, 0f), Vector3.one * 0.019f, "Frutas_Vermelhas");
            }
        }

        static void Macaron(Transform pai, Vector3 p, string cor)
        {
            var m = new GameObject("Macaron").transform;
            m.SetParent(pai, false);
            m.localPosition = p;
            Esfera("Casca_Baixo", m, new Vector3(0f, 0.006f, 0f), new Vector3(0.042f, 0.014f, 0.042f), cor);
            Cilindro("Recheio", m, new Vector3(0f, 0.009f, 0f), 0.037f, 0.007f, "Creme_Chantilly");
            Esfera("Casca_Cima", m, new Vector3(0f, 0.019f, 0f), new Vector3(0.042f, 0.016f, 0.042f), cor);
        }

        static void Bolo(Transform pai, Vector3 p, float diam, string massa, string fruta, bool camadas)
        {
            var b = new GameObject("Bolo").transform;
            b.SetParent(pai, false);
            b.localPosition = p;
            Cilindro("Prato", b, Vector3.zero, diam + 0.05f, 0.01f, "Louca_Branca");
            float h = 0.1f;
            if (camadas)
            {
                Cilindro("Camada_1", b, new Vector3(0f, 0.01f, 0f), diam, h * 0.45f, massa);
                Cilindro("Recheio", b, new Vector3(0f, 0.01f + h * 0.45f, 0f), diam - 0.004f, h * 0.1f, fruta);
                Cilindro("Camada_2", b, new Vector3(0f, 0.01f + h * 0.55f, 0f), diam, h * 0.45f, massa);
            }
            else Cilindro("Massa", b, new Vector3(0f, 0.01f, 0f), diam, h, massa);
            float topo = 0.01f + h;
            int n = 10;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                var q = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (diam * 0.5f - 0.02f);
                Domo("Chantilly", b, q + new Vector3(0f, topo, 0f), 0.026f, 0.022f, "Creme_Chantilly");
                Esfera("Fruta", b, q + new Vector3(0f, topo + 0.025f, 0f), Vector3.one * 0.016f, fruta);
            }
        }

        static void Boleiro(Transform pai, Vector3 p, string massa, string fruta)
        {
            var b = new GameObject("Boleiro").transform;
            b.SetParent(pai, false);
            b.localPosition = p;
            Cilindro("Pe_Base", b, Vector3.zero, 0.12f, 0.01f, "Louca_Branca");
            Cilindro("Haste", b, new Vector3(0f, 0.01f, 0f), 0.03f, 0.09f, "Louca_Branca");
            Cilindro("Prato", b, new Vector3(0f, 0.1f, 0f), 0.27f, 0.012f, "Louca_Branca");
            Bolo(b, new Vector3(0f, 0.112f, 0f), 0.17f, massa, fruta, true);
            var cupula = Domo("Cupula_Vidro", b, new Vector3(0f, 0.112f, 0f), 0.26f, 0.25f, "Vidro");
            cupula.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            Esfera("Pegador", b, new Vector3(0f, 0.37f, 0f), Vector3.one * 0.03f, "Latao");
        }

        static void PoteBiscoitos(Transform pai, Vector3 p)
        {
            var t = new GameObject("Pote_Biscoitos").transform;
            t.SetParent(pai, false);
            t.localPosition = p;
            for (int i = 0; i < 9; i++)
            {
                var q = new Vector3(Rand(-0.015f, 0.015f), 0.006f + i * 0.016f, Rand(-0.015f, 0.015f));
                var b = Cilindro("Biscoito", t, q, 0.085f, 0.012f, i % 3 == 1 ? "Chocolate" : "Massa_Tostada");
                b.localRotation = Quaternion.Euler(Rand(-8f, 8f), Rand(0f, 360f), Rand(-8f, 8f));
            }
            var vidro = Cilindro("Vidro", t, Vector3.zero, 0.13f, 0.2f, "Vidro");
            vidro.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            Cilindro("Tampa", t, new Vector3(0f, 0.2f, 0f), 0.136f, 0.02f, "Madeira_Escura");
            Esfera("Pegador", t, new Vector3(0f, 0.232f, 0f), Vector3.one * 0.03f, "Latao");
        }

        // ------------------------------------------------------------------ primitivas
        static Transform Grupo(Transform pai, string nome)
        {
            var t = new GameObject(nome).transform;
            t.SetParent(pai, false);
            return t;
        }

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

        /// <summary>Cilindro em pé com a base em <paramref name="baseCentro"/>.</summary>
        static Transform Cilindro(string nome, Transform pai, Vector3 baseCentro, float diametro, float altura, string mat)
        {
            var t = Primitiva(PrimitiveType.Cylinder, nome, pai, mat);
            t.localPosition = baseCentro + new Vector3(0f, altura * 0.5f, 0f);
            t.localScale = new Vector3(diametro, altura * 0.5f, diametro);
            return t;
        }

        /// <summary>Tubo horizontal ao longo do eixo X local (de xa até xb).</summary>
        static Transform TuboX(string nome, Transform pai, float xa, float xb, float y, float z, float diametro, string mat)
        {
            var t = Primitiva(PrimitiveType.Cylinder, nome, pai, mat);
            t.localPosition = new Vector3((xa + xb) * 0.5f, y, z);
            t.localRotation = Quaternion.Euler(0f, 0f, 90f);
            t.localScale = new Vector3(diametro, (xb - xa) * 0.5f, diametro);
            return t;
        }

        /// <summary>Tubo horizontal ao longo do eixo Z local (de za até zb).</summary>
        static Transform TuboZ(string nome, Transform pai, float za, float zb, float y, float x, float diametro, string mat)
        {
            var t = Primitiva(PrimitiveType.Cylinder, nome, pai, mat);
            t.localPosition = new Vector3(x, y, (za + zb) * 0.5f);
            t.localRotation = Quaternion.Euler(90f, 0f, 0f);
            t.localScale = new Vector3(diametro, (zb - za) * 0.5f, diametro);
            return t;
        }

        static Transform Esfera(string nome, Transform pai, Vector3 centro, Vector3 tamanho, string mat)
        {
            var t = Primitiva(PrimitiveType.Sphere, nome, pai, mat);
            t.localPosition = centro;
            t.localScale = tamanho;
            return t;
        }

        /// <summary>Meia esfera apoiada na base (diâmetro e altura em metros).</summary>
        static Transform Domo(string nome, Transform pai, Vector3 baseCentro, float diametro, float altura, string mat)
        {
            var t = Peca(nome, pai, mHemisferio, mat);
            t.localPosition = baseCentro;
            t.localScale = new Vector3(diametro, altura * 2f, diametro);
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

        static float Rand(float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }

        // ------------------------------------------------------------------ materiais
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
            CriarPasta(PastaMat);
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

        static void CriarPasta(string caminho)
        {
            if (AssetDatabase.IsValidFolder(caminho)) return;
            string pai = Path.GetDirectoryName(caminho).Replace('\\', '/');
            CriarPasta(pai);
            AssetDatabase.CreateFolder(pai, Path.GetFileName(caminho));
        }

        // ------------------------------------------------------------------ malhas procedurais
        static void PrepararMalhas()
        {
            CriarPasta(PastaModelos);
            if (AssetDatabase.LoadAssetAtPath<Mesh>(CaminhoMalhas) != null) AssetDatabase.DeleteAsset(CaminhoMalhas);

            mHemisferio = Hemisferio(24, 10);
            mToro = Toro(0.34f, 0.16f, 24, 12);

            AssetDatabase.CreateAsset(mHemisferio, CaminhoMalhas);
            AssetDatabase.AddObjectToAsset(mToro, CaminhoMalhas);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Meia esfera de raio 0,5 com a base no pivô (sem tampa de baixo).</summary>
        static Mesh Hemisferio(int seg, int aneis)
        {
            var vs = new List<Vector3>();
            var ns = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            for (int a = 0; a <= aneis; a++)
            {
                float lat = Mathf.PI * 0.5f * a / aneis;          // 0 = borda, PI/2 = topo
                for (int s = 0; s <= seg; s++)
                {
                    float lon = Mathf.PI * 2f * s / seg;
                    var n = new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));
                    vs.Add(n * 0.5f);
                    ns.Add(n);
                    uv.Add(new Vector2((float)s / seg, (float)a / aneis));
                }
            }
            int w = seg + 1;
            for (int a = 0; a < aneis; a++)
                for (int s = 0; s < seg; s++)
                {
                    int i0 = a * w + s, i1 = i0 + 1, i2 = i0 + w, i3 = i2 + 1;
                    tri.AddRange(new[] { i0, i2, i1, i1, i2, i3 });
                }
            return Montar("Vitrine_Hemisferio", vs, ns, uv, tri);
        }

        /// <summary>Toro deitado (rosquinha), centrado no pivô.</summary>
        static Mesh Toro(float rMaior, float rMenor, int seg, int lados)
        {
            var vs = new List<Vector3>();
            var ns = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            for (int s = 0; s <= seg; s++)
            {
                float u = Mathf.PI * 2f * s / seg;
                var dir = new Vector3(Mathf.Cos(u), 0f, Mathf.Sin(u));
                for (int l = 0; l <= lados; l++)
                {
                    float t = Mathf.PI * 2f * l / lados;
                    var n = dir * Mathf.Cos(t) + Vector3.up * Mathf.Sin(t);
                    vs.Add(dir * rMaior + n * rMenor);
                    ns.Add(n);
                    uv.Add(new Vector2((float)s / seg, (float)l / lados));
                }
            }
            int w = lados + 1;
            for (int s = 0; s < seg; s++)
                for (int l = 0; l < lados; l++)
                {
                    int i0 = s * w + l, i1 = i0 + 1, i2 = i0 + w, i3 = i2 + 1;
                    tri.AddRange(new[] { i0, i1, i2, i1, i3, i2 });
                }
            return Montar("Vitrine_Toro", vs, ns, uv, tri);
        }

        static Mesh Montar(string nome, List<Vector3> vs, List<Vector3> ns, List<Vector2> uv, List<int> tri)
        {
            var m = new Mesh { name = nome };
            m.SetVertices(vs);
            m.SetNormals(ns);
            m.SetUVs(0, uv);
            m.SetTriangles(tri, 0);
            m.RecalculateBounds();
            m.RecalculateTangents();
            return m;
        }

        // ------------------------------------------------------------------ utilidades
        static Transform AcharNoModelo(Transform raiz, string nome)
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
