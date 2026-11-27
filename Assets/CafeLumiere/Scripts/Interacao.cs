using UnityEngine;

namespace CafeLumiere
{
    /// <summary>
    /// Fica no jogador: lança um raio a partir da câmera e descobre em que objeto
    /// interagível ele está mirando.
    /// </summary>
    public class Interacao : MonoBehaviour
    {
        public float alcance = 2.6f;
        public ControladorJogador jogador;
        public Camera cam;
        public AudioSource fonte;

        public Interagivel Alvo { get; private set; }
        public Assento AssentoAtual { get; set; }

        void Awake()
        {
            if (jogador == null) jogador = GetComponent<ControladorJogador>();
            if (cam == null) cam = GetComponentInChildren<Camera>();
            if (fonte == null) fonte = GetComponent<AudioSource>();
            if (fonte == null) fonte = gameObject.AddComponent<AudioSource>();
            fonte.playOnAwake = false;
            fonte.spatialBlend = 0f;
        }

        // pequena tolerância: o alvo some só se ficar 0,25 s sem ser visto (evita piscar)
        public float tolerancia = 0.12f;
        public float memoria = 0.25f;
        float ultimoVisto = -10f;

        /// <summary>Texto de diagnóstico (tecla F1): o que o raio está acertando.</summary>
        public string UltimoAcerto { get; private set; }

        void Update()
        {
            if (jogador.Bloqueado) return;

            if (AssentoAtual != null && Inp.Pular())
            {
                AssentoAtual.Levantar(this);
                return;
            }

            if (Inp.Interagir())
            {
                if (Alvo != null) Alvo.Interagir(this);
                else if (AssentoAtual != null) AssentoAtual.Levantar(this);
            }
        }

        // roda depois que o jogador já andou e girou neste quadro, então a mira está atualizada
        void LateUpdate()
        {
            Interagivel achado = null;
            UltimoAcerto = "nada";
            if (!jogador.Bloqueado && cam != null)
            {
                Physics.SyncTransforms();
                var raio = new Ray(cam.transform.position, cam.transform.forward);
                achado = Procurar(raio, 0f);
                if (achado == null) achado = Procurar(raio, tolerancia);
            }

            if (achado != null) { Alvo = achado; ultimoVisto = Time.time; }
            else if (Time.time - ultimoVisto > memoria || jogador.Bloqueado) Alvo = null;
        }

        Interagivel Procurar(Ray raio, float raioEsfera)
        {
            RaycastHit[] hits = raioEsfera > 0f
                ? Physics.SphereCastAll(raio, raioEsfera, alcance, ~0, QueryTriggerInteraction.Ignore)
                : Physics.RaycastAll(raio, alcance, ~0, QueryTriggerInteraction.Ignore);

            float melhor = float.MaxValue;
            Interagivel resultado = null;
            string nomeMaisPerto = null;
            float distMaisPerto = 0f;
            bool achouAlgo = false;

            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                if (h.collider == null) continue;
                if (h.collider.transform.IsChildOf(transform)) continue;          // o próprio jogador
                var it = h.collider.GetComponentInParent<Interagivel>();
                if (it != null && it == AssentoAtual) continue;                     // o assento em que está sentado
                if (h.distance < melhor)
                {
                    melhor = h.distance;
                    resultado = it;
                    nomeMaisPerto = h.collider.name;
                    distMaisPerto = h.distance;
                    achouAlgo = true;
                }
            }
            if (achouAlgo && (resultado != null || UltimoAcerto == "nada"))
                UltimoAcerto = nomeMaisPerto + " (" + distMaisPerto.ToString("0.0") + " m)" + (resultado != null ? " [interativo]" : "");
            return resultado;
        }

        public string TextoAtual()
        {
            if (Alvo != null) return Alvo.Texto(this);
            if (AssentoAtual != null) return "Levantar";
            return null;
        }

        public void Tocar(AudioClip clip, float volume = 1f)
        {
            if (clip != null) fonte.PlayOneShot(clip, volume);
        }
    }
}
