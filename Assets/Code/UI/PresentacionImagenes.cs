using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PresentacionImagenes : MonoBehaviour
{
    [Serializable]
    public class Diapositiva
    {
        public Sprite imagen;
        [Tooltip("Opcional: Animator que anima Image > Source Image. Si esta asignado, reproduce la secuencia de sprites.")]
        public RuntimeAnimatorController animacion;
        public AudioClip sfx;
    }

    [Header("Imagenes en orden (las vacias se omiten)")]
    [SerializeField] private Diapositiva[] diapositivas = new Diapositiva[3];
    [SerializeField] private UnityEngine.UI.Image pantalla;
    [SerializeField] private Animator animador;
    [SerializeField] private AudioSource fuenteSfx;
    [Tooltip("Musica que marca el tiempo de toda la cinematica, incluido el Animator.")]
    [SerializeField] private AudioSource musica;
    [SerializeField, Range(0f, 1f)] private float volumenSfx = 1f;

    [Header("Tiempos en segundos")]
    [SerializeField, Min(0f)] private float duracionFadeIn = 2f;
    [SerializeField, Min(0f)] private float esperaEntreImagenes = 1f;
    [SerializeField, Min(0f)] private float duracionFadeOut = 1.5f;
    [Tooltip("La ultima imagen se queda al 100% durante este tiempo, despues de disparar su SFX.")]
    [SerializeField, Min(0f)] private float esperaUltimaImagen = 3f;
    [Tooltip("Destino tras la cinematica. Actualmente el selector; se puede cambiar al tutorial mas adelante.")]
    [SerializeField] private string escenaSiguiente = "Assets/Design/Scenes/SELECTOR NIVELES/selec nivel scene.unity";

    private bool tieneFoco = true;
    private bool aplicacionPausada;
    private bool pausaPorVentana;
    private bool reanudarPendiente;
    private bool audioPausadoAnterior;
    private float escalaAnterior;
    private float velocidadAnimacion = 1f;
    private bool relojListo;
    private bool musicaEmpezo;
    private bool musicaTermino;
    private int ultimasMuestras;
    private double tiempoCinematica;
    private double ultimoDsp;
    private double ultimoTiempoAnimador;

    // Un solo reloj: las muestras que realmente ha reproducido la musica.
    // Si no hay pista, o ya termino, continuar con el reloj del sistema de audio.
    private double TiempoCinematica
    {
        get { ActualizarReloj(); return tiempoCinematica; }
    }

    private void ActualizarReloj(bool detectarFinal = true)
    {
        if (!relojListo || pausaPorVentana || reanudarPendiente) return;
        double dsp = AudioSettings.dspTime;
        if (AudioListener.pause) { ultimoDsp = dsp; return; }
        if (musica != null && musica.clip != null && !musicaTermino)
        {
            AudioClip clip = musica.clip;
            int muestras = musica.timeSamples;
            if (musica.isPlaying)
            {
                musicaEmpezo = true;
                int avance = muestras - ultimasMuestras;
                if (avance < 0 && musica.loop) avance += clip.samples;
                tiempoCinematica += Math.Max(0, avance) / (double)clip.frequency;
                ultimasMuestras = muestras;
            }
            else if (detectarFinal && musicaEmpezo && tieneFoco && !aplicacionPausada)
            {
                tiempoCinematica += Math.Max(0, clip.samples - ultimasMuestras) / (double)clip.frequency;
                musicaTermino = true;
            }
        }
        else tiempoCinematica += Math.Max(0d, dsp - ultimoDsp);
        ultimoDsp = dsp;
    }

    private void OnApplicationFocus(bool foco)
    {
        tieneFoco = foco;
        ActualizarPausaVentana();
    }

    private void OnApplicationPause(bool pausa)
    {
        aplicacionPausada = pausa;
        ActualizarPausaVentana();
    }

    private void ActualizarPausaVentana()
    {
        bool pausar = !tieneFoco || aplicacionPausada;
        if (pausar == pausaPorVentana) return;
        if (pausar)
        {
            if (reanudarPendiente) { reanudarPendiente = false; pausaPorVentana = true; return; }
            ActualizarReloj(false);
            escalaAnterior = Time.timeScale;
            audioPausadoAnterior = AudioListener.pause;
            if (musica != null) musica.Pause();
            Time.timeScale = 0f;
            AudioListener.pause = true;
            pausaPorVentana = true;
        }
        else
        {
            pausaPorVentana = false;
            reanudarPendiente = true;
        }
    }

    private void LateUpdate()
    {
        if (reanudarPendiente) RestaurarPausa();
        if (!relojListo || pausaPorVentana) return;
        double ahora = TiempoCinematica;
        if (animador != null && animador.isActiveAndEnabled)
        {
            // Sin avance automatico por frames: el Animator recibe el mismo
            // tiempo reproducido por la musica que usan los fades y las esperas.
            animador.speed = velocidadAnimacion;
            animador.Update((float)Math.Max(0d, ahora - ultimoTiempoAnimador));
            animador.speed = 0f;
        }
        ultimoTiempoAnimador = ahora;
    }

    private void RestaurarPausa()
    {
        if (pausaPorVentana || reanudarPendiente)
        {
            if (musica != null) musica.UnPause();
            Time.timeScale = escalaAnterior;
            AudioListener.pause = audioPausadoAnterior;
            ultimoDsp = AudioSettings.dspTime;
            pausaPorVentana = false;
        }
        reanudarPendiente = false;
    }

    private void OnDisable()
    {
        RestaurarPausa();
        if (relojListo && animador != null) animador.speed = velocidadAnimacion;
    }

    private IEnumerator Start()
    {
        if (pantalla == null) yield break;
        if (animador == null) animador = pantalla.GetComponent<Animator>();
        if (animador == null) animador = pantalla.gameObject.AddComponent<Animator>();
        velocidadAnimacion = animador.speed;
        animador.speed = 0f;
        animador.enabled = false;
        ultimoDsp = AudioSettings.dspTime;
        ultimasMuestras = musica != null && musica.clip != null ? musica.timeSamples : 0;
        musicaEmpezo = musica != null && musica.isPlaying;
        relojListo = true;
        pantalla.color = new Color(1f, 1f, 1f, 0f);
        yield return Esperar(0f);
        int ultima = diapositivas == null ? -1
            : Array.FindLastIndex(diapositivas, EsValida);
        if (ultima < 0)
        {
            Debug.LogWarning("Asigna al menos una imagen en PresentacionImagenes para reproducir la secuencia.", this);
            yield break;
        }

        for (int i = 0; i <= ultima; i++)
        {
            Diapositiva diapositiva = diapositivas[i];
            if (!EsValida(diapositiva)) continue;
            animador.enabled = false;
            pantalla.sprite = diapositiva.imagen;
            if (diapositiva.animacion != null)
            {
                animador.runtimeAnimatorController = diapositiva.animacion;
                animador.enabled = true;
                animador.Rebind();
                animador.Update(0f);
                ultimoTiempoAnimador = TiempoCinematica;
            }
            yield return Fade(0f, 1f, duracionFadeIn);

            // Fade termina fijando exactamente alpha = 1 antes del sonido.
            if (fuenteSfx != null && diapositiva.sfx != null)
                fuenteSfx.PlayOneShot(diapositiva.sfx, volumenSfx);

            if (i == ultima)
            {
                yield return Esperar(esperaUltimaImagen);
                break; // La ultima no hace fade out: permanece al 100% hasta cambiar de escena.
            }

            yield return Esperar(esperaEntreImagenes);
            yield return Fade(1f, 0f, duracionFadeOut);
        }

        if (!Application.CanStreamedLevelBeLoaded(escenaSiguiente))
        {
            Debug.LogError($"Agrega '{escenaSiguiente}' a la Scene List del build.", this);
            yield break;
        }
        Time.timeScale = 1f;
        yield return SceneManager.LoadSceneAsync(escenaSiguiente);
    }

    private static bool EsValida(Diapositiva diapositiva) =>
        diapositiva != null && (diapositiva.imagen != null || diapositiva.animacion != null);

    private IEnumerator Esperar(float duracion)
    {
        double fin = TiempoCinematica + Math.Max(0f, duracion);
        while (pausaPorVentana || reanudarPendiente || TiempoCinematica < fin)
            yield return null;
    }

    private IEnumerator Fade(float desde, float hasta, float duracion)
    {
        double inicio = TiempoCinematica;
        Color color = Color.white;
        color.a = desde;
        pantalla.color = color;
        while (pausaPorVentana || reanudarPendiente || TiempoCinematica - inicio < duracion)
        {
            if (!pausaPorVentana && !reanudarPendiente && duracion > 0f)
            {
                color.a = Mathf.Lerp(desde, hasta, (float)((TiempoCinematica - inicio) / duracion));
                pantalla.color = color;
            }
            yield return null;
        }
        color.a = hasta;
        pantalla.color = color;
    }
}
