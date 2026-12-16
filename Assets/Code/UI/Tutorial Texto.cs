using UnityEngine;
using TMPro;

public class TutorialTexto : MonoBehaviour
{
    public static TutorialTexto Instancia { get; private set; }

    [Header("Referencia al texto")]
    [SerializeField] private TMP_Text textoUI;

    [Header("Animacion de escala (latido suave)")]
    [SerializeField, Range(1.01f, 1.3f)] private float escalaMaxima = 1.08f;
    [SerializeField, Min(0.5f)] private float velocidadPulso = 3.5f;

    private Vector3 escalaBase;

    private void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        Instancia = this;

        if (textoUI == null)
            textoUI = GetComponentInChildren<TMP_Text>(true);

        if (textoUI != null)
            escalaBase = textoUI.rectTransform.localScale;
    }

    private void Update()
    {
        if (textoUI == null || !textoUI.gameObject.activeInHierarchy) return;
        if (string.IsNullOrEmpty(textoUI.text)) return;

        float factor = (Mathf.Sin(Time.unscaledTime * velocidadPulso) + 1f) * 0.5f;
        float multiplicador = Mathf.Lerp(1f, escalaMaxima, factor);
        textoUI.rectTransform.localScale = escalaBase * multiplicador;
    }

    public void Mostrar(string mensaje)
    {
        if (textoUI == null) return;

        textoUI.text = mensaje;
        textoUI.gameObject.SetActive(!string.IsNullOrEmpty(mensaje));
        textoUI.rectTransform.localScale = escalaBase;
    }

    public void Ocultar()
    {
        if (textoUI == null) return;

        textoUI.text = string.Empty;
        textoUI.rectTransform.localScale = escalaBase;
        textoUI.gameObject.SetActive(false);
    }
}