using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class previewniveles : MonoBehaviour
{
    [System.Serializable]
    public class DatosNivel
    {
        public string nombre;

        [Min(0)]
        public int indiceEscena;

        public Sprite preview;
        public AudioSource audio;
    }

    [Header("Referencias del Canvas")]
    [SerializeField] private transicionescenas transicionGeneral;
    [SerializeField] private CanvasGroup negro;
    [SerializeField] private CanvasGroup grupoPreview;
    [SerializeField] private RectTransform contenedor;
    [SerializeField] private Image imagenPreview;

    [Header("Un elemento por nivel")]
    [SerializeField] private DatosNivel[] niveles;

    [Header("Tiempos")]
    [SerializeField, Min(0f)] private float duracionEntrada = 0.6f;
    [SerializeField, Min(0f)] private float tiempoEnPantalla = 1.5f;
    [SerializeField, Min(0f)] private float duracionZoomYFade = 0.6f;

    [Header("Zoom final")]
    [SerializeField, Min(1f)] private float escalaFinal = 1.2f;

    private bool ocupada;

    private void Awake()
    {
        foreach (var boton in FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            int indice = boton.name.StartsWith("1 ") ? 3 : boton.name.StartsWith("2 ") ? 4 : boton.name.StartsWith("3 ") ? 8 : -1;
            if (indice < 0) continue;
            boton.interactable = ProgresoGaleria.NivelDisponible(indice);
            var canvas = boton.GetComponentInParent<Canvas>();
            if (canvas != null && canvas.GetComponent<NavegacionMenu>() == null)
                canvas.gameObject.AddComponent<NavegacionMenu>();
        }
        grupoPreview.alpha = 0f;
        grupoPreview.blocksRaycasts = false;
        grupoPreview.interactable = false;
    }

    // El numero identifica el elemento de la lista Niveles.
    public void ElegirNivel(int posicion)
    {
        if (ocupada ||
            niveles == null ||
            posicion < 0 ||
            posicion >= niveles.Length)
        {
            return;
        }

        DatosNivel nivel = niveles[posicion];
        if (nivel != null && !ProgresoGaleria.NivelDisponible(nivel.indiceEscena)) return;

        if (nivel == null ||
            nivel.preview == null ||
            !Application.CanStreamedLevelBeLoaded(nivel.indiceEscena))
        {
            return;
        }

        if (!transicionGeneral.ReservarTransicion())
            return;

        ocupada = true;
        StartCoroutine(MostrarPreview(nivel));
    }

    private IEnumerator MostrarPreview(DatosNivel nivel)
    {

        MenuSelec.DetenerMusica();

        imagenPreview.sprite = nivel.preview;

        RectTransform imagen = imagenPreview.rectTransform;
        imagen.localScale = Vector3.one;

        // Obtener el tamaño actualizado del Canvas.
        Canvas.ForceUpdateCanvases();

        float anchoPantalla = contenedor.rect.width;
        float altoPantalla = contenedor.rect.height;

        float anchoSprite = nivel.preview.rect.width;
        float altoSprite = nivel.preview.rect.height;

        // Llenar la pantalla conservando la proporcion.
        float factor = Mathf.Max(
            anchoPantalla / anchoSprite,
            altoPantalla / altoSprite
        );

        float anchoImagen = anchoSprite * factor;
        float altoImagen = altoSprite * factor;

        imagen.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Horizontal, anchoImagen);

        imagen.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Vertical, altoImagen);

        // Empezar completamente fuera, a la derecha.
        Vector2 inicio = new Vector2(
            (anchoPantalla + anchoImagen) * 0.5f + 2f,
            0f
        );

        imagen.anchoredPosition = inicio;

        grupoPreview.alpha = 1f;
        grupoPreview.blocksRaycasts = true;
        negro.alpha = 0f;

        if (nivel.audio != null && nivel.audio.clip != null)
            nivel.audio.Play();

        // Entrada lateral.
        float tiempo = 0f;

        while (tiempo < duracionEntrada)
        {
            tiempo += Time.unscaledDeltaTime;

            float avance = Mathf.Clamp01(tiempo / duracionEntrada);
            avance = Mathf.SmoothStep(0f, 1f, avance);

            imagen.anchoredPosition = Vector2.Lerp(
                inicio, Vector2.zero, avance);

            yield return null;
        }

        imagen.anchoredPosition = Vector2.zero;

        // Mantener la preview centrada.
        if (tiempoEnPantalla > 0f)
            yield return new WaitForSecondsRealtime(tiempoEnPantalla);

        // Acercar la imagen mientras la pantalla pasa a negro.
        tiempo = 0f;

        while (tiempo < duracionZoomYFade)
        {
            tiempo += Time.unscaledDeltaTime;

            float avance = Mathf.Clamp01(tiempo / duracionZoomYFade);
            avance = Mathf.SmoothStep(0f, 1f, avance);

            float escala = Mathf.Lerp(1f, escalaFinal, avance);
            imagen.localScale = Vector3.one * escala;
            negro.alpha = avance;

            yield return null;
        }

        imagen.localScale = Vector3.one * escalaFinal;
        negro.alpha = 1f;

        // La carga comienza despues de terminar la animacion.
        yield return SceneManager.LoadSceneAsync(nivel.indiceEscena);
    }
}
