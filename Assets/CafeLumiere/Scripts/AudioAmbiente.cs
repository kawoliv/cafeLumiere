using UnityEngine;

namespace CafeLumiere
{
    /// <summary>
    /// Som de chuva (gerado por código, abafado quando o jogador está dentro do café),
    /// partículas de chuva na ruela (tecla R) e música ambiente opcional (tecla M).
    /// Para ter música: arraste um arquivo de áudio (ex.: jazz CC0) para o campo "Musica".
    /// </summary>
    public class AudioAmbiente : MonoBehaviour
    {
        public ParticleSystem chuva;
        public AudioClip musica;
        [Range(0f, 1f)] public float volumeChuva = 0.45f;
        [Range(0f, 1f)] public float volumeMusica = 0.35f;
        public bool comecarChovendo = true;
        public bool comecarComMusica = true;

        [Header("Preenchido pelo Montar Cena")]
        public Transform jogador;
        public Vector3 pontoFachada;
        public Vector3 direcaoRua = Vector3.back;
        public Transform caixaDeSom;

        /// <summary>Verdadeiro quando o jogador pausou a música com a tecla M.</summary>
        [System.NonSerialized] public bool pausada;
        public bool Tocando { get { return fonteMusica != null && fonteMusica.isPlaying; } }
        public bool Chovendo { get { return chovendo; } }

        AudioSource fonteChuva, fonteMusica;
        AudioLowPassFilter abafador;
        bool chovendo;
        float volChuvaAtual;

        void Start()
        {
            var go = new GameObject("Som_Chuva");
            go.transform.SetParent(transform, false);
            fonteChuva = go.AddComponent<AudioSource>();
            fonteChuva.clip = SonsProcedurais.Chuva();
            fonteChuva.loop = true;
            fonteChuva.spatialBlend = 0f;
            fonteChuva.volume = 0f;
            fonteChuva.Play();
            abafador = go.AddComponent<AudioLowPassFilter>();

            var alvo = caixaDeSom != null ? caixaDeSom : transform;
            fonteMusica = alvo.gameObject.AddComponent<AudioSource>();
            fonteMusica.loop = true;
            fonteMusica.spatialBlend = 0.7f;
            fonteMusica.minDistance = 3f;
            fonteMusica.maxDistance = 25f;
            fonteMusica.volume = volumeMusica;
            fonteMusica.clip = musica;
            if (musica != null && comecarComMusica) fonteMusica.Play();

            DefinirChuva(comecarChovendo, false);
        }

        /// <summary>Troca a música ambiente (usado pela vitrola).</summary>
        public void TocarFaixa(AudioClip clipe, bool repetir)
        {
            musica = clipe;
            if (fonteMusica == null) return;
            fonteMusica.Stop();
            fonteMusica.clip = clipe;
            fonteMusica.loop = repetir;
            pausada = false;
            if (clipe != null) fonteMusica.Play();
        }

        public void Parar()
        {
            if (fonteMusica != null) fonteMusica.Stop();
            pausada = false;
        }

        void DefinirChuva(bool ligar, bool avisar)
        {
            chovendo = ligar;
            if (chuva != null)
            {
                if (ligar) chuva.Play();
                else chuva.Stop();
            }
            if (avisar) HUD.Mensagem(ligar ? "Começou a chover..." : "A chuva parou.", 2f);
        }

        void Update()
        {
            if (Inp.Chuva()) DefinirChuva(!chovendo, true);
            if (Inp.Musica())
            {
                if (musica == null)
                    HUD.Mensagem("Sem música: arraste um áudio no campo 'Musica' do objeto Ambiente.", 4f);
                else if (fonteMusica.isPlaying) { fonteMusica.Pause(); pausada = true; }
                else if (pausada && fonteMusica.clip == musica) { fonteMusica.UnPause(); pausada = false; }
                else { fonteMusica.clip = musica; fonteMusica.Play(); pausada = false; }
            }

            bool dentro = jogador != null && Vector3.Dot(jogador.position - pontoFachada, direcaoRua) < 0f;
            float alvoVol = chovendo ? volumeChuva * (dentro ? 0.55f : 1f) : 0f;
            volChuvaAtual = Mathf.MoveTowards(volChuvaAtual, alvoVol, Time.deltaTime * 0.5f);
            fonteChuva.volume = volChuvaAtual;
            abafador.cutoffFrequency = Mathf.Lerp(abafador.cutoffFrequency, dentro ? 900f : 18000f, Time.deltaTime * 4f);
            fonteMusica.volume = volumeMusica;
        }
    }
}
