using System.Collections;
using UnityEngine;

namespace CafeLumiere
{
    /// <summary>
    /// Fica no jogador: lança um raio a partir da câmera e descobre em que objeto
    /// interagível ele está mirando, além de gerenciar a xícara de café na mão.
    /// </summary>
    public class Interacao : MonoBehaviour
    {
        public float alcance = 2.6f;
        public ControladorJogador jogador;
        public Camera cam;
        public AudioSource fonte;

        public Interagivel Alvo { get; private set; }
        public Assento AssentoAtual { get; set; }
        public XicaraCafe XicaraNaMao { get; private set; }
        public bool PodePousarCafe { get; private set; }
        public bool Bebendo { get; private set; }

        Transform pontoMao;
        readonly Vector3 basePontoMao = new Vector3(0.24f, -0.17f, 0.36f);
        float tempoSway;
        AudioClip somGole, somLouca;

        void Awake()
        {
            if (jogador == null) jogador = GetComponent<ControladorJogador>();
            if (cam == null) cam = GetComponentInChildren<Camera>();
            if (fonte == null) fonte = GetComponent<AudioSource>();
            if (fonte == null) fonte = gameObject.AddComponent<AudioSource>();
            fonte.playOnAwake = false;
            fonte.spatialBlend = 0f;
            somGole = SonsProcedurais.Gole();
            somLouca = SonsProcedurais.Louca();
        }

        void Start()
        {
            GarantirPontoMao();
        }

        Transform GarantirPontoMao()
        {
            if (pontoMao != null) return pontoMao;
            if (cam == null) cam = GetComponentInChildren<Camera>();
            if (cam == null) return null;
            var existente = cam.transform.Find("Ponto_Mao");
            if (existente != null) { pontoMao = existente; return pontoMao; }
            var go = new GameObject("Ponto_Mao");
            pontoMao = go.transform;
            pontoMao.SetParent(cam.transform, false);
            pontoMao.localPosition = basePontoMao;
            pontoMao.localRotation = Quaternion.Euler(6f, -10f, 0f);
            pontoMao.localScale = Vector3.one;
            return pontoMao;
        }

        public void PegarXicara(XicaraCafe xicara)
        {
            if (XicaraNaMao != null || xicara == null) return;
            var mao = GarantirPontoMao();
            if (mao == null) return;
            XicaraNaMao = xicara;
            xicara.AoPegar(mao);
            Tocar(somLouca, 0.45f);
        }

        /// <summary>Joga a xícara (vazia) da mão na lixeira, com um arco até a boca dela.</summary>
        public void DescartarXicara(Lixeira lixeira)
        {
            if (XicaraNaMao == null || Bebendo || lixeira == null) return;
            var x = XicaraNaMao;
            XicaraNaMao = null;
            PodePousarCafe = false;
            x.AoDescartar();
            StartCoroutine(CorrotinaArremesso(x, lixeira));
        }

        IEnumerator CorrotinaArremesso(XicaraCafe x, Lixeira lixeira)
        {
            Vector3 ini = x.transform.position;
            Quaternion rotIni = x.transform.rotation;
            Vector3 escala = x.transform.localScale;
            Vector3 boca = lixeira.Boca();
            Vector3 acima = boca + Vector3.up * 0.03f;
            Vector3 fundo = boca + Vector3.down * 0.15f;

            float dist = Vector3.Distance(ini, acima);
            float dur = Mathf.Clamp(0.25f + dist * 0.18f, 0.35f, 0.8f);
            float arco = Mathf.Clamp(dist * 0.25f, 0.15f, 0.5f);
            Quaternion giro = Quaternion.Euler(160f, Random.Range(-60f, 60f), Random.Range(-40f, 40f));

            // voo em arco até a boca, girando
            float t = 0f;
            while (t < 1f)
            {
                if (x == null) yield break;
                t = Mathf.Min(1f, t + Time.deltaTime / dur);
                x.transform.position = Vector3.Lerp(ini, acima, t) + Vector3.up * (arco * 4f * t * (1f - t));
                x.transform.rotation = rotIni * Quaternion.Slerp(Quaternion.identity, giro, t);
                yield return null;
            }

            // cai para dentro e some
            t = 0f;
            while (t < 1f)
            {
                if (x == null) yield break;
                t = Mathf.Min(1f, t + Time.deltaTime / 0.15f);
                x.transform.position = Vector3.Lerp(acima, fundo, t);
                x.transform.localScale = escala * (1f - 0.9f * t);
                yield return null;
            }

            if (lixeira != null) lixeira.AoReceber();
            if (x != null) Destroy(x.gameObject);
        }

        // pequena tolerância: o alvo some só se ficar 0,25 s sem ser visto (evita piscar)
        public float tolerancia = 0.12f;
        public float memoria = 0.25f;
        float ultimoVisto = -10f;

        /// <summary>Texto de diagnóstico (tecla F1): o que o raio está acertando.</summary>
        public string UltimoAcerto { get; private set; }

        void Update()
        {
            if (pontoMao != null && !Bebendo)
            {
                Vector2 mov = (!jogador.Bloqueado && !jogador.Sentado) ? Inp.Mover() : Vector2.zero;
                bool andando = mov.sqrMagnitude > 0.01f;
                if (andando) tempoSway += Time.deltaTime * (Inp.Correr() ? 10f : 6.5f);
                Vector3 alvoMao = basePontoMao + (andando
                    ? new Vector3(Mathf.Cos(tempoSway * 0.5f) * 0.006f, Mathf.Abs(Mathf.Sin(tempoSway)) * 0.008f, 0f)
                    : Vector3.zero);
                pontoMao.localPosition = Vector3.Lerp(pontoMao.localPosition, alvoMao, Time.deltaTime * 10f);
            }

            if (jogador.Bloqueado) return;

            if (XicaraNaMao != null && !Bebendo && Cursor.lockState == CursorLockMode.Locked && Time.frameCount > ControladorJogador.FrameTravouCursor)
            {
                if (Inp.Beber())
                {
                    if (XicaraNaMao.GolesRestantes > 0) StartCoroutine(CorrotinaBeber());
                    else HUD.Mensagem("A xícara está vazia. Jogue numa lixeira (mire nela e aperte E) ou pouse com Q.", 3f);
                    return;
                }
                if (Inp.Pousar())
                {
                    Vector3 pontoPouso;
                    if (TentarAcharSuperficiePouso(out pontoPouso))
                    {
                        XicaraNaMao.AoPousar(pontoPouso, cam != null ? cam.transform.eulerAngles.y : transform.eulerAngles.y);
                        Tocar(somLouca, 0.75f);
                        XicaraNaMao = null;
                        PodePousarCafe = false;
                    }
                    else
                    {
                        HUD.Mensagem("Mire em uma mesa, balcão ou no chão para pousar o café.", 2f);
                    }
                    return;
                }
            }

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

        IEnumerator CorrotinaBeber()
        {
            Bebendo = true;
            var xicara = XicaraNaMao;
            if (xicara == null) { Bebendo = false; yield break; }

            Vector3 posIni = Vector3.zero;
            Vector3 posBeber = new Vector3(-0.22f, 0.06f, -0.16f);
            Quaternion rotIni = Quaternion.identity;
            Quaternion rotBeber = Quaternion.Euler(-48f, 0f, -10f);

            float t = 0f;
            while (t < 1f && XicaraNaMao == xicara)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / 0.35f);
                float k = Mathf.SmoothStep(0f, 1f, t);
                xicara.transform.localPosition = Vector3.Lerp(posIni, posBeber, k);
                xicara.transform.localRotation = Quaternion.Slerp(rotIni, rotBeber, k);
                yield return null;
            }

            if (XicaraNaMao == xicara)
            {
                Tocar(somGole, 0.85f);
                yield return new WaitForSeconds(0.30f);
                if (XicaraNaMao == xicara) HUD.Mensagem(xicara.ConsumirGole(), 2.5f);
            }

            t = 0f;
            while (t < 1f && XicaraNaMao == xicara)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / 0.35f);
                float k = Mathf.SmoothStep(0f, 1f, t);
                xicara.transform.localPosition = Vector3.Lerp(posBeber, posIni, k);
                xicara.transform.localRotation = Quaternion.Slerp(rotBeber, rotIni, k);
                yield return null;
            }

            if (XicaraNaMao == xicara)
            {
                xicara.transform.localPosition = posIni;
                xicara.transform.localRotation = rotIni;
            }
            Bebendo = false;
        }

        bool TentarAcharSuperficiePouso(out Vector3 ponto)
        {
            ponto = Vector3.zero;
            if (cam == null) return false;
            var hits = Physics.RaycastAll(cam.transform.position, cam.transform.forward, alcance, ~0, QueryTriggerInteraction.Ignore);
            float melhorDist = float.MaxValue;
            RaycastHit melhorHit = default(RaycastHit);
            bool achou = false;

            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                if (h.collider == null) continue;
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (XicaraNaMao != null && h.collider.transform.IsChildOf(XicaraNaMao.transform)) continue;
                if (h.distance < melhorDist)
                {
                    melhorDist = h.distance;
                    melhorHit = h;
                    achou = true;
                }
            }

            if (!achou) return false;
            if (melhorHit.collider.GetComponentInParent<Porta>() != null) return false;
            if (melhorHit.collider.GetComponentInParent<Assento>() != null) return false;
            if (melhorHit.collider.GetComponentInParent<XicaraCafe>() != null) return false;
            if (melhorHit.collider.GetComponentInParent<Lixeira>() != null) return false;   // na lixeira, a xícara é jogada fora (E)
            if (melhorHit.collider.GetComponentInParent<Gato>() != null) return false;      // nada de xícara em cima do gato
            if (Vector3.Dot(melhorHit.normal, Vector3.up) <= 0.90f) return false;

            ponto = melhorHit.point + Vector3.up * 0.002f;
            return true;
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

            PodePousarCafe = XicaraNaMao != null && !Bebendo && !jogador.Bloqueado && TentarAcharSuperficiePouso(out _);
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
