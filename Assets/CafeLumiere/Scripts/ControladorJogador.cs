using UnityEngine;

namespace CafeLumiere
{
    /// <summary>
    /// Controle em primeira pessoa: WASD anda, Shift corre, Espaço pula, mouse olha.
    /// Também cuida de sentar/levantar (chamado pelos Assentos).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class ControladorJogador : MonoBehaviour
    {
        public Transform cameraJogador;
        public float velocidade = 2.2f;
        public float velocidadeCorrida = 4.0f;
        public float sensibilidade = 2.0f;
        public float alturaPulo = 0.8f;
        public float gravidade = -15f;

        /// <summary>Quando true (ex.: lendo o cardápio) o jogador não anda nem olha.</summary>
        public bool Bloqueado { get; set; }
        public bool Sentado { get; private set; }
        public static int FrameTravouCursor { get; private set; }

        CharacterController cc;
        float yaw, pitch, vy, alturaOlhos = 1.6f;
        Vector3 posicaoAntesDeSentar;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            if (cameraJogador == null)
            {
                var c = GetComponentInChildren<Camera>();
                if (c != null) cameraJogador = c.transform;
            }
            if (cameraJogador != null) alturaOlhos = cameraJogador.localPosition.y;
            yaw = transform.eulerAngles.y;
        }

        void Start() { TravarCursor(true); }

        public static void TravarCursor(bool travar)
        {
            Cursor.lockState = travar ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !travar;
            if (travar) FrameTravouCursor = Time.frameCount;
        }

        void Update()
        {
            if (Inp.Sair()) TravarCursor(false);
            else if (Inp.Clique() && Cursor.lockState != CursorLockMode.Locked) TravarCursor(true);

            if (Cursor.lockState == CursorLockMode.Locked && !Bloqueado)
            {
                Vector2 l = Inp.Olhar() * sensibilidade;
                yaw += l.x;
                pitch = Mathf.Clamp(pitch - l.y, -85f, 85f);
            }
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (cameraJogador != null) cameraJogador.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            if (Sentado || !cc.enabled) return;

            Vector2 m = Bloqueado ? Vector2.zero : Inp.Mover();
            Vector3 dir = transform.right * m.x + transform.forward * m.y;
            if (dir.sqrMagnitude > 1f) dir.Normalize();
            float v = Inp.Correr() ? velocidadeCorrida : velocidade;

            if (cc.isGrounded)
            {
                vy = -2f;
                if (!Bloqueado && Inp.Pular()) vy = Mathf.Sqrt(alturaPulo * -2f * gravidade);
            }
            vy += gravidade * Time.deltaTime;
            cc.Move((dir * v + Vector3.up * vy) * Time.deltaTime);
        }

        public void Sentar(Vector3 posicaoOlhos, Vector3 olharPara)
        {
            if (!Sentado) posicaoAntesDeSentar = transform.position;
            Sentado = true;
            cc.enabled = false;
            transform.position = posicaoOlhos - Vector3.up * alturaOlhos;
            Vector3 d = olharPara - posicaoOlhos;
            d.y = 0f;
            if (d.sqrMagnitude > 0.0001f) yaw = Quaternion.LookRotation(d).eulerAngles.y;
            pitch = 12f;
        }

        public void Levantar()
        {
            if (!Sentado) return;
            transform.position = posicaoAntesDeSentar;
            cc.enabled = true;
            Sentado = false;
        }
    }
}
