using UnityEngine;

namespace CafeLumiere
{
    /// <summary>
    /// Porta que abre girando na dobradiça (o pivô do objeto já está na dobradiça,
    /// definido no Blender). Abre sempre para o lado de "pontoInterno".
    /// </summary>
    public class Porta : Interagivel
    {
        public float angulo = 95f;
        public float velocidade = 1.6f;
        public Vector3 pontoInterno;
        public bool tocarSino;
        public AudioClip somAbrir;

        Quaternion fechada, aberta;
        bool estaAberta;
        float t;

        void Start()
        {
            fechada = transform.rotation;
            var r = GetComponent<Renderer>();
            Vector3 centro = r != null ? r.bounds.center : transform.position;
            Vector3 local = centro - transform.position;
            Quaternion a1 = Quaternion.AngleAxis(angulo, Vector3.up) * fechada;
            Quaternion a2 = Quaternion.AngleAxis(-angulo, Vector3.up) * fechada;
            Vector3 c1 = transform.position + Quaternion.AngleAxis(angulo, Vector3.up) * local;
            Vector3 c2 = transform.position + Quaternion.AngleAxis(-angulo, Vector3.up) * local;
            aberta = Vector3.Distance(c1, pontoInterno) < Vector3.Distance(c2, pontoInterno) ? a1 : a2;
            if (somAbrir == null) somAbrir = tocarSino ? SonsProcedurais.Sino() : SonsProcedurais.Porta();
        }

        void Update()
        {
            t = Mathf.MoveTowards(t, estaAberta ? 1f : 0f, Time.deltaTime * velocidade);
            transform.rotation = Quaternion.Slerp(fechada, aberta, Mathf.SmoothStep(0f, 1f, t));
        }

        public override string Texto(Interacao quem) { return estaAberta ? "Fechar porta" : "Abrir porta"; }

        public override void Interagir(Interacao quem)
        {
            estaAberta = !estaAberta;
            if (estaAberta || !tocarSino) AudioSource.PlayClipAtPoint(somAbrir, transform.position, 0.8f);
        }
    }
}
