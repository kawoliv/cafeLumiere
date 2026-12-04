using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CafeLumiere.EditorTools
{
    /// <summary>
    /// Menu "Café Lumière > Ajustar piso (azulejo na área do atendente)".
    /// Deixa azulejo branco em toda a área do atendente — atrás do Balcao_L, no corredor que desce
    /// até a parede do fundo e atrás da vitrine de doces — e madeira na frente da vitrine, onde fica
    /// o cliente. O banheiro continua com azulejo. A malha original do Piso_Ladrilho é escondida
    /// (o colisor continua, para o jogador andar normalmente) e as placas novas são criadas por cima.
    /// O limite de trás da vitrine é lido da posição do objeto "Vitrine_Doces": se mover a vitrine,
    /// rode este menu de novo. Pode ser executado várias vezes sem duplicar nada.
    /// </summary>
    public static class AjustarPiso
    {
        const string RaizCena = "CafeLumiere_Cena";
        const string NomeGrupo = "Piso_Ajustado";
        const string PastaMat = "Assets/CafeLumiere/Materiais";

        // medidas do cafe_lumiere.fbx, já em coordenadas do Unity (x invertido)
        const float XParedeDireita = -6.00f;   // parede atrás do balcão
        const float XParedeBanheiro = -2.10f;  // parede lateral do banheiro (sala dos fundos)
        const float ZParedeFundo = -11.00f;
        const float ZFrenteBalcao = -1.40f;    // onde o azulejo original começava, junto ao braço curto do balcão
        const float XCostasBalcao = -4.55f;    // costas do Balcao_L (o azulejo entra 2 cm por baixo do corpo)
        const float ZLimiteSalaFundos = -8.40f;// onde o piso de madeira do salão termina
        const float XFimFaixaMadeira = -3.00f; // faixa de madeira do modelo onde ficava a escada (-3,0 a -2,0)
        const float ZCostasVitrinePadrao = -9.90f;
        const float Elevacao = 0.002f;         // placas de azulejo 2 mm acima, para não piscar sobre a madeira do modelo
        static readonly Vector4 Banheiro = new Vector4(-2.00f, -11.00f, 0.00f, -9.00f);   // (xMin, zMin, xMax, zMax)

        [MenuItem("Café Lumière/Ajustar piso (azulejo na área do atendente)", false, 5)]
        static void Menu()
        {
            var raizGo = GameObject.Find(RaizCena);
            if (raizGo == null)
            {
                EditorUtility.DisplayDialog("Café Lumière",
                    "Não encontrei 'CafeLumiere_Cena' na cena atual. Rode 'Montar cena completa' primeiro.", "OK");
                return;
            }
            if (!Aplicar(raizGo.transform))
            {
                EditorUtility.DisplayDialog("Café Lumière", "Não encontrei o objeto 'Piso_Ladrilho' no modelo.", "OK");
                return;
            }
            EditorSceneManager.MarkSceneDirty(raizGo.scene);
            EditorUtility.DisplayDialog("Café Lumière",
                "Piso ajustado: azulejo branco em toda a área atrás do balcão e da vitrine (e no banheiro); madeira na frente da vitrine.\n\n" +
                "Pressione Ctrl+S para salvar a cena.", "OK");
        }

        /// <summary>Aplica o ajuste. Também é chamado pelo "Montar cena completa".</summary>
        public static bool Aplicar(Transform raiz)
        {
            Transform ladrilho = null;
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
                if (t.name == "Piso_Ladrilho") { ladrilho = t; break; }
            if (ladrilho == null) return false;

            var antigo = raiz.Find(NomeGrupo);
            if (antigo != null) Object.DestroyImmediate(antigo.gameObject);

            // esconde só o visual da malha original; o MeshCollider continua segurando o jogador
            foreach (var r in ladrilho.GetComponentsInChildren<MeshRenderer>(true)) r.enabled = false;

            var matLadrilho = AssetDatabase.LoadAssetAtPath<Material>(PastaMat + "/Ladrilho.mat");
            var matMadeira = AssetDatabase.LoadAssetAtPath<Material>(PastaMat + "/Piso_Madeira.mat");

            var grupo = new GameObject(NomeGrupo).transform;
            grupo.SetParent(raiz, false);
            float yTopo = 0f, esp = 0.1f;
            var b = ladrilho.GetComponentInChildren<MeshRenderer>(true);
            if (b != null) { yTopo = b.bounds.max.y; esp = Mathf.Max(0.02f, b.bounds.size.y); }

            // limite de trás da vitrine (a origem do objeto Vitrine_Doces fica nas costas dela)
            float zCostasVitrine = ZCostasVitrinePadrao;
            var vitrine = raiz.Find("Vitrine_Doces");
            if (vitrine != null) zCostasVitrine = vitrine.position.z;

            // área do atendente: atrás do balcão + corredor até a parede do fundo
            Placa(grupo, "Azulejo_Atras_Balcao", new Vector4(XParedeDireita, ZParedeFundo, XCostasBalcao, ZFrenteBalcao), yTopo + Elevacao, esp, matLadrilho);
            // área do atendente: atrás da vitrine, até a parede do banheiro
            Placa(grupo, "Azulejo_Atras_Vitrine", new Vector4(XCostasBalcao, ZParedeFundo, XParedeBanheiro, zCostasVitrine), yTopo + Elevacao, esp, matLadrilho);
            Placa(grupo, "Azulejo_Banheiro", Banheiro, yTopo, esp, matLadrilho);
            // área do cliente na frente da vitrine (onde antes havia azulejo do modelo)
            if (zCostasVitrine < ZLimiteSalaFundos)
                Placa(grupo, "Madeira_Frente_Vitrine", new Vector4(XCostasBalcao, zCostasVitrine, XFimFaixaMadeira, ZLimiteSalaFundos), yTopo, esp, matMadeira);
            return true;
        }

        static void Placa(Transform pai, string nome, Vector4 r, float yTopo, float esp, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nome;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(pai, false);
            go.transform.position = new Vector3((r.x + r.z) * 0.5f, yTopo - esp * 0.5f, (r.y + r.w) * 0.5f);
            go.transform.localScale = new Vector3(r.z - r.x, esp, r.w - r.y);
            if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            go.isStatic = true;
        }
    }
}
