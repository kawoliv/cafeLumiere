using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CafeLumiere.EditorTools
{
    /// <summary>
    /// Menu "Café Lumière > Configurar lixeiras".
    /// Procura na cena todo objeto cujo nome contenha "Lixeira", "Lixo" ou "Trash" (a do modelo e
    /// qualquer outra que você tenha colocado), adiciona o componente Lixeira e garante um colisor,
    /// para o jogador poder jogar a xícara vazia nela (mirar + E).
    /// Para usar uma lixeira com outro nome, basta adicionar o componente "Lixeira" nela pelo Inspector.
    /// </summary>
    public static class ConfigurarLixeiras
    {
        static readonly string[] Palavras = { "lixeira", "lixo", "trash" };

        [MenuItem("Café Lumière/Configurar lixeiras", false, 6)]
        static void Menu()
        {
            var nomes = Aplicar();
            if (nomes.Count == 0)
            {
                EditorUtility.DisplayDialog("Café Lumière",
                    "Não encontrei nenhum objeto com \"Lixeira\" ou \"Lixo\" no nome.\n\n" +
                    "Renomeie a lata de lixo ou adicione nela o componente \"Lixeira\" pelo Inspector.", "OK");
                return;
            }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("Café Lumière",
                "Lixeiras configuradas (" + nomes.Count + "):\n• " + string.Join("\n• ", nomes) +
                "\n\nPressione Ctrl+S para salvar a cena.", "OK");
        }

        /// <summary>Configura as lixeiras da cena ativa. Também é chamado pelo "Montar cena completa".</summary>
        public static List<string> Aplicar()
        {
            var nomes = new List<string>();
            var escolhidas = new List<Transform>();
            foreach (var raiz in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
                {
                    if (!EhLixeira(t.name)) continue;
                    bool dentroDeOutra = false;
                    foreach (var e in escolhidas) if (t != e && t.IsChildOf(e)) { dentroDeOutra = true; break; }
                    if (dentroDeOutra) continue;            // ex.: "Lixeira/Lixeira_Tampa" — só o objeto de cima
                    escolhidas.Add(t);
                }

            foreach (var t in escolhidas)
            {
                if (t.GetComponent<Lixeira>() == null) Undo.AddComponent<Lixeira>(t.gameObject);
                GarantirColisor(t);
                nomes.Add(t.name);
            }
            return nomes;
        }

        static bool EhLixeira(string nome)
        {
            string n = nome.ToLowerInvariant();
            foreach (var p in Palavras) if (n.Contains(p)) return true;
            return false;
        }

        static void GarantirColisor(Transform t)
        {
            if (t.GetComponentInChildren<Collider>(true) != null) return;
            var mf = t.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                Undo.AddComponent<BoxCollider>(t.gameObject);   // o BoxCollider se ajusta sozinho ao tamanho da malha
                return;
            }
            foreach (var filho in t.GetComponentsInChildren<MeshFilter>(true))
                if (filho.sharedMesh != null && filho.GetComponent<Collider>() == null)
                    Undo.AddComponent<BoxCollider>(filho.gameObject);
        }
    }
}
