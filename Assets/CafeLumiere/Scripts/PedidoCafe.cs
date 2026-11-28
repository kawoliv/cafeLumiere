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
            if (modeloXicara != null && PontoNoBalcao(quem.jogador.transform.position, quem.jogador.transform, out p))
            {
                var x = Instantiate(modeloXicara, p, modeloXicara.transform.rotation);
                x.transform.localScale = modeloXicara.transform.lossyScale;
                x.name = "Xicara_Servida";
                foreach (var c in x.GetComponentsInChildren<Collider>()) Destroy(c);
                var box = x.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.035f, 0f);
                box.size = new Vector3(0.13f, 0.07f, 0.13f);
                var xc = x.AddComponent<XicaraCafe>();
                var vr = vapor != null ? vapor.GetComponent<ParticleSystemRenderer>() : null;
                xc.ConfigurarVapor(vr != null ? vr.sharedMaterial : null);
                servidas.Add(x);
                servidas.RemoveAll(item => item == null);
                while (servidas.Count > maximoXicaras)
                {
                    int remover = -1;
                    for (int i = 0; i < servidas.Count; i++)
                    {
                        var xic = servidas[i].GetComponent<XicaraCafe>();
                        if (xic == null || !xic.SendoSegurada) { remover = i; break; }
                    }
                    if (remover < 0) break;
                    Destroy(servidas[remover]);
                    servidas.RemoveAt(remover);
                }
            }
            quem.Tocar(somPronto, 0.6f);
            HUD.Mensagem("Seu café foi servido no balcão. Bon appétit!", 3f);
            preparando = false;
        }

        bool PontoNoBalcao(Vector3 jogador, Transform raizJogador, out Vector3 ponto)
        {
            ponto = Vector3.zero;
            if (banquetas == null || banquetas.Length < 2) return false;

            Renderer primeiraR = null, ultimaR = null;
            foreach (var b in banquetas)
            {
                if (b == null) continue;
                if (primeiraR == null) primeiraR = b;
                ultimaR = b;
            }
            if (primeiraR == null || ultimaR == null || primeiraR == ultimaR) return false;

            Vector3 primeira = primeiraR.bounds.center, ultima = ultimaR.bounds.center;
            Vector3 eixo = ultima - primeira; eixo.y = 0f;
            if (eixo.sqrMagnitude < 0.0001f) return false;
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
            var hits = Physics.RaycastAll(alto, Vector3.down, 2.4f, ~0, QueryTriggerInteraction.Ignore);
            float melhorDist = float.MaxValue;
            RaycastHit melhorHit = default(RaycastHit);
            bool achou = false;
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                if (h.collider == null) continue;
                if (raizJogador != null && h.collider.transform.IsChildOf(raizJogador)) continue;
                if (h.collider.GetComponentInParent<XicaraCafe>() != null) continue;
                if (h.distance < melhorDist) { melhorDist = h.distance; melhorHit = h; achou = true; }
            }
            if (achou)
            {
                ponto = melhorHit.point + Vector3.up * 0.002f;
                return true;
            }
            return false;
        }
    }
}
