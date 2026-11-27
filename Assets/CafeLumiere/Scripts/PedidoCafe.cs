using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CafeLumiere
{
    /// <summary>
    /// Fica na máquina de espresso (e o balcão encaminha para cá). Ao pedir, sai vapor,
    /// toca o som da máquina e, depois de alguns segundos, uma xícara aparece no balcão
    /// em frente à banqueta mais próxima do jogador.
    /// </summary>
    public class PedidoCafe : Interagivel
    {
        public ParticleSystem vapor;
        public GameObject modeloXicara;
        public Renderer[] banquetas;
        public float tempoPreparo = 3.5f;
        public int maximoXicaras = 6;

        bool preparando;
        readonly List<GameObject> servidas = new List<GameObject>();
        AudioClip somVapor, somPronto;

        void Start()
        {
            somVapor = SonsProcedurais.Vapor();
            somPronto = SonsProcedurais.Plim();
        }

        public override string Texto(Interacao quem) { return preparando ? "Preparando seu café..." : "Pedir um café"; }

        public override void Interagir(Interacao quem)
        {
            if (!preparando) StartCoroutine(Preparar(quem));
        }

        IEnumerator Preparar(Interacao quem)
        {
            preparando = true;
            HUD.Mensagem("O barista está preparando seu café...", tempoPreparo);
            if (vapor != null) vapor.Play();
            AudioSource.PlayClipAtPoint(somVapor, transform.position, 0.7f);

            yield return new WaitForSeconds(tempoPreparo);

            if (vapor != null) vapor.Stop();
            Vector3 p;
            if (modeloXicara != null && PontoNoBalcao(quem.jogador.transform.position, out p))
            {
                var x = Instantiate(modeloXicara, p, modeloXicara.transform.rotation);
                x.transform.localScale = modeloXicara.transform.lossyScale;
                x.name = "Xicara_Servida";
                foreach (var c in x.GetComponentsInChildren<Collider>()) Destroy(c);
                servidas.Add(x);
                if (servidas.Count > maximoXicaras) { Destroy(servidas[0]); servidas.RemoveAt(0); }
            }
            quem.Tocar(somPronto, 0.6f);
            HUD.Mensagem("Seu café foi servido no balcão. Bon appétit!", 3f);
            preparando = false;
        }

        bool PontoNoBalcao(Vector3 jogador, out Vector3 ponto)
        {
            ponto = Vector3.zero;
            if (banquetas == null || banquetas.Length < 2) return false;

            Vector3 primeira = banquetas[0].bounds.center, ultima = banquetas[banquetas.Length - 1].bounds.center;
            Vector3 eixo = ultima - primeira; eixo.y = 0f;
            Vector3 lado = Vector3.Cross(Vector3.up, eixo.normalized);
            Vector3 paraMaquina = transform.position - primeira; paraMaquina.y = 0f;
            var rm = GetComponent<Renderer>();
            if (rm != null) { paraMaquina = rm.bounds.center - primeira; paraMaquina.y = 0f; }
            if (Vector3.Dot(lado, paraMaquina) < 0f) lado = -lado;

            Renderer maisPerto = null;
            float melhor = float.MaxValue;
            foreach (var b in banquetas)
            {
                if (b == null) continue;
                float d = (b.bounds.center - jogador).sqrMagnitude;
                if (d < melhor) { melhor = d; maisPerto = b; }
            }
            if (maisPerto == null) return false;

            Vector3 alto = maisPerto.bounds.center + lado * 0.55f;
            alto.y = 2.4f;
            RaycastHit hit;
            if (Physics.Raycast(alto, Vector3.down, out hit, 2.4f, ~0, QueryTriggerInteraction.Ignore))
            {
                ponto = hit.point + Vector3.up * 0.002f;
                return true;
            }
            return false;
        }
    }
}
