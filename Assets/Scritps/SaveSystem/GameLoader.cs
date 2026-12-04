using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class GameLoader : MonoBehaviour
{
    [SerializeField] private GameObject player;
    [SerializeField] private bool loadOnStart = true;

    private bool alreadyTeleported = false;

    void Awake()
    {
        // Acha o Player na cena (já que ele não é um Prefab instanciado)
        if (player == null) player = GameObject.FindGameObjectWithTag("Player");

        // ✅ ESCONDE O PLAYER ANTES DE TUDO
        if (player != null)
        {
            SpriteRenderer sr = player.GetComponent<SpriteRenderer>();
            if (sr != null) sr.enabled = false;

            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            if (rb != null) rb.simulated = false; // Desliga a física
        }
    }

    void Start()
    {
        if (loadOnStart) LoadGame();
        else AtivarPlayerNoLugar();
    }

    void LoadGame()
    {
        if (SaveSystem.Instance == null || !SaveSystem.Instance.HasSavedAtLeastOnce())
        {
            AtivarPlayerNoLugar();
            return;
        }

        SaveData data = SaveSystem.Instance.GetData();
        string currentScene = SceneManager.GetActiveScene().name;

        if (!string.IsNullOrEmpty(data.scene) && data.scene.Trim() != currentScene.Trim())
        {
            SceneManager.LoadScene(data.scene.Trim());
            return;
        }

        TeleportPlayer();
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (player == null) player = GameObject.FindGameObjectWithTag("Player");

        // Esconde de novo se a cena for recarregada
        if (player != null)
        {
            SpriteRenderer sr = player.GetComponent<SpriteRenderer>();
            if (sr != null) sr.enabled = false;
            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            if (rb != null) rb.simulated = false;
        }

        if (SaveSystem.Instance == null) return;
        SaveData data = SaveSystem.Instance.GetData();
        if (string.IsNullOrEmpty(data.scene) || data.scene != scene.name) return;
        if (alreadyTeleported) return;

        StartCoroutine(TeleportNextFrame());
    }

    IEnumerator TeleportNextFrame()
    {
        yield return null; // Espera o frame da física
        TeleportPlayer();
    }

    void TeleportPlayer()
    {
        if (alreadyTeleported) return;
        alreadyTeleported = true;

        if (player == null) player = GameObject.FindGameObjectWithTag("Player");

        if (player != null && SaveSystem.Instance != null)
        {
            SaveData data = SaveSystem.Instance.GetData();
            Vector3 posicaoAlvo = new Vector3(data.position[0], data.position[1], data.position[2]);

            // ✅ MOVE O PLAYER (Ele está invisível e sem física)
            player.transform.position = posicaoAlvo;

            // ✅ LIGA O PLAYER DE VOLTA NO SPOT
            SpriteRenderer sr = player.GetComponent<SpriteRenderer>();
            if (sr != null) sr.enabled = true;

            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.simulated = true;
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0;
            }

            Debug.Log($"[GameLoader] Player teleportado para: {posicaoAlvo}");
        }
    }

    void AtivarPlayerNoLugar()
    {
        if (player != null)
        {
            SpriteRenderer sr = player.GetComponent<SpriteRenderer>();
            if (sr != null) sr.enabled = true;

            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            if (rb != null) rb.simulated = true;

            Debug.Log("[GameLoader] Player ativado na posição original (sem save).");
        }
    }

    void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;
}