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

    [Header("Primer Start")]
    [SerializeField] private string escenaPrimerStart = "Assets/Design/Scenes/PRESENTACION/Presentacion Imagenes.unity";
    public const string ClaveStartPulsado = "partida.startPulsado";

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

    // Solo el boton Start usa esta entrada. Reset Data tambien borra esta preferencia.
    public void IniciarPartida(int indiceSelector)
    {
        if (enTransicion) return;
        bool primerStart = PlayerPrefs.GetInt(ClaveStartPulsado, 0) == 0;
        int destino = primerStart ? SceneUtility.GetBuildIndexByScenePath(escenaPrimerStart) : indiceSelector;
        if (destino < 0)
        {
            Debug.LogError($"Agrega '{escenaPrimerStart}' a la Scene List del build.", this);
            return;
        }
        if (IniciarTransicion(destino, true) && primerStart)
        {
            PlayerPrefs.SetInt(ClaveStartPulsado, 1);
            PlayerPrefs.Save();
        }
    }

    
    public void CambiarEscena()
    {
        IniciarTransicion(escenaDestino, false);
    }

    
    public void IrAlSelector()
    {
        IniciarTransicion(escenaDestino, true);
    }

    private bool IniciarTransicion(int indice, bool conRisa)
    {
        if (!ProgresoGaleria.NivelDisponible(indice)) return false;
        if (enTransicion)
            return false;

        escenaDestino = indice;
        enTransicion = true;
        negro.blocksRaycasts = true;

        StartCoroutine(SalirDeEscena(conRisa));
        return true;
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
