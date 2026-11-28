using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CafeLumiere.EditorTools
{
    /// <summary>
    /// Ferramenta não-destrutiva para aplicar a Opção A (remover acesso ao 2º andar
    /// preservando a fachada externa), carregar faixas da vitrola, anexar o InspetorGrafico
    /// e criar a ReflectionProbe na cena atual sem recriar o CafeLumiere_Cena.
    /// </summary>
    public static class AtualizarCena
    {
        const string PastaMusicas = "Assets/CafeLumiere/MusicasAmbiente";

        [MenuItem("Café Lumière/Aplicar Opção A (Remover 2º Andar) e Atualizar Áudio", false, 3)]
        public static void Executar()
        {
            var cena = SceneManager.GetActiveScene();
            var raizGo = GameObject.Find("CafeLumiere_Cena");
            if (raizGo == null)
            {
                EditorUtility.DisplayDialog("Café Lumière",
                    "Não encontrei 'CafeLumiere_Cena' na cena atual. Rode 'Montar cena completa' primeiro.", "OK");
                return;
            }

            Transform raiz = raizGo.transform;
            Transform modelo = raiz.Find("Cafe_Lumiere_Modelo");
            int desativados = 0;

            if (modelo != null)
            {
                Transform escada = AcharFilho(modelo, "Escada");
                Transform corrimao = AcharFilho(modelo, "Corrimao");
                Transform laje = AcharFilho(modelo, "Laje_Forro");

                if (escada != null && laje != null)
                    MontarCena.CriarTampaVaoEscada(raiz, escada, laje);

                if (escada != null && escada.gameObject.activeSelf) { escada.gameObject.SetActive(false); desativados++; }
                if (corrimao != null && corrimao.gameObject.activeSelf) { corrimao.gameObject.SetActive(false); desativados++; }

                // Desativa mobiliário e luminárias manuais adicionados no 2º andar (y > 2.8m)
                foreach (Transform t in modelo.GetComponentsInChildren<Transform>(true))
                {
                    if (t == modelo) continue;
                    if (t.position.y > 2.8f && (t.name.EndsWith(" (1)", StringComparison.Ordinal) || t.name.EndsWith(" (2)", StringComparison.Ordinal)))
                    {
                        if (t.gameObject.activeSelf)
                        {
                            t.gameObject.SetActive(false);
                            desativados++;
                        }
                    }
                }
            }

            // Desativa Luz_Sotao e limpa referências inválidas em Ambiente.luzesInternas
            Transform luzes = raiz.Find("Luzes");
            if (luzes != null)
            {
                Transform luzSotao = luzes.Find("Luz_Sotao");
                if (luzSotao != null && luzSotao.gameObject.activeSelf)
                {
                    luzSotao.gameObject.SetActive(false);
                    desativados++;
                }

                Transform piso = modelo != null ? AcharFilho(modelo, "Piso_Madeira") : null;
                Transform inicio = modelo != null ? AcharFilho(modelo, "Inicio_Jogador") : null;
                Vector3 centro = piso != null ? BoundsDe(piso).center : new Vector3(3f, 0f, 5f);
                float chaoY = inicio != null ? inicio.position.y : 0f;
                MontarCena.CriarReflectionProbeSalao(luzes, centro, chaoY);
            }

            var amb = UnityEngine.Object.FindAnyObjectByType<Ambiente>();
            if (amb != null && amb.luzesInternas != null)
            {
                var validas = new List<Light>();
                foreach (var l in amb.luzesInternas)
                    if (l != null && l.gameObject.activeInHierarchy) validas.Add(l);
                amb.luzesInternas = validas.ToArray();
                EditorUtility.SetDirty(amb);
            }

            // Garante InspetorGrafico na cena
            if (UnityEngine.Object.FindAnyObjectByType<InspetorGrafico>() == null)
            {
                Transform iface = raiz.Find("Sistemas/Interface") ?? raiz.Find("Sistemas");
                if (iface != null) iface.gameObject.AddComponent<InspetorGrafico>();
            }

            // Carrega faixas na Vitrola e atribui música inicial em AudioAmbiente
            int qtdFaixas = 0;
            if (AssetDatabase.IsValidFolder(PastaMusicas))
            {
                var guids = AssetDatabase.FindAssets("t:AudioClip", new[] { PastaMusicas });
                var lista = new List<AudioClip>();
                foreach (var g in guids)
                {
                    var c = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g));
                    if (c != null) lista.Add(c);
                }
                lista.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
                qtdFaixas = lista.Count;

                var vitrola = UnityEngine.Object.FindAnyObjectByType<Vitrola>();
                if (vitrola != null)
                {
                    vitrola.faixas = lista.ToArray();
                    EditorUtility.SetDirty(vitrola);
                }
                var audioAmb = UnityEngine.Object.FindAnyObjectByType<AudioAmbiente>();
                if (audioAmb != null && audioAmb.musica == null && lista.Count > 0)
                {
                    audioAmb.musica = lista[0];
                    EditorUtility.SetDirty(audioAmb);
                }
            }

            EditorSceneManager.MarkSceneDirty(cena);
            EditorUtility.DisplayDialog(
                "Café Lumière — Opção A Aplicada",
                "Atualização não-destrutiva concluída:\n" +
                "- Objetos do 2º andar/escada desativados: " + desativados + "\n" +
                "- Vão da escada fechado (Tampa_Vao_Escada)\n" +
                "- Reflection_Salao e InspetorGrafico (F2) garantidos\n" +
                "- Faixas carregadas na Vitrola: " + qtdFaixas + "\n\n" +
                "Pressione Ctrl+S para salvar a cena.",
                "OK");
        }

        static Transform AcharFilho(Transform pai, string nome)
        {
            foreach (Transform t in pai.GetComponentsInChildren<Transform>(true))
                if (t.name == nome) return t;
            return null;
        }

        static Bounds BoundsDe(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }
    }
}
