using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CreditosFinales : MonoBehaviour
{
    [Serializable]
    public class Persona
    {
        public string nombre = "Persona";
        [TextArea(3, 12)] public string aportes = "Aportes por completar";
        public Sprite imagen;

        [Header("Referencias UI")]
        public TMP_Text texto;
        public UnityEngine.UI.Image retrato;
        public CanvasGroup grupoImagen;
    }

    [SerializeField] private Persona[] personas = new Persona[6];

    [Header("Tiempos para todas las personas")]
    [Tooltip("Duracion de cada slide. Como minimo se respeta la suma de la espera, el fade in y el fade out.")]
    [SerializeField, Min(0.1f)] private float duracionPorPersona = 17f;
    [SerializeField, Min(0f)] private float esperaAntesFadeIn = 2f;
    [SerializeField, Min(0f)] private float duracionFadeIn = 10f;
    [SerializeField, Min(0f)] private float duracionFadeOut = 5f;
    [SerializeField, Range(0f, 1f)] private float opacidadMaxima = 0.8f;

    [Header("Texto")]
    [SerializeField, Min(1f)] private float tamanoNombre = 56f;
    [SerializeField, Min(1f)] private float tamanoAportes = 30f;
    [SerializeField, Min(0f)] private float margenFueraDePantalla = 24f;
    [SerializeField] private RectTransform ventanaTextos;

    [Header("Entrada y salida")]
    [SerializeField] private CanvasGroup contenido;
    [SerializeField, Min(0f)] private float pausaFinal = 2f;
    [SerializeField, Min(0f)] private float duracionSalida = 1f;
    [SerializeField] private bool avanzarAutomaticamente = true;
    [SerializeField] private string escenaAlTerminar = "Assets/Design/Scenes/GANASTE PIBE.unity";

    private IEnumerator Start()
    {
        Canvas.ForceUpdateCanvases();
        if (contenido != null) contenido.alpha = 1f;

        foreach (Persona persona in personas)
        {
            if (persona == null) continue;
            if (persona.texto != null) persona.texto.enabled = false;
            if (persona.grupoImagen != null) persona.grupoImagen.alpha = 0f;
            if (persona.retrato != null)
            {
                persona.retrato.sprite = persona.imagen;
                persona.retrato.enabled = persona.imagen != null;
            }

        }

        foreach (Persona persona in personas)
        {
            if (persona != null) yield return MostrarPersona(persona);
        }

        yield return new WaitForSecondsRealtime(Mathf.Max(0f, pausaFinal));
        yield return Fade(contenido, 1f, 0f, duracionSalida);

        if (!avanzarAutomaticamente) yield break;
        if (!Application.CanStreamedLevelBeLoaded(escenaAlTerminar))
        {
            Debug.LogError($"Agrega la escena '{escenaAlTerminar}' a la Scene List del build.", this);
            yield break;
        }
        yield return SceneManager.LoadSceneAsync(escenaAlTerminar);
    }

    private IEnumerator MostrarPersona(Persona persona)
    {
        float entrada = Mathf.Max(0f, duracionFadeIn);
        float salida = Mathf.Max(0f, duracionFadeOut);
        float espera = Mathf.Max(0f, esperaAntesFadeIn);
        float duracion = Mathf.Max(0.1f, Mathf.Max(duracionPorPersona, espera + entrada + salida));
        RectTransform rect = null;
        Vector2 arriba = Vector2.zero;
        Vector2 abajo = Vector2.zero;

        if (persona.texto != null && ventanaTextos != null)
        {
            // Al bajar desde arriba, la ultima linea entra primero en pantalla.
            persona.texto.text = $"<size={tamanoAportes:0}>{persona.aportes}</size>\n\n" +
                                 $"<size={tamanoNombre:0}><b>{persona.nombre}</b></size>";
            rect = persona.texto.rectTransform;
            float alto = persona.texto.GetPreferredValues(persona.texto.text,
                Mathf.Max(1f, rect.rect.width), Mathf.Infinity).y + 24f;
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, alto);
            float distancia = (ventanaTextos.rect.height + alto) * 0.5f + margenFueraDePantalla;
            arriba = new Vector2(rect.anchoredPosition.x, distancia);
            abajo = new Vector2(rect.anchoredPosition.x, -distancia);
            persona.texto.enabled = true;
        }

        for (float tiempo = 0f; tiempo < duracion; tiempo += Time.unscaledDeltaTime)
        {
            if (rect != null) rect.anchoredPosition = Vector2.Lerp(arriba, abajo, tiempo / duracion);
            if (persona.grupoImagen != null)
            {
                float fadeIn = entrada > 0f ? Mathf.Clamp01((tiempo - espera) / entrada)
                    : (tiempo >= espera ? 1f : 0f);
                float fadeOut = salida > 0f ? Mathf.Clamp01((duracion - tiempo) / salida) : 1f;
                persona.grupoImagen.alpha = Mathf.Min(fadeIn, fadeOut) * Mathf.Clamp01(opacidadMaxima);
            }
            yield return null;
        }
        if (rect != null) rect.anchoredPosition = abajo;
        if (persona.texto != null) persona.texto.enabled = false;
        if (persona.grupoImagen != null) persona.grupoImagen.alpha = 0f;
    }

    private IEnumerator Fade(CanvasGroup grupo, float desde, float hasta, float duracion)
    {
        if (grupo == null) yield break;
        for (float tiempo = 0f; tiempo < duracion; tiempo += Time.unscaledDeltaTime)
        {
            grupo.alpha = Mathf.Lerp(desde, hasta, tiempo / duracion);
            yield return null;
        }
        grupo.alpha = hasta;
    }
}
