using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CafeLumiere.EditorTools
{
    /// <summary>
    /// Menu "Café Lumière > Montar cena completa".
    /// Acha o cafe_lumiere.fbx importado, extrai/ajusta os materiais, coloca colisores,
    /// cria o jogador, as luzes, a chuva, o áudio e as interações. Pode ser executado de novo
    /// a qualquer momento: ele apaga o que criou antes e refaz.
    /// </summary>
    public static class MontarCena
    {
        const string Pasta = "Assets/CafeLumiere";
        const string PastaMat = Pasta + "/Materiais";
        const string PastaTex = Pasta + "/Texturas";
        const string RaizCena = "CafeLumiere_Cena";

        static Dictionary<string, Transform> mapa;
        static List<string> avisos;

        // objetos que NÃO recebem colisor (plantas penduradas, objetos pequenos, folhas, textos)
        static readonly string[] SemColisor =
        {
            "Cesto_", "Trepadeira", "Jiboia", "Vasinho", "Luminaria_Pendente", "Cortina", "Xicara", "Pote_Graos",
            "Sininho", "Cardapio_Linha", "Cardapio_Titulo", "Letreiro_Texto", "Placa_Letra", "Ventilador", "Acucareiro",
            "Porta_Guardanapo", "Planta_Chao", "Cano_", "Plafon", "Arandela", "Quadro_Decorativo", "Relogio",
            "Telefone", "Sifao", "Panela", "Moedor", "Fogao", "Corrimao", "Escada", "Cabideiro", "Porta_Guarda_Chuva",
            "Revisteiro", "Lixeira", "Placa_Pendurada", "Vitrola_"
        };

        [MenuItem("Café Lumière/Montar cena completa", false, 1)]
        public static void Executar()
        {
            if (GameObject.Find(RaizCena) != null)
            {
                bool confirmar = EditorUtility.DisplayDialog(
                    "Café Lumière",
                    "A cena já possui '" + RaizCena + "'. Montar novamente vai apagar e recriar toda a hierarquia a partir do FBX.\n\nDeseja continuar?",
                    "Sim, remontar",
                    "Cancelar");
                if (!confirmar) return;
            }

            avisos = new List<string>();
            string caminhoFbx = AcharModelo();
            if (caminhoFbx == null)
            {
                EditorUtility.DisplayDialog("Café Lumière",
                    "Não achei o cafe_lumiere.fbx no projeto.\n\nArraste o arquivo cafe_lumiere.fbx para a janela Project e rode este menu de novo.", "OK");
                return;
            }

            try
            {
                EditorUtility.DisplayProgressBar("Café Lumière", "Extraindo e ajustando materiais...", 0.1f);
                PrepararMateriais(caminhoFbx);

                EditorUtility.DisplayProgressBar("Café Lumière", "Montando a cena...", 0.4f);
                var modeloAsset = AssetDatabase.LoadAssetAtPath<GameObject>(caminhoFbx);
                Montar(modeloAsset);
            }
            catch (Exception e)
            {
                Debug.LogError("Café Lumière: erro ao montar a cena — " + e);
                EditorUtility.ClearProgressBar();
                EditorUtility.DisplayDialog("Café Lumière", "Deu erro ao montar a cena. Veja a aba Console e me mande a mensagem.\n\n" + e.Message, "OK");
                return;
            }
            EditorUtility.ClearProgressBar();

            string extra = avisos.Count > 0 ? "\n\nAvisos (não impedem de jogar):\n- " + string.Join("\n- ", avisos.ToArray()) : "";
            EditorUtility.DisplayDialog("Café Lumière", "Cena montada!\n\nAperte o botão Play ▶ e ande com WASD + mouse." + extra, "Jogar!");
            foreach (var a in avisos) Debug.LogWarning("Café Lumière: " + a);
        }

        // ------------------------------------------------------------------ modelo e materiais
        static string AcharModelo()
        {
            foreach (var guid in AssetDatabase.FindAssets("cafe_lumiere t:Model"))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) return p;
            }
            return null;
        }

        static void CriarPasta(string caminho)
        {
            if (AssetDatabase.IsValidFolder(caminho)) return;
            string pai = Path.GetDirectoryName(caminho).Replace('\\', '/');
            CriarPasta(pai);
            AssetDatabase.CreateFolder(pai, Path.GetFileName(caminho));
        }

        static void PrepararMateriais(string caminhoFbx)
        {
            CriarPasta(PastaMat);
            CriarPasta(PastaTex);

            bool recarregar = false;
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(caminhoFbx))
            {
                if (asset is Material)
                {
                    string novo = AssetDatabase.GenerateUniqueAssetPath(PastaMat + "/" + asset.name + ".mat");
                    string erro = AssetDatabase.ExtractAsset(asset, novo);
                    if (string.IsNullOrEmpty(erro)) recarregar = true;
                    else avisos.Add("não consegui extrair o material " + asset.name + ": " + erro);
                }
            }
            if (recarregar)
            {
                AssetDatabase.WriteImportSettingsIfDirty(caminhoFbx);
                AssetDatabase.ImportAsset(caminhoFbx, ImportAssetOptions.ForceUpdate);
            }

            // aplica as cores/acabamentos originais do Blender em cada material do projeto
            var porNome = new Dictionary<string, DadosMateriais.Mat>();
            foreach (var d in DadosMateriais.Todos) porNome[d.nome] = d;

            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { PastaMat }))
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (mat == null) continue;
                string baseNome = mat.name;
                DadosMateriais.Mat d;
                if (!porNome.TryGetValue(baseNome, out d)) continue;
                Configurar(mat, d);
                EditorUtility.SetDirty(mat);
            }
            AssetDatabase.SaveAssets();
        }

        internal static void Configurar(Material m, DadosMateriais.Mat d)
        {
            Color cor;
            ColorUtility.TryParseHtmlString(d.hex, out cor);
            cor.a = d.alfa;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", cor);
            if (m.HasProperty("_Color")) m.SetColor("_Color", cor);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", Mathf.Clamp01(1f - d.rugosidade));
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", Mathf.Clamp01(1f - d.rugosidade));
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", d.metal);

            if (d.alfa < 0.999f)
            {
                if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
                if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
                if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", 5f);
                if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", 10f);
                if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                m.SetShaderPassEnabled("ShadowCaster", false);
            }

            if (!string.IsNullOrEmpty(d.emissao))
            {
                Color e;
                ColorUtility.TryParseHtmlString(d.emissao, out e);
                float k = Mathf.Clamp(d.forcaEmissao * 0.35f, 0.6f, 2.5f);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", e * k);
            }
        }

        // ------------------------------------------------------------------ utilidades
        static Transform Achar(string nome)
        {
            Transform t;
            if (mapa.TryGetValue(nome, out t)) return t;
            avisos.Add("objeto não encontrado no modelo: " + nome);
            return null;
        }

        static Bounds Limites(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        static T Pegar<T>(Transform t) where T : Component
        {
            var c = t.GetComponent<T>();
            return c != null ? c : t.gameObject.AddComponent<T>();
        }

        static void GarantirColisor(Transform t)
        {
            if (t.GetComponent<Collider>() != null) return;
            var mf = t.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return;
            var box = t.gameObject.AddComponent<BoxCollider>();
            box.center = mf.sharedMesh.bounds.center;
            Vector3 s = mf.sharedMesh.bounds.size;
            box.size = new Vector3(Mathf.Max(s.x, 0.12f), Mathf.Max(s.y, 0.12f), Mathf.Max(s.z, 0.12f));
        }

        static void CaixaColisora(Transform t)
        {
            foreach (var c in t.GetComponents<Collider>()) UnityEngine.Object.DestroyImmediate(c);
            var mf = t.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return;
            var box = t.gameObject.AddComponent<BoxCollider>();
            box.center = mf.sharedMesh.bounds.center;
            Vector3 s = mf.sharedMesh.bounds.size;
            box.size = new Vector3(Mathf.Max(s.x, 0.12f), Mathf.Max(s.y, 0.12f), Mathf.Max(s.z, 0.12f));
        }

        static bool Comeca(string nome, string[] prefixos)
        {
            foreach (var p in prefixos) if (nome.StartsWith(p, StringComparison.Ordinal)) return true;
            return false;
        }

        static Light CriarLuz(Transform pai, string nome, Vector3 pos, Color cor, float intensidade, float alcance, LightShadows sombra)
        {
            var go = new GameObject(nome);
            go.transform.SetParent(pai, true);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = cor;
            l.intensity = intensidade;
            l.range = alcance;
            l.shadows = sombra;
            return l;
        }

        static Material MaterialParticula(string nome, Texture2D tex)
        {
            string caminho = PastaMat + "/" + nome + ".mat";
            var antigo = AssetDatabase.LoadAssetAtPath<Material>(caminho);
            if (antigo != null) AssetDatabase.DeleteAsset(caminho);

            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            bool urp = sh != null;
            if (!urp) sh = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            var m = new Material(sh);
            m.name = nome;
            if (urp)
            {
                if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
                if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
                if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", 5f);
                if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", 10f);
                if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            }
            else if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            AssetDatabase.CreateAsset(m, caminho);
            return m;
        }

        static Texture2D TexturaSuave()
        {
            string caminho = PastaTex + "/particula_suave.png";
            var existente = AssetDatabase.LoadAssetAtPath<Texture2D>(caminho);
            if (existente != null) return existente;

            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            File.WriteAllBytes(caminho, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(caminho);
            var imp = AssetImporter.GetAtPath(caminho) as TextureImporter;
            if (imp != null)
            {
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(caminho);
        }

        // ------------------------------------------------------------------ montagem
        static void Montar(GameObject modeloAsset)
        {
            var cena = SceneManager.GetActiveScene();

            // apaga o que uma execução anterior criou
            foreach (var go in cena.GetRootGameObjects())
                if (go.name == RaizCena) UnityEngine.Object.DestroyImmediate(go);

            var raiz = new GameObject(RaizCena).transform;

            var modelo = (GameObject)PrefabUtility.InstantiatePrefab(modeloAsset, raiz);
            modelo.name = "Cafe_Lumiere_Modelo";
            modelo.transform.position = Vector3.zero;
            modelo.transform.rotation = Quaternion.identity;
            modelo.transform.localScale = Vector3.one;

            mapa = new Dictionary<string, Transform>();
            foreach (var t in modelo.GetComponentsInChildren<Transform>(true))
                if (!mapa.ContainsKey(t.name)) mapa[t.name] = t;

            // --- colisores
            foreach (var mf in modelo.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || Comeca(mf.name, SemColisor)) continue;
                var mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
            }
            foreach (var t in modelo.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Planta_Chao", StringComparison.Ordinal))
                {
                    var cap = t.gameObject.AddComponent<CapsuleCollider>();
                    cap.center = new Vector3(0f, 0.55f, 0f);
                    cap.radius = 0.24f;
                    cap.height = 1.1f;
                }

            // --- pontos de referência
            Transform inicio = Achar("Inicio_Jogador");
            Transform piso = Achar("Piso_Madeira");
            Transform ruela = Achar("Chao_Ruela");
            Transform fachada = Achar("Parede_Frontal_Terreo");
            Transform portaT = Achar("Porta_Entrada_Folha");

            Vector3 chaoBase = inicio != null ? inicio.position : Vector3.zero;
            float chaoY = chaoBase.y;
            Vector3 centroSalao = piso != null ? Limites(piso).center : new Vector3(3f, 0f, 5f);
            Vector3 pontoFachada = fachada != null ? Limites(fachada).center : Vector3.zero;
            Vector3 dirRua = Vector3.back;
            if (ruela != null)
            {
                dirRua = Limites(ruela).center - pontoFachada;
                dirRua.y = 0f;
                if (dirRua.sqrMagnitude < 0.01f) dirRua = Vector3.back;
                dirRua.Normalize();
            }

            // --- interações
            var sistemas = new GameObject("Sistemas").transform;
            sistemas.SetParent(raiz, false);

            ConfigurarPortas(centroSalao);
            ConfigurarAssentos(chaoY);
            var pedido = ConfigurarCafe();
            ConfigurarCardapios();
            ConfigurarExtras();

            // --- luzes
            var luzes = new GameObject("Luzes").transform;
            luzes.SetParent(raiz, false);
            var internas = new List<Light>();
            var externas = new List<Light>();
            Color quente = new Color(1f, 0.72f, 0.42f);

            for (int i = 1; i <= 12; i++)
            {
                var p = Achar_Silencioso(string.Format("Luminaria_Pendente_{0:00}", i));
                if (p == null) break;
                var b = Limites(p);
                internas.Add(CriarLuz(luzes, "Luz_Pendente_" + i.ToString("00"),
                    new Vector3(b.center.x, b.min.y + 0.05f, b.center.z), quente, 2.4f, 5.5f, LightShadows.None));
            }
            foreach (var nome in new[] { "Plafon_Fundos", "Plafon_Banheiro" })
            {
                var p = Achar_Silencioso(nome);
                if (p == null) continue;
                var b = Limites(p);
                internas.Add(CriarLuz(luzes, "Luz_" + nome, new Vector3(b.center.x, b.min.y - 0.25f, b.center.z),
                    new Color(1f, 0.85f, 0.65f), 1.6f, 4.0f, LightShadows.None));
            }
            var arandela = Achar_Silencioso("Arandela_Externa");
            if (arandela != null)
            {
                var b = Limites(arandela);
                externas.Add(CriarLuz(luzes, "Luz_Arandela", b.center + dirRua * 0.35f, quente, 1.8f, 4.5f, LightShadows.None));
            }

            // Opção A: remove acesso ao 2º andar mantendo fachada externa de sobrado
            var escada = Achar_Silencioso("Escada");
            var corrimao = Achar_Silencioso("Corrimao");
            var laje = Achar_Silencioso("Laje_Forro");
            if (escada != null && laje != null) CriarTampaVaoEscada(raiz, escada, laje);
            if (escada != null) escada.gameObject.SetActive(false);
            if (corrimao != null) corrimao.gameObject.SetActive(false);

            CriarReflectionProbeSalao(luzes, centroSalao, chaoY);

            // --- sol
            Light sol = null;
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sol = l; break; }
            if (sol == null)
            {
                var gs = new GameObject("Sol");
                sol = gs.AddComponent<Light>();
                sol.type = LightType.Directional;
            }
            Vector3 lateral = Vector3.Cross(Vector3.up, dirRua);
            Vector3 viaSol = (-dirRua + lateral * 0.35f + Vector3.down * 0.95f).normalized;
            sol.transform.rotation = Quaternion.LookRotation(viaSol);
            sol.shadows = LightShadows.Soft;
            sol.color = new Color(1f, 0.92f, 0.80f);
            sol.intensity = 1.2f;
            sol.transform.SetParent(luzes, true);

            // --- jogador
            var jogador = CriarJogador(raiz, inicio, portaT, chaoBase, centroSalao, dirRua);

            // --- interface, áudio e ambiente
            var interfaceGo = new GameObject("Interface");
            interfaceGo.transform.SetParent(sistemas, false);
            var hud = interfaceGo.AddComponent<HUD>();
            hud.interacao = jogador.GetComponent<Interacao>();
            interfaceGo.AddComponent<InspetorGrafico>();

            var amb = new GameObject("Ambiente").AddComponent<Ambiente>();
            amb.transform.SetParent(sistemas, false);
            amb.sol = sol;
            amb.luzesInternas = internas.ToArray();
            amb.luzesExternas = externas.ToArray();

            try { MontarVitrine.Criar(raiz, amb); }
            catch (Exception e) { avisos.Add("vitrine de doces não criada: " + e.Message); }
            if (!AjustarPiso.Aplicar(raiz)) avisos.Add("piso não ajustado: Piso_Ladrilho não encontrado");
            if (ConfigurarLixeiras.Aplicar().Count == 0) avisos.Add("nenhuma lixeira encontrada para jogar a xícara");
            try { MontarGato.Criar(raiz); }
            catch (Exception e) { avisos.Add("gato da janela não criado: " + e.Message); }

            var chuva = CriarChuva(sistemas, ruela);
            var som = new GameObject("Audio_Ambiente").AddComponent<AudioAmbiente>();
            som.transform.SetParent(sistemas, false);
            som.chuva = chuva;
            som.jogador = jogador.transform;
            som.pontoFachada = pontoFachada;
            som.direcaoRua = dirRua;
            var tv = Achar_Silencioso("TV_Tubo");
            if (tv != null) som.caixaDeSom = tv;
            ConfigurarVitrola(som);

            // vapor e pedidos
            if (pedido != null)
            {
                var maq = pedido.transform;
                var b = Limites(maq);
                var vaporGo = new GameObject("Vapor");
                vaporGo.transform.SetParent(maq, true);
                vaporGo.transform.position = new Vector3(b.center.x, b.max.y, b.center.z);
                vaporGo.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
                pedido.vapor = ConfigurarVapor(vaporGo);
            }

            PosProcessamento(jogador);

            EditorSceneManager.MarkSceneDirty(cena);
            Selection.activeGameObject = jogador;
        }

        internal static void CriarTampaVaoEscada(Transform raiz, Transform escada, Transform laje)
        {
            var antigo = raiz.Find("Tampa_Vao_Escada");
            if (antigo != null) UnityEngine.Object.DestroyImmediate(antigo.gameObject);

            bool estavaAtiva = escada.gameObject.activeSelf;
            if (!estavaAtiva) escada.gameObject.SetActive(true);
            Bounds bEscada = Limites(escada);
            Bounds bLaje = Limites(laje);
            if (!estavaAtiva) escada.gameObject.SetActive(false);

            if (bEscada.size.sqrMagnitude < 0.001f || bLaje.size.sqrMagnitude < 0.001f) return;

            var tampa = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tampa.name = "Tampa_Vao_Escada";
            tampa.transform.SetParent(raiz, true);
            float espessura = Mathf.Max(bLaje.size.y, 0.08f);
            tampa.transform.position = new Vector3(bEscada.center.x, bLaje.center.y, bEscada.center.z);
            tampa.transform.localScale = new Vector3(bEscada.size.x + 0.16f, espessura, bEscada.size.z + 0.16f);

            var matForro = AssetDatabase.LoadAssetAtPath<Material>(PastaMat + "/Forro_Teto.mat");
            if (matForro != null)
            {
                var r = tampa.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = matForro;
            }
        }

        internal static void CriarReflectionProbeSalao(Transform pai, Vector3 centroSalao, float chaoY)
        {
            var antigo = pai.Find("Reflection_Salao");
            if (antigo != null) UnityEngine.Object.DestroyImmediate(antigo.gameObject);

            var go = new GameObject("Reflection_Salao");
            go.transform.SetParent(pai, true);
            go.transform.position = new Vector3(centroSalao.x, chaoY + 1.6f, centroSalao.z);
            var probe = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.boxProjection = true;
            probe.size = new Vector3(12f, 4.5f, 14f);
        }

        static Transform Achar_Silencioso(string nome)
        {
            Transform t;
            return mapa.TryGetValue(nome, out t) ? t : null;
        }

        // ------------------------------------------------------------------ interações
        static void ConfigurarPortas(Vector3 centroSalao)
        {
            var entrada = Achar("Porta_Entrada_Folha");
            if (entrada != null)
            {
                var p = Pegar<Porta>(entrada);
                p.pontoInterno = centroSalao;
                p.tocarSino = true;
                GarantirColisor(entrada);
            }
            var banheiro = Achar("Porta_Banheiro");
            var vaso = Achar_Silencioso("Vaso_Sanitario");
            if (banheiro != null)
            {
                var p = Pegar<Porta>(banheiro);
                p.pontoInterno = vaso != null ? Limites(vaso).center : centroSalao;
                GarantirColisor(banheiro);
            }
        }

        static void ConfigurarAssentos(float chaoY)
        {
            var balcao = Achar_Silencioso("Balcao_L");
            float xBalcao = balcao != null ? Limites(balcao).center.x : 4f;

            for (int i = 1; i <= 12; i++)
            {
                var banq = Achar_Silencioso("Banqueta_" + i.ToString("00"));
                if (banq == null) continue;
                var b = Limites(banq);
                var a = Pegar<Assento>(banq);
                a.textoSentar = "Sentar no balcão";
                a.posicaoOlhos = new Vector3(b.center.x, chaoY + 1.48f, b.center.z);
                a.olharPara = new Vector3(xBalcao, chaoY + 1.25f, b.center.z);
                GarantirColisor(banq);
            }

            for (int n = 1; n <= 4; n++)
            {
                var mesa = Achar_Silencioso("Mesa_Booth_" + n);
                if (mesa == null) continue;
                Vector3 centroMesa = Limites(mesa).center;
                foreach (var lado in new[] { "A", "B" })
                {
                    var banco = Achar_Silencioso("Banco_Booth_" + n + lado);
                    if (banco == null) continue;
                    var b = Limites(banco);
                    var a = Pegar<Assento>(banco);
                    a.textoSentar = "Sentar no booth";
                    a.posicaoOlhos = new Vector3(b.center.x, chaoY + 1.28f, b.center.z);
                    a.olharPara = new Vector3(centroMesa.x, chaoY + 0.95f, centroMesa.z);
                    GarantirColisor(banco);
                }
            }
        }

        static PedidoCafe ConfigurarCafe()
        {
            var maq = Achar("Maquina_Espresso");
            if (maq == null) return null;
            var pedido = Pegar<PedidoCafe>(maq);
            GarantirColisor(maq);

            var xic = Achar_Silencioso("Xicara_01");
            if (xic != null) pedido.modeloXicara = xic.gameObject;

            var lista = new List<Renderer>();
            for (int i = 1; i <= 12; i++)
            {
                var b = Achar_Silencioso("Banqueta_" + i.ToString("00"));
                if (b == null) continue;
                var r = b.GetComponentInChildren<Renderer>();
                if (r != null) lista.Add(r);
            }
            pedido.banquetas = lista.ToArray();

            foreach (var nome in new[] { "Balcao_L", "Bancada_Traseira" })
            {
                var t = Achar_Silencioso(nome);
                if (t == null) continue;
                var enc = Pegar<Encaminhar>(t);
                enc.alvo = pedido;
                GarantirColisor(t);
            }
            return pedido;
        }

        static void ConfigurarCardapios()
        {
            var quadro = Achar_Silencioso("Quadro_Cardapio");
            if (quadro != null) { Pegar<Cardapio>(quadro); CaixaColisora(quadro); }

            var cavalete = Achar_Silencioso("Cavalete_Cardapio");
            if (cavalete != null)
            {
                var c = Pegar<Cardapio>(cavalete);
                c.titulo = "Café Lumière";
                c.texto = "Hoje na casa:\n\nBLEND DA CASA\nCURRY DO DIA\nTORTA DE MAÇÃ\n\nEntre, está chovendo lá fora!";
                CaixaColisora(cavalete);
            }
        }

        static void ConfigurarVitrola(AudioAmbiente som)
        {
            var baseV = Achar_Silencioso("Vitrola_Base");
            if (baseV == null) return;
            var v = Pegar<Vitrola>(baseV);
            v.disco = Achar_Silencioso("Vitrola_Disco");
            v.braco = Achar_Silencioso("Vitrola_Braco");
            v.ambiente = som;
            CarregarFaixas(v);
            CaixaColisora(baseV);
            foreach (var nome in new[] { "Vitrola_Tampa", "Vitrola_Disco", "Vitrola_Braco" })
            {
                var t = Achar_Silencioso(nome);
                if (t == null) continue;
                CaixaColisora(t);
                Pegar<Encaminhar>(t).alvo = v;
            }
            som.caixaDeSom = baseV;   // a música passa a sair da vitrola
        }

        const string PastaMusicas = "Assets/CafeLumiere/MusicasAmbiente";

        static void CarregarFaixas(Vitrola v)
        {
            if (!AssetDatabase.IsValidFolder(PastaMusicas)) AssetDatabase.CreateFolder("Assets/CafeLumiere", "MusicasAmbiente");
            var guids = AssetDatabase.FindAssets("t:AudioClip", new[] { PastaMusicas });
            var lista = new List<AudioClip>();
            foreach (var g in guids)
            {
                var c = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g));
                if (c != null) lista.Add(c);
            }
            lista.Sort((a, b) => string.Compare(a.name, b.name, System.StringComparison.OrdinalIgnoreCase));
            v.faixas = lista.ToArray();
            EditorUtility.SetDirty(v);
        }

        [MenuItem("Café Lumière/Carregar faixas na vitrola", false, 2)]
        static void MenuCarregarFaixas()
        {
            var v = UnityEngine.Object.FindFirstObjectByType<Vitrola>();
            if (v == null)
            {
                EditorUtility.DisplayDialog("Café Lumière", "Não achei a vitrola na cena. Rode antes 'Café Lumière → Montar cena completa'.", "OK");
                return;
            }
            CarregarFaixas(v);
            EditorSceneManager.MarkSceneDirty(v.gameObject.scene);
            EditorUtility.DisplayDialog("Café Lumière", "Faixas carregadas na vitrola: " + v.faixas.Length + "\n(pasta " + PastaMusicas + "). Salve a cena com Ctrl+S.", "OK");
        }

        static void ConfigurarExtras()
        {
            var inter = Achar_Silencioso("Interruptor");
            if (inter != null) { Pegar<Interruptor>(inter); CaixaColisora(inter); }

            var tubo = Achar_Silencioso("TV_Tubo");
            var tela = Achar_Silencioso("TV_Tela");
            if (tubo != null)
            {
                var tv = Pegar<TV>(tubo);
                if (tela != null) tv.tela = tela.GetComponent<Renderer>();
                GarantirColisor(tubo);
                if (tela != null)
                {
                    CaixaColisora(tela);
                    Pegar<Encaminhar>(tela).alvo = tv;
                }
            }

            var maq = Achar_Silencioso("Maquina_Bebidas");
            if (maq != null) { Pegar<MaquinaBebidas>(maq); GarantirColisor(maq); }
        }

        // ------------------------------------------------------------------ jogador
        static GameObject CriarJogador(Transform raiz, Transform inicio, Transform porta, Vector3 chaoBase, Vector3 centroSalao, Vector3 dirRua)
        {
            Vector3 pos = inicio != null ? inicio.position : (porta != null ? Limites(porta).center + dirRua * 2f : Vector3.zero);
            pos.y = chaoBase.y + 0.05f;
            Vector3 olhar = porta != null ? Limites(porta).center - pos : -dirRua;
            olhar.y = 0f;
            if (olhar.sqrMagnitude < 0.01f) olhar = -dirRua;

            var go = new GameObject("Jogador");
            go.transform.SetParent(raiz, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(olhar);

            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.28f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.3f;
            cc.slopeLimit = 50f;
            cc.skinWidth = 0.03f;

            // reaproveita a câmera da cena (já vem com as configurações do URP)
            Camera cam = null;
            foreach (var c in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (c.gameObject.scene == SceneManager.GetActiveScene() && c.transform.root.name != RaizCena) { cam = c; break; }
            if (cam == null)
            {
                var cg = new GameObject("Camera_Jogador");
                cam = cg.AddComponent<Camera>();
                cg.AddComponent<AudioListener>();
                cg.tag = "MainCamera";
            }
            cam.name = "Camera_Jogador";
            cam.transform.SetParent(go.transform, false);
            cam.transform.localPosition = new Vector3(0f, 1.62f, 0f);
            cam.transform.localRotation = Quaternion.identity;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 200f;
            cam.fieldOfView = 70f;
            cam.clearFlags = CameraClearFlags.Skybox;
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();

            var ctrl = go.AddComponent<ControladorJogador>();
            ctrl.cameraJogador = cam.transform;
            var inter = go.AddComponent<Interacao>();
            inter.jogador = ctrl;
            inter.cam = cam;
            go.AddComponent<AudioSource>();
            return go;
        }

        // ------------------------------------------------------------------ partículas
        static ParticleSystem CriarChuva(Transform pai, Transform ruela)
        {
            var go = new GameObject("Chuva");
            go.transform.SetParent(pai, false);
            Vector3 centro = new Vector3(3f, 0f, -8f);
            Vector3 tam = new Vector3(14f, 0f, 9f);
            if (ruela != null)
            {
                var b = Limites(ruela);
                centro = new Vector3(b.center.x, b.max.y, b.center.z);
                tam = new Vector3(Mathf.Min(b.size.x, 30f), 0f, Mathf.Min(b.size.z, 20f));
            }
            go.transform.position = centro + Vector3.up * 7f;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 0.75f;
            main.startSpeed = 11f;
            main.startSize = 0.025f;
            main.startColor = new Color(0.78f, 0.86f, 1f, 0.38f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 4000;

            var em = ps.emission;
            em.rateOverTime = 1400f;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(tam.x, tam.z, 0.1f);

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = 1f;
            r.velocityScale = 0.03f;
            r.sharedMaterial = MaterialParticula("Particula_Chuva", TexturaSuave());
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        static ParticleSystem ConfigurarVapor(GameObject go)
        {
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 1.4f;
            main.startSpeed = 0.3f;
            main.startSize = 0.09f;
            main.startColor = new Color(1f, 1f, 1f, 0.35f);
            main.gravityModifier = -0.04f;
            main.maxParticles = 120;

            var em = ps.emission;
            em.rateOverTime = 22f;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 12f;
            sh.radius = 0.04f;

            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 2.4f)));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = MaterialParticula("Particula_Vapor", TexturaSuave());
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        // ------------------------------------------------------------------ pós-processamento (por reflexão, para não depender da versão do URP)
        static Type TipoURP(string nome)
        {
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = a.GetType("UnityEngine.Rendering.Universal." + nome);
                if (t != null) return t;
            }
            return null;
        }

        static void Param(VolumeComponent c, string campo, object valor)
        {
            var f = c.GetType().GetField(campo);
            if (f == null) { avisos.Add("pós-processamento: campo " + campo + " não existe nesta versão"); return; }
            object p = f.GetValue(c);
            var pv = p.GetType().GetProperty("value");
            var po = p.GetType().GetProperty("overrideState");
            if (pv == null || po == null) return;
            object v = valor;
            if (pv.PropertyType.IsEnum && valor is string) v = Enum.Parse(pv.PropertyType, (string)valor);
            pv.SetValue(p, v, null);
            po.SetValue(p, true, null);
        }

        static void PosProcessamento(GameObject jogador)
        {
            try
            {
                var cam = jogador.GetComponentInChildren<Camera>();
                var tcam = TipoURP("UniversalAdditionalCameraData");
                if (cam != null && tcam != null)
                {
                    var d = cam.GetComponent(tcam);
                    if (d == null) d = cam.gameObject.AddComponent(tcam);
                    var prop = tcam.GetProperty("renderPostProcessing");
                    if (prop != null) prop.SetValue(d, true, null);
                }

                string caminho = Pasta + "/PerfilCafeLumiere.asset";
                if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(caminho) != null) AssetDatabase.DeleteAsset(caminho);
                var perfil = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(perfil, caminho);

                Action<string, Action<VolumeComponent>> adicionar = (nome, config) =>
                {
                    var t = TipoURP(nome);
                    if (t == null) { avisos.Add("efeito " + nome + " indisponível nesta versão do URP"); return; }
                    var comp = perfil.Add(t, true);
                    AssetDatabase.AddObjectToAsset(comp, perfil);
                    config(comp);
                };

                adicionar("Tonemapping", c => Param(c, "mode", "ACES"));
                adicionar("Bloom", c => { Param(c, "threshold", 0.95f); Param(c, "intensity", 0.9f); Param(c, "scatter", 0.7f); });
                adicionar("Vignette", c => { Param(c, "intensity", 0.24f); Param(c, "smoothness", 0.4f); });
                adicionar("ColorAdjustments", c => { Param(c, "postExposure", 0.15f); Param(c, "contrast", 8f); Param(c, "saturation", 6f); Param(c, "colorFilter", new Color(1f, 0.96f, 0.9f)); });
                adicionar("WhiteBalance", c => Param(c, "temperature", 10f));

                EditorUtility.SetDirty(perfil);
                AssetDatabase.SaveAssets();

                Volume vol = UnityEngine.Object.FindFirstObjectByType<Volume>();
                if (vol == null)
                {
                    var g = new GameObject("Pos_Processamento");
                    vol = g.AddComponent<Volume>();
                    vol.isGlobal = true;
                }
                vol.sharedProfile = perfil;
            }
            catch (Exception e)
            {
                avisos.Add("pós-processamento não aplicado: " + e.Message);
            }
        }
    }
}
