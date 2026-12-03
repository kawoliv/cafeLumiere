using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CafeLumiere.EditorTools
{
    /// <summary>
    /// Menu "Café Lumière > Ajustar piso (ladrilho só atrás do balcão)".
    /// O Piso_Ladrilho do FBX cobre três áreas: atrás do balcão, a sala dos fundos e o banheiro.
    /// Este ajuste esconde a malha original (o colisor continua, para o jogador andar normalmente)
    /// e recria por cima: ladrilho branco atrás do balcão e no banheiro, e piso de madeira na
    /// sala dos fundos, emendando com a faixa de madeira que já existia onde ficava a escada.
    /// Pode ser executado de novo sem duplicar nada.
    /// </summary>
    public static class AjustarPiso
    {
        const string RaizCena = "CafeLumiere_Cena";
        const string NomeGrupo = "Piso_Ajustado";
        const string PastaMat = "Assets/CafeLumiere/Materiais";

        // retângulos do Piso_Ladrilho no cafe_lumiere.fbx, já em coordenadas do Unity (x invertido)
        // (xMin, zMin, xMax, zMax)
        static readonly Vector4 AtrasDoBalcao = new Vector4(-6.00f, -8.40f, -4.55f, -1.40f);
        static readonly Vector4 Banheiro = new Vector4(-2.00f, -11.00f, 0.00f, -9.00f);
        static readonly Vector4 SalaDosFundos = new Vector4(-6.00f, -11.00f, -3.00f, -8.40f);

        [MenuItem("Café Lumière/Ajustar piso (ladrilho só atrás do balcão)", false, 5)]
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
                "Piso ajustado: ladrilho branco só atrás do balcão (e no banheiro); madeira na sala dos fundos.\n\n" +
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

            Placa(grupo, "Ladrilho_Atras_Balcao", AtrasDoBalcao, yTopo, esp, matLadrilho);
            Placa(grupo, "Ladrilho_Banheiro", Banheiro, yTopo, esp, matLadrilho);
            Placa(grupo, "Madeira_Sala_Fundos", SalaDosFundos, yTopo, esp, matMadeira);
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
