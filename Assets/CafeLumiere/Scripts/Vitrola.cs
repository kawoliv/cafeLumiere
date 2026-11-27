using UnityEngine;

namespace CafeLumiere
{
    /// <summary>
    /// Vitrola tipo mala. Ao interagir (E) ela liga e toca a primeira faixa da lista; a cada novo E
    /// passa para a próxima; depois da última, desliga. O disco gira, o braço desce sobre ele e a
    /// música ambiente do café passa a ser a faixa escolhida (o som sai da própria vitrola).
    /// Quando a faixa acaba, ela segue sozinha para a próxima.
    /// </summary>
    public class Vitrola : Interagivel
    {
        [Header("Músicas (arraste os áudios aqui)")]
        public AudioClip[] faixas;
        public bool repetirLista = true;

        [Header("Peças (preenchido pelo Montar Cena)")]
        public Transform disco;
        public Transform braco;
        public AudioAmbiente ambiente;

        [Header("Ajustes")]
        public float velocidadeDisco = 200f;   // graus por segundo
        public float anguloBraco = 34f;        // se o braço girar para o lado errado, troque o sinal
        public float tempoBraco = 1.2f;        // segundos para descer / subir

        int atual = -1;
        bool ligada;
        float posBraco;       // 0 = em repouso, 1 = sobre o disco
        float giro;           // velocidade atual do disco (0..1)
        float inicioFaixa;
        Quaternion bracoRepouso = Quaternion.identity;
        AudioClip clique;

        void Start()
        {
            clique = SonsProcedurais.Clique();
            if (braco != null) bracoRepouso = braco.rotation;
            if (ambiente == null) ambiente = FindFirstObjectByType<AudioAmbiente>();
        }

        void Update()
        {
            posBraco = Mathf.MoveTowards(posBraco, ligada ? 1f : 0f, Time.deltaTime / Mathf.Max(0.1f, tempoBraco));
            giro = Mathf.MoveTowards(giro, ligada ? 1f : 0f, Time.deltaTime * 0.8f);

            if (braco != null)
                braco.rotation = Quaternion.AngleAxis(anguloBraco * Mathf.SmoothStep(0f, 1f, posBraco), Vector3.up) * bracoRepouso;
            if (disco != null && giro > 0.001f)
                disco.rotation = Quaternion.AngleAxis(velocidadeDisco * giro * Time.deltaTime, Vector3.up) * disco.rotation;

            // acabou a faixa: segue para a próxima (ignora se o jogador pausou com a tecla M)
            if (ligada && ambiente != null && !ambiente.Tocando && !ambiente.pausada && Time.time > inicioFaixa + 1f)
            {
                if (atual + 1 < faixas.Length) Tocar(atual + 1);
                else if (repetirLista) Tocar(0);
                else Desligar();
            }
        }

        public override string Texto(Interacao quem)
        {
            if (!ligada) return "Ligar a vitrola";
            if (faixas != null && atual + 1 >= faixas.Length) return "Desligar a vitrola";
            return "Próxima faixa";
        }

        public override void Interagir(Interacao quem)
        {
            if (faixas == null || faixas.Length == 0)
            {
                HUD.Mensagem("A vitrola está sem discos: arraste músicas para o campo 'Faixas' da Vitrola.", 4f);
                return;
            }
            if (ambiente == null)
            {
                HUD.Mensagem("A vitrola não achou o Audio_Ambiente da cena.", 3f);
                return;
            }
            if (!ligada) Tocar(0);
            else if (atual + 1 < faixas.Length) Tocar(atual + 1);
            else Desligar();
        }

        void Tocar(int indice)
        {
            atual = indice;
            ligada = true;
            inicioFaixa = Time.time;
            if (clique != null) AudioSource.PlayClipAtPoint(clique, transform.position, 0.6f);
            ambiente.TocarFaixa(faixas[atual], false);
            HUD.Mensagem("Tocando: " + Nome(faixas[atual]) + "  (" + (atual + 1) + "/" + faixas.Length + ")", 3.5f);
        }

        void Desligar()
        {
            ligada = false;
            atual = -1;
            if (clique != null) AudioSource.PlayClipAtPoint(clique, transform.position, 0.6f);
            if (ambiente != null) ambiente.Parar();
            HUD.Mensagem("Vitrola desligada.", 2f);
        }

        static string Nome(AudioClip c)
        {
            return c == null ? "?" : c.name.Replace('_', ' ');
        }
    }
}
