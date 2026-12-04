using System.Collections.Generic;
using UnityEngine;

namespace CafeLumiere
{
    /// <summary>
    /// Gato do café: dorme enrolado na janela (respirando, com a ponta do rabo mexendo e soltando "z").
    /// E (dormindo) → acorda, levanta a cabeça, abre os olhos e mia, olhando para o jogador.
    /// E (acordado) → carinho: fecha os olhos e ronrona.
    /// Depois de um tempo sem carinho, boceja... e volta a dormir.
    /// Eixos locais: +X = para onde a cabeça aponta, +Z = frente do corpo (barriga), Y = cima.
    /// </summary>
    public class Gato : Interagivel
    {
        [Header("Partes (preenchidas pelo menu Café Lumière > Adicionar gato na janela)")]
        public Transform corpo;
        public Transform cabeca;           // pivô do pescoço; a cabeça olha para +X local deste pivô
        public Transform orelhaE, orelhaD;
        public GameObject olhosAbertos, olhosFechados;
        public Transform[] rabo;           // segmentos, da base até a ponta
        public Font fonteZ;

        [Header("Comportamento")]
        public float tempoAcordado = 7f;
        public float alcanceOlhar = 4f;

        [Header("Rabo (arco em volta do corpo)")]
        public Vector3 centroRabo = new Vector3(0f, 0.025f, 0f);
        public float raioRaboX = 0.17f, raioRaboZ = 0.15f;
        public float anguloBase = 190f, anguloPonta = 35f;

        enum Estado { Dormindo, Acordado, Carinho }
        Estado estado = Estado.Dormindo;
        float acordarAte, carinhoAte, proximoZ;
        float yaw, pitch, olharYaw, olharPitch;
        float abertura;                     // 0 = olhos fechados, 1 = abertos
        Vector3 escalaCorpo, escalaOlhos;
        Quaternion rotOrelhaE, rotOrelhaD;
        float tremerOrelha;
        AudioSource fonte;
        AudioClip somMiado, somRonronar;
        readonly List<TextMesh> zs = new List<TextMesh>();

        const float YawDormindo = -50f, PitchDormindo = -12f;

        void Awake()
        {
            fonte = GetComponent<AudioSource>();
            if (fonte == null) fonte = gameObject.AddComponent<AudioSource>();
            fonte.playOnAwake = false;
            fonte.spatialBlend = 1f;
            fonte.minDistance = 0.6f;
            fonte.maxDistance = 9f;
            fonte.rolloffMode = AudioRolloffMode.Linear;

            if (corpo != null) escalaCorpo = corpo.localScale;
            if (olhosAbertos != null) escalaOlhos = olhosAbertos.transform.localScale;
            if (orelhaE != null) rotOrelhaE = orelhaE.localRotation;
            if (orelhaD != null) rotOrelhaD = orelhaD.localRotation;
            yaw = olharYaw = YawDormindo;
            pitch = olharPitch = PitchDormindo;
            proximoZ = Time.time + 1.5f;
        }

        void Start()
        {
            somMiado = SonsProcedurais.Miado();
            somRonronar = SonsProcedurais.Ronronar();
            AplicarOlhos(0f);
        }

        // ------------------------------------------------------------------ interação
        public override string Texto(Interacao quem)
        {
            switch (estado)
            {
                case Estado.Dormindo: return "Acordar o gato";
                case Estado.Acordado: return "Fazer carinho";
                default: return null;   // já está recebendo carinho
            }
        }

        public override void Interagir(Interacao quem)
        {
            if (estado == Estado.Dormindo)
            {
                estado = Estado.Acordado;
                acordarAte = Time.time + tempoAcordado;
                tremerOrelha = 1f;
                fonte.pitch = Random.Range(0.92f, 1.1f);
                fonte.PlayOneShot(somMiado, 0.9f);
                HUD.Mensagem("Miau! O gato acordou e te olhou com preguiça.", 2.5f);
            }
            else if (estado == Estado.Acordado)
            {
                estado = Estado.Carinho;
                carinhoAte = Time.time + somRonronar.length;
                acordarAte = Mathf.Max(acordarAte, carinhoAte + 3f);
                fonte.pitch = 1f;
                fonte.PlayOneShot(somRonronar, 1f);
                HUD.Mensagem("Rrrrrr... ele adorou o carinho.", 2.5f);
            }
        }

        // ------------------------------------------------------------------ animação
        void Update()
        {
            float t = Time.time, dt = Time.deltaTime;

            if (estado == Estado.Carinho && t > carinhoAte) estado = Estado.Acordado;
            if (estado == Estado.Acordado && t > acordarAte)
            {
                estado = Estado.Dormindo;
                fonte.pitch = 0.75f;
                fonte.PlayOneShot(somMiado, 0.25f);   // bocejo baixinho
                proximoZ = t + 2.5f;
            }

            // para onde a cabeça quer olhar
            if (estado == Estado.Dormindo)
            {
                olharYaw = YawDormindo;
                olharPitch = PitchDormindo;
            }
            else
            {
                var cam = Camera.main;
                if (cam != null && cabeca != null && cabeca.parent != null)
                {
                    Vector3 alvo = cabeca.parent.InverseTransformPoint(cam.transform.position) - cabeca.localPosition;
                    if (alvo.magnitude < alcanceOlhar)
                    {
                        olharYaw = Mathf.Clamp(Mathf.Atan2(-alvo.z, alvo.x) * Mathf.Rad2Deg, -110f, 40f);
                        float horiz = new Vector2(alvo.x, alvo.z).magnitude;
                        olharPitch = Mathf.Clamp(Mathf.Atan2(alvo.y, horiz) * Mathf.Rad2Deg, -5f, 40f);
                    }
                }
                if (estado == Estado.Carinho) olharPitch += 8f * Mathf.Sin(t * 3f);   // esfrega a cabeça
            }
            float vel = estado == Estado.Dormindo ? 1.5f : 5f;
            yaw = Mathf.LerpAngle(yaw, olharYaw, dt * vel);
            pitch = Mathf.LerpAngle(pitch, olharPitch, dt * vel);
            if (cabeca != null) cabeca.localRotation = Quaternion.Euler(0f, yaw, pitch);

            // olhos: abertos acordado, fechadinhos no carinho e dormindo
            float alvoAbertura = estado == Estado.Acordado ? 1f : 0f;
            abertura = Mathf.MoveTowards(abertura, alvoAbertura, dt * (alvoAbertura > abertura ? 4f : 1.5f));
            // piscadas de vez em quando
            float piscar = (estado == Estado.Acordado && Mathf.Repeat(t, 3.7f) < 0.12f) ? 0.1f : 1f;
            AplicarOlhos(abertura * piscar);

            // respiração
            if (corpo != null)
            {
                float freq = estado == Estado.Dormindo ? 0.32f : 0.55f;
                float amp = estado == Estado.Carinho ? 0.05f : 0.035f;
                float k = 1f + amp * Mathf.Sin(2f * Mathf.PI * freq * t);
                corpo.localScale = new Vector3(escalaCorpo.x, escalaCorpo.y * k, escalaCorpo.z * (1f + (k - 1f) * 0.5f));
            }

            // orelhas: tremidinha ao acordar e de vez em quando
            tremerOrelha = Mathf.Max(0f, tremerOrelha - dt * 2.5f);
            if (estado != Estado.Dormindo && Random.value < dt * 0.25f) tremerOrelha = 0.6f;
            float tremor = Mathf.Sin(t * 45f) * 12f * tremerOrelha;
            if (orelhaE != null) orelhaE.localRotation = rotOrelhaE * Quaternion.Euler(tremor, 0f, 0f);
            if (orelhaD != null) orelhaD.localRotation = rotOrelhaD * Quaternion.Euler(-tremor, 0f, 0f);

            AnimarRabo(t);
            AnimarZs(t, dt);
        }

        void AplicarOlhos(float a)
        {
            if (olhosAbertos != null)
            {
                olhosAbertos.SetActive(a > 0.05f);
                olhosAbertos.transform.localScale = new Vector3(escalaOlhos.x, escalaOlhos.y * Mathf.Max(0.05f, a), escalaOlhos.z);
            }
            if (olhosFechados != null) olhosFechados.SetActive(a <= 0.05f);
        }

        void AnimarRabo(float t)
        {
            if (rabo == null || rabo.Length == 0) return;
            float amp = estado == Estado.Dormindo ? 7f : (estado == Estado.Carinho ? 4f : 16f);
            float vel = estado == Estado.Dormindo ? 1.1f : 3.2f;
            for (int i = 0; i < rabo.Length; i++)
            {
                if (rabo[i] == null) continue;
                float u = rabo.Length > 1 ? i / (float)(rabo.Length - 1) : 1f;
                float ang = Mathf.Lerp(anguloBase, anguloPonta, u) + amp * u * u * Mathf.Sin(t * vel - u * 2.2f);
                float rad = ang * Mathf.Deg2Rad;
                float levanta = estado == Estado.Acordado ? 0.02f * u * u * (1f + Mathf.Sin(t * vel)) : 0f;
                rabo[i].localPosition = centroRabo + new Vector3(Mathf.Cos(rad) * raioRaboX, levanta, Mathf.Sin(rad) * raioRaboZ);
            }
        }

        // ------------------------------------------------------------------ "z z z" enquanto dorme
        void AnimarZs(float t, float dt)
        {
            if (fonteZ != null && estado == Estado.Dormindo && t > proximoZ)
            {
                proximoZ = t + 2.2f;
                var go = new GameObject("Z");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = cabeca != null ? cabeca.localPosition + new Vector3(0.04f, 0.1f, 0.03f) : new Vector3(0.1f, 0.2f, 0f);
                var tm = go.AddComponent<TextMesh>();
                tm.font = fonteZ;
                tm.text = "z";
                tm.fontSize = 48;
                tm.characterSize = 0.006f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.color = new Color(1f, 1f, 1f, 0f);
                go.GetComponent<MeshRenderer>().sharedMaterial = fonteZ.material;
                zs.Add(tm);
            }

            var cam = Camera.main;
            for (int i = zs.Count - 1; i >= 0; i--)
            {
                var z = zs[i];
                if (z == null) { zs.RemoveAt(i); continue; }
                var tr = z.transform;
                tr.localPosition += new Vector3(0.012f * Mathf.Sin(t * 2f + i), 0.06f, 0f) * dt;
                tr.localScale = Vector3.one * (tr.localScale.x + dt * 0.5f);
                if (cam != null) tr.rotation = Quaternion.LookRotation(tr.position - cam.transform.position);
                var c = z.color;
                float vida = tr.localScale.x - 1f;               // 0 → 1 em 2 s
                c.a = Mathf.Clamp01(vida < 0.25f ? vida * 4f : (1f - vida) * 1.3f) * 0.85f;
                z.color = c;
                if (vida >= 1f || estado != Estado.Dormindo && c.a <= 0.01f)
                {
                    Destroy(z.gameObject);
                    zs.RemoveAt(i);
                }
            }
        }
    }
}
