using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class AnimacaoTopDown : MonoBehaviour
{
    [Header("Configurações")]
    [Tooltip("Arraste o 'Pai' (que a Timeline move) aqui.")]
    public Transform objetoQueSeMove;
    public float sensibilidade = 0.0001f;
    public float fps = 8f;

    [Header("Sprites (Obrigatório preencher)")]
    public Sprite[] idle;
    public Sprite[] andar;

    private SpriteRenderer spriteRenderer;
    private Vector3 ultimaPosicao;
    private float timerAnimacao;
    private int frameAtual = 0;
    private bool estaAndando = false;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (objetoQueSeMove == null)
            objetoQueSeMove = transform.parent != null ? transform.parent : transform;

        ultimaPosicao = objetoQueSeMove.position;

        if (idle.Length == 0 || andar.Length == 0)
            Debug.LogError($"[{gameObject.name}] FALTAM SPRITES! Preencha os arrays no Inspector.");
    }

    void Update()
    {
        // Calcula a diferença de posição
        Vector3 deslocamento = objetoQueSeMove.position - ultimaPosicao;

        estaAndando = deslocamento.magnitude > sensibilidade;

        if (estaAndando)
        {
            // Verifica se o movimento principal é Vertical (Y) ou Horizontal (X)
            if (Mathf.Abs(deslocamento.y) > Mathf.Abs(deslocamento.x))
            {
                // SUA REGRA INVERTIDA:
                if (deslocamento.y < 0)
                {
                    // Y DESCENDO = Para CIMA
                    // Ângulo 180 (se a arte base olha pra frente, girar 180 deixa de costas)
                    transform.localEulerAngles = new Vector3(0, 0, 180f);
                }
                else
                {
                    // Y SUBINDO = Para BAIXO
                    // Ângulo 0 (arte base de frente)
                    transform.localEulerAngles = new Vector3(0, 0, 0f);
                }
            }
            else // Movimento Horizontal (Lados)
            {
                if (deslocamento.x > 0)
                {
                    transform.localEulerAngles = new Vector3(0, 0, -90f);
                    spriteRenderer.flipX = true; // DIREITA
                }
                else
                {
                    transform.localEulerAngles = new Vector3(0, 0, 90f);
                    spriteRenderer.flipX = false; // ESQUERDA
                }
            }
        }

        // Atualiza a troca dos sprites
        AtualizarAnimacao();

        // Salva a posição para o próximo frame
        ultimaPosicao = objetoQueSeMove.position;
    }

    private void AtualizarAnimacao()
    {
        Sprite[] animacaoAtual = estaAndando ? andar : idle;

        if (animacaoAtual == null || animacaoAtual.Length == 0) return;

        if (!estaAndando)
        {
            spriteRenderer.sprite = animacaoAtual[0];
            timerAnimacao = 0;
            frameAtual = 0;
            return;
        }

        timerAnimacao += Time.deltaTime;
        if (timerAnimacao >= (1f / fps))
        {
            timerAnimacao = 0;
            frameAtual++;
            if (frameAtual >= animacaoAtual.Length)
                frameAtual = 0;

            spriteRenderer.sprite = animacaoAtual[frameAtual];
        }
    }
}