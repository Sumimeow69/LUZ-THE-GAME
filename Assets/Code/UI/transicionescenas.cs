using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class transicionescenas : MonoBehaviour
{
    [SerializeField] private CanvasGroup negro;

    [Header("Destino index")]
    [SerializeField, Min(0)] private int escenaDestino;

    [Header("Audio risa Start")]
    [SerializeField] private AudioSource risa;

    [Header("Timings")]
    [SerializeField, Min(0f)] private float duracionFadeOut = 1f;
    [SerializeField, Min(0f)] private float esperaEnNegro = 0.2f;
    [SerializeField, Min(0f)] private float duracionFadeIn = 0.6f;

    [Header("Entrada a esta escena")]
    [SerializeField] private bool fadeInAlIniciar = true;

    private bool enTransicion;

    private void Awake()
    {
        negro.alpha = fadeInAlIniciar ? 1f : 0f;
        negro.blocksRaycasts = fadeInAlIniciar;
        negro.interactable = false;

        enTransicion = fadeInAlIniciar;
    }

    private IEnumerator Start()
    {
        if (!fadeInAlIniciar)
            yield break;

        yield return Fundir(0f, duracionFadeIn);

        negro.blocksRaycasts = false;
        enTransicion = false;
    }

    //Sin transicion
    public void IrAEscena(int indice)
    {
        IniciarTransicion(indice, false);
    }

    // Start con risa.
    public void IrAEscenaConRisa(int indice)
    {
        IniciarTransicion(indice, true);
    }

    
    public void CambiarEscena()
    {
        IniciarTransicion(escenaDestino, false);
    }

    
    public void IrAlSelector()
    {
        IniciarTransicion(escenaDestino, true);
    }

    private void IniciarTransicion(int indice, bool conRisa)
    {
        if (!ProgresoGaleria.NivelDisponible(indice)) return;
        if (enTransicion)
            return;

        escenaDestino = indice;
        enTransicion = true;
        negro.blocksRaycasts = true;

        StartCoroutine(SalirDeEscena(conRisa));
    }

    private IEnumerator SalirDeEscena(bool conRisa)
    {
        if (conRisa && risa != null && risa.clip != null)
            risa.Play();

        yield return Fundir(1f, duracionFadeOut);

        if (esperaEnNegro > 0f)
            yield return new WaitForSecondsRealtime(esperaEnNegro);

        yield return SceneManager.LoadSceneAsync(escenaDestino);
    }

    private IEnumerator Fundir(float destino, float duracion)
    {
        float origen = negro.alpha;
        float tiempo = 0f;

        while (tiempo < duracion)
        {
            tiempo += Time.unscaledDeltaTime;

            float avance = Mathf.Clamp01(tiempo / duracion);
            avance = Mathf.SmoothStep(0f, 1f, avance);

            negro.alpha = Mathf.Lerp(origen, destino, avance);

            yield return null;
        }

        negro.alpha = destino;
    }


    public bool ReservarTransicion()
    {
        if (enTransicion)
            return false;

        enTransicion = true;
        negro.blocksRaycasts = true;
        return true;
    }
}
