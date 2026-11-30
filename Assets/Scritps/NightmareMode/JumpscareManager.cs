using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public class JumpscareManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private JumpscareSequence sequence;
    [SerializeField] private BlurController blur;
    [SerializeField] private DialogueNightmare dialogue;
    [SerializeField] private GlassPunch punch;
    [SerializeField] private TopDownMovement playerMovement;
    [SerializeField] private Door door;
    [SerializeField] private CollectableItem keyItem;
    [SerializeField] private PressEIndicator pressEIndicator;
    [SerializeField] private FadeController fadeController;
    [SerializeField] private AudioSource asas;
    [SerializeField] private BlurWiper blurWiper;

    // ✅ NOVO: Referência para o botão blink (tecla espaço)
    [SerializeField] private GameObject spaceKeyIndicator;

    [Header("Input Settings")]
    [SerializeField] private string interactButton = "Interact";
    [SerializeField] private string blinkButton = "Blink";

    [Header("Settings")]
    [SerializeField] private float delayAfterBlink = 2f;
    [SerializeField] private float delayAfterDialogue = 0.5f;
    [SerializeField] private float fadeDuration = 1.5f;
    [SerializeField] private string sceneToLoad;

    [Header("Teleport")]
    [SerializeField] private Vector3 spawnPositionInNextScene;

    private bool isRunning = false;
    private bool waitingBlink = false;
    private bool waitingDialogue = false;
    private bool isActive = false;
    private bool panelAberto = false;
    private bool punchActivated = false;

    private InteractionDetector[] npcsNaCena;

    void Start()
    {
        isActive = true;
        npcsNaCena = FindObjectsOfType<InteractionDetector>();
        ResetJumpscare();
    }

    void Update()
    {
        if (isRunning) return;

        if (Input.GetButtonDown(interactButton) && CanInteract() && !IsDialogueBlocking())
        {
            StartSequence();
        }
    }

    private bool IsDialogueBlocking()
    {
        if (DialogueNightmare.Instance != null && DialogueNightmare.Instance.DialogoAtivo)
            return true;

        foreach (var npc in npcsNaCena)
            if (npc != null && npc.PlayerPerto)
                return true;

        return false;
    }

    private bool CanInteract()
    {
        return sequence != null && sequence.IsColliding()
            && !isRunning
            && door != null && door.interactedwithKey()
            && keyItem != null && keyItem.HasKey()
            && isActive;
    }

    public void ActivateJumpscare()
    {
        isActive = true;
        if (pressEIndicator != null && sequence != null && sequence.IsColliding())
            pressEIndicator.Show();
    }

    private void StartSequence()
    {
        isRunning = true;
        waitingBlink = true;
        panelAberto = true;
        punchActivated = false;

        if (asas != null) asas.Stop();
        if (playerMovement != null) playerMovement.SetCanMove(false);
        if (blur != null) blur.TurnOnBlur();
        if (sequence != null) sequence.ShowPanel(true);

        if (pressEIndicator != null) pressEIndicator.Hide();

        // ❌ REMOVIDO: dialogue.StartDialogue(...)

        // ✅ NOVO: Ativa o botão blink
        if (spaceKeyIndicator != null)
        {
            spaceKeyIndicator.SetActive(true);
            Debug.Log("[Jumpscare] Botão Blink ativado.");
        }
        else
        {
            Debug.LogWarning("[Jumpscare] spaceKeyIndicator está NULO no Inspector!");
        }

        StartCoroutine(ProcessBlink());
    }

    private IEnumerator ProcessBlink()
    {
        waitingBlink = false;

        if (blur != null) blur.SetBlurIntensity(1f);

        bool wipeFinished = false;

        if (blurWiper != null)
        {
            blurWiper.Begin(() => wipeFinished = true);
            yield return new WaitUntil(() => wipeFinished);
        }
        else
        {
            if (blur != null) yield return StartCoroutine(blur.PiscarComFade());
            if (blur != null) blur.TurnOffBlur();
        }

        // ✅ NOVO: Desativa o botão blink após limpar a tela
        if (spaceKeyIndicator != null)
            spaceKeyIndicator.SetActive(false);

        yield return new WaitForSeconds(delayAfterBlink);

        if (dialogue != null)
        {
            dialogue.ForceClose();
            dialogue.StartDialogue(sequence.GetDialogueLines());
            waitingDialogue = true;
            yield return new WaitUntil(() => dialogue.IsFinished());
            waitingDialogue = false;
            yield return new WaitForSeconds(delayAfterDialogue);
        }

        if (punch != null)
        {
            if (!punch.IsActive()) punch.ActivateWindow();
            punch.EnablePunch();
            punchActivated = true;
        }
    }

    public void OnGlassBroken()
    {
        StartCoroutine(FadeAndLoadScene());
    }

    private IEnumerator FadeAndLoadScene()
    {
        if (fadeController != null)
            yield return StartCoroutine(fadeController.FadeToBlack(fadeDuration));
        else
            yield return new WaitForSeconds(1f);

        if (playerMovement != null) playerMovement.SetCanMove(true);
        isRunning = false;
        panelAberto = false;
        punchActivated = false;

        // ✅ CORREÇÃO: Salva a posição ANTES de carregar a cena
        if (SaveSystem.Instance != null)
        {
            string cenaDestino = sceneToLoad.Trim();

            // Força o save com a posição desejada
            SaveSystem.Instance.SaveGame(spawnPositionInNextScene, cenaDestino);

            // ✅ NOVO: Força o SaveSystem a gravar em disco imediatamente
            // (se o seu SaveSystem tiver um método de flush/save imediato, chame aqui)
            // Exemplo: SaveSystem.Instance.ForceSaveToDisk();

            Debug.Log($"[Jumpscare] Save forçado → cena='{cenaDestino}' pos={spawnPositionInNextScene}");
        }
        else
        {
            Debug.LogError("[Jumpscare] SaveSystem.Instance é NULL! Não vai salvar a posição.");
        }

        // ✅ NOVO: Espera um frame para garantir que o save foi processado
        yield return null;
        yield return null; // Dois frames de segurança

        // ✅ NOVO: Usa LoadSceneAsync para controlar melhor o carregamento
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneToLoad);

        // ✅ NOVO: Enquanto carrega, bloqueia o player
        if (playerMovement != null) playerMovement.SetCanMove(false);

        while (!asyncLoad.isDone)
        {
            yield return null;
        }

        // ✅ NOVO: Após carregar, força a posição do player novamente
        // (caso o SaveSystem tenha sobrescrito)
        yield return new WaitForEndOfFrame();

        if (playerMovement != null)
        {
            // Se o SaveSystem já aplicou a posição, isso é redundante mas seguro
            // Se não, força manualmente
            GameObject player = playerMovement.gameObject;
            if (player != null)
            {
                player.transform.position = spawnPositionInNextScene;
                Debug.Log($"[Jumpscare] Player forçado para posição: {spawnPositionInNextScene}");
            }
        }

        // ✅ NOVO: Reativa o player após tudo
        if (playerMovement != null) playerMovement.SetCanMove(true);
    }
    public void ResetJumpscare()
    {
        isRunning = false;
        waitingBlink = false;
        waitingDialogue = false;
        panelAberto = false;
        punchActivated = false;

        if (playerMovement != null) playerMovement.SetCanMove(true);
        if (sequence != null) sequence.ShowPanel(false);
        if (blur != null) blur.TurnOffBlur();
        if (pressEIndicator != null) pressEIndicator.Hide();
        if (blurWiper != null) blurWiper.Cancel();

        // ✅ NOVO: Garante que o botão comece desativado
        if (spaceKeyIndicator != null)
            spaceKeyIndicator.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.TryGetComponent(out IStatusPlayer _))
        {
            if (sequence != null) sequence.SetColliding(true);
            if (pressEIndicator != null && isActive && !isRunning && !panelAberto)
                pressEIndicator.Show();
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.TryGetComponent(out IStatusPlayer _))
        {
            if (sequence != null) sequence.SetColliding(false);
            if (pressEIndicator != null) pressEIndicator.Hide();
        }
    }

    public bool IsActive() => isActive;
    public bool IsRunning() => isRunning;
}