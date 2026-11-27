using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CafeLumiere
{
    /// <summary>
    /// Ciclo dia/noite (tecla N) e interruptor das luzes internas.
    /// Mexe no sol, no céu, na luz ambiente, nas luzes pendentes e nos materiais que brilham.
    /// </summary>
    public class Ambiente : MonoBehaviour
    {
        public static Ambiente I;

        public Light sol;
        public Light[] luzesInternas;
        public Light[] luzesExternas;
        public string[] materiaisEmissivos = { "Lampada", "Vidro_Ambar", "Painel_Iluminado" };
        public bool comecarDeNoite = false;
        public float duracaoTransicao = 3f;

        [Header("Dia")]
        public Color solDia = new Color(1f, 0.92f, 0.80f);
        public float intensidadeSolDia = 1.2f;
        public Color ceuDia = new Color(0.62f, 0.68f, 0.78f);
        public Color horizonteDia = new Color(0.50f, 0.47f, 0.42f);
        public Color chaoDia = new Color(0.22f, 0.19f, 0.16f);

        [Header("Noite")]
        public Color solNoite = new Color(0.50f, 0.60f, 1f);
        public float intensidadeSolNoite = 0.12f;
        public Color ceuNoite = new Color(0.05f, 0.06f, 0.12f);
        public Color horizonteNoite = new Color(0.05f, 0.05f, 0.08f);
        public Color chaoNoite = new Color(0.02f, 0.02f, 0.03f);

        public bool LuzesLigadas { get; private set; }

        float noite, alvoNoite, luzes, alvoLuzes;
        float[] baseInternas, baseExternas;
        readonly List<Material> emissivos = new List<Material>();
        readonly List<Color> corEmissiva = new List<Color>();
        Material ceu;
        float exposicaoCeu = 1.3f;

        void Awake()
        {
            I = this;
            LuzesLigadas = true;
            luzes = alvoLuzes = 1f;
            noite = alvoNoite = comecarDeNoite ? 1f : 0f;
        }

        void Start()
        {
            baseInternas = Intensidades(luzesInternas);
            baseExternas = Intensidades(luzesExternas);

            // cópias dos materiais que brilham, para não alterar os arquivos do projeto
            var copias = new Dictionary<Material, Material>();
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var mats = r.sharedMaterials;
                bool mudou = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || !EhEmissivo(m.name)) continue;
                    Material c;
                    if (!copias.TryGetValue(m, out c))
                    {
                        c = new Material(m);
                        copias[m] = c;
                        emissivos.Add(c);
                        corEmissiva.Add(c.HasProperty("_EmissionColor") ? c.GetColor("_EmissionColor") : Color.white);
                    }
                    mats[i] = c;
                    mudou = true;
                }
                if (mudou) r.sharedMaterials = mats;
            }

            if (RenderSettings.skybox != null)
            {
                ceu = new Material(RenderSettings.skybox);
                RenderSettings.skybox = ceu;
                if (ceu.HasProperty("_Exposure")) exposicaoCeu = ceu.GetFloat("_Exposure");
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            Aplicar();
        }

        static float[] Intensidades(Light[] ls)
        {
            if (ls == null) return new float[0];
            var r = new float[ls.Length];
            for (int i = 0; i < ls.Length; i++) r[i] = ls[i] != null ? ls[i].intensity : 0f;
            return r;
        }

        bool EhEmissivo(string nome)
        {
            foreach (var s in materiaisEmissivos)
                if (nome == s || nome.StartsWith(s + " ")) return true;
            return false;
        }

        public void AlternarLuzes()
        {
            LuzesLigadas = !LuzesLigadas;
            alvoLuzes = LuzesLigadas ? 1f : 0f;
        }

        void Update()
        {
            if (Inp.DiaNoite())
            {
                alvoNoite = alvoNoite > 0.5f ? 0f : 1f;
                HUD.Mensagem(alvoNoite > 0.5f ? "Anoitecendo..." : "Amanhecendo...", 2f);
            }
            bool mudou = false;
            if (!Mathf.Approximately(noite, alvoNoite)) { noite = Mathf.MoveTowards(noite, alvoNoite, Time.deltaTime / duracaoTransicao); mudou = true; }
            if (!Mathf.Approximately(luzes, alvoLuzes)) { luzes = Mathf.MoveTowards(luzes, alvoLuzes, Time.deltaTime * 6f); mudou = true; }
            if (mudou) Aplicar();
        }

        void Aplicar()
        {
            float n = Mathf.SmoothStep(0f, 1f, noite);

            if (sol != null)
            {
                sol.color = Color.Lerp(solDia, solNoite, n);
                sol.intensity = Mathf.Lerp(intensidadeSolDia, intensidadeSolNoite, n);
            }
            RenderSettings.ambientSkyColor = Color.Lerp(ceuDia, ceuNoite, n);
            RenderSettings.ambientEquatorColor = Color.Lerp(horizonteDia, horizonteNoite, n);
            RenderSettings.ambientGroundColor = Color.Lerp(chaoDia, chaoNoite, n);
            if (ceu != null && ceu.HasProperty("_Exposure")) ceu.SetFloat("_Exposure", Mathf.Lerp(exposicaoCeu, 0.06f, n));

            float k = Mathf.Lerp(1f, 1.3f, n) * luzes;
            for (int i = 0; i < baseInternas.Length; i++)
                if (luzesInternas[i] != null) { luzesInternas[i].intensity = baseInternas[i] * k; luzesInternas[i].enabled = luzes > 0.01f; }
            for (int i = 0; i < baseExternas.Length; i++)
                if (luzesExternas[i] != null) luzesExternas[i].intensity = baseExternas[i] * Mathf.Lerp(0.35f, 1f, n);

            float e = Mathf.Lerp(0.6f, 1f, n) * Mathf.Lerp(0.03f, 1f, luzes);
            for (int i = 0; i < emissivos.Count; i++)
                emissivos[i].SetColor("_EmissionColor", corEmissiva[i] * e);
        }
    }
}
