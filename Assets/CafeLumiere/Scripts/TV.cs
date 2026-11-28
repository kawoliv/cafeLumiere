using UnityEngine;

namespace CafeLumiere
{
    /// <summary>TV de tubo: liga/desliga, com a tela piscando enquanto ligada.</summary>
    public class TV : Interagivel
    {
        public Renderer tela;
        public Color corTela = new Color(0.35f, 0.55f, 0.75f);

        bool ligada;
        Material m;
        AudioClip clique;

        void Start()
        {
            clique = SonsProcedurais.Clique();
            if (tela == null) tela = GetComponent<Renderer>();
            if (tela != null)
            {
                m = tela.material;
                m.EnableKeyword("_EMISSION");
            }
            Aplicar(0.05f);
        }

        void Update()
        {
            if (ligada) Aplicar(1.0f + Mathf.PerlinNoise(Time.time * 7f, 0.3f) * 1.6f);
        }

        void OnDestroy()
        {
            if (m != null) Destroy(m);
        }

        void Aplicar(float k)
        {
            if (m != null) m.SetColor("_EmissionColor", corTela * k);
        }

        public override string Texto(Interacao quem) { return ligada ? "Desligar a TV" : "Ligar a TV"; }

        public override void Interagir(Interacao quem)
        {
            ligada = !ligada;
            if (!ligada) Aplicar(0.05f);
            quem.Tocar(clique, 0.8f);
        }
    }
}
