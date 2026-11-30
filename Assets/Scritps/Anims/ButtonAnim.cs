using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;
using UnityEngine.Events;

public class ButtonAnim : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Colors")]
    public Color normalColor = Color.white;
    public Color pressColor = new Color(0.2f, 0.2f, 0.2f); // Cor apenas ao clicar
    public Color textNormalColor = Color.white;
    public Color textPressColor = Color.black; // Cor do texto ao clicar (opcional)

    [Header("Scale")]
    public float hoverScale = 1.15f;
    public float pressScale = 0.9f;

    [Header("Animation")]
    public float animationDuration = 0.15f;

    [Header("Click Event")]
    public UnityEvent onClick;

    private Image image;
    private Text text;
    private RectTransform rectTransform;
    private Vector3 originalScale;
    private Coroutine currentAnimation;
    private bool isHovering = false;

    void Start()
    {
        image = GetComponent<Image>();
        text = GetComponentInChildren<Text>();
        rectTransform = GetComponent<RectTransform>();
        originalScale = rectTransform.localScale;

        // Garante que o Pivot está no centro para não bugar a escala
        rectTransform.pivot = new Vector2(0.5f, 0.5f);

        if (image == null)
        {
            image = gameObject.AddComponent<Image>();
            image.sprite = CreateWhiteSprite();
        }

        Button btn = GetComponent<Button>();
        if (btn != null)
        {
            // Desativa a transição padrão para o nosso script controlar tudo
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = image;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isHovering) return;
        isHovering = true;

        StopAnimation();
        // Hover: Apenas aumenta a escala, NÃO muda a cor
        currentAnimation = StartCoroutine(Animate(
            originalScale,
            Vector3.one * hoverScale,
            image.color, // Mantém a cor atual
            normalColor, // Mantém a cor normal
            text != null ? text.color : textNormalColor,
            textNormalColor
        ));
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!isHovering) return;
        isHovering = false;

        StopAnimation();
        // Saiu do botão: Volta ao tamanho normal e cor normal (caso estivesse pressionado)
        currentAnimation = StartCoroutine(Animate(
            rectTransform.localScale,
            originalScale,
            image.color,
            normalColor,
            text != null ? text.color : textNormalColor,
            textNormalColor
        ));
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!isHovering) return;
        StopAnimation();

        // Pressionado: Muda a cor e diminui a escala
        currentAnimation = StartCoroutine(Animate(
            rectTransform.localScale,
            Vector3.one * pressScale,
            image.color,
            pressColor, // Muda para a cor de clique
            text != null ? text.color : textNormalColor,
            textPressColor // Muda a cor do texto
        ));
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        StopAnimation();

        // Soltou o botão: Volta para a cor normal, mas mantém a escala de hover se o mouse ainda estiver em cima
        Vector3 targetScale = isHovering ? Vector3.one * hoverScale : originalScale;

        currentAnimation = StartCoroutine(Animate(
            rectTransform.localScale,
            targetScale,
            image.color,
            normalColor, // Volta para a cor normal
            text != null ? text.color : textNormalColor,
            textNormalColor // Volta a cor do texto ao normal
        ));

        onClick.Invoke();
    }

    IEnumerator Animate(Vector3 startScale, Vector3 endScale,
                       Color startColor, Color endColor,
                       Color startTextColor, Color endTextColor)
    {
        float elapsed = 0f;

        while (elapsed < animationDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / animationDuration;
            t = t * t * (3f - 2f * t); // Smoothstep

            rectTransform.localScale = Vector3.Lerp(startScale, endScale, t);
            image.color = Color.Lerp(startColor, endColor, t);

            if (text != null)
                text.color = Color.Lerp(startTextColor, endTextColor, t);

            yield return null;
        }

        rectTransform.localScale = endScale;
        image.color = endColor;
        if (text != null)
            text.color = endTextColor;
    }

    void StopAnimation()
    {
        if (currentAnimation != null)
        {
            StopCoroutine(currentAnimation);
            currentAnimation = null;
        }
    }

    Sprite CreateWhiteSprite()
    {
        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));
    }
}