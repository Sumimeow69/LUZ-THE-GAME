using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Rendering.Universal;
using Unity.Cinemachine;


public class Playerinteract : MonoBehaviour
{


    [Header("Progreso de la galeria")]
    [SerializeField] private string idNivelGaleria;
    [SerializeField] private bool esUltimoNivel;

    [Header("///////////////////////")]

    [Header("Sonidos del almacen")]
    [SerializeField] private AudioSource fuenteAlmacen;
    [SerializeField] private AudioClip sonidoDeposito;
    [SerializeField] private AudioClip sonidoCompletado;
    [SerializeField] private AudioClip sonidoSinAjolotes;

    [SerializeField, Range(0f, 1f)]
    private float volumenAlmacen = 1f;

    private bool completandoNivel = false;
    private float escalaTiempoAnterior;
    private bool pasadizoFinalAbierto;

    [Header("Pasadizo final opcional")]
    [SerializeField] private GameObject bloquePasadizoFinal;
    [Tooltip("Hikari de gameplay que se apaga al completar el almacen y abrir este pasadizo.")]
    [SerializeField] private GameObject hikariAlAbrirPasadizo;
    [Tooltip("Suena una sola vez al abrir el camino, usando la fuente del almacen.")]
    [SerializeField] private AudioClip sonidoAperturaPasadizo;
    [SerializeField, Range(0f, 1f)] private float volumenAperturaPasadizo = 1f;

    [Header("ALMACEN SETTINGS")]

    [Tooltip("Opcional. Contador del almacen, con TextMeshPro en el mundo o en un Canvas.")]
    [SerializeField] private TMP_Text textoAlmacen;

    [SerializeField] GameObject AvisoAlmacen;
    [SerializeField] private int escenaSiguiente = 1;
    private bool almacenTrigger = false;
    private int ajolotesAlmacenados = 0;



    [Header("Sonido al recoger ajolotes")]
    [SerializeField] private AudioSource fuenteRecoleccion;
    [SerializeField] private AudioClip sonidoRecoleccion;

    [SerializeField, Range(0f, 1f)]
    private float volumenRecoleccion = 1f;

    [Header("Sonido al perder ajolotes (Hikari y cuadros)")]
    [SerializeField] private AudioClip sonidoPerdidaAjolotes;
    [SerializeField, Range(0f, 1f)] private float volumenPerdidaAjolotes = 1f;
    private AudioSource fuentePerdidaAjolotes;

    [SerializeField]
    private float[] pitchesRecoleccion =
    {
    1f, 1.1f, 1.2f, 1.3f, 1.4f, 1.5f
};


    [Tooltip("Opcional. Contador de recolectados. Puede quedar en None si la escena no lo usa.")]
    [SerializeField] private TMP_Text textoAjolotes;
    [SerializeField] private int ajolotesTotales = 4;

    private int ajolotesRecolectados = 0;
    private List<GameObject> ajolotesRecolectadosObjetos = new List<GameObject>();
    private readonly HashSet<GameObject> ajolotesEsperandoSalida = new();


    private cuadroscript cuadroActual;

    private SpriteRenderer spriteRenderer;
    private movementpj movimiento;
    private Collider2D playerCollider;


    [SerializeField] private SpriteRenderer spriteCofre;
    private Coroutine efectoCofre;

    private bool teletransportando = false;

    private bool salidaPendiente = false;
    private int teclaTPPendiente = -1; // W=0, A=1, S=2, D=3; -1 = ninguna.

    [Header("Entrada y salida del cuadro")]
    [SerializeField, Min(0f)] private float demoraEntrada = 0.2f;
    [InspectorName("Duracion camara entrada y salida")]
    [Tooltip("Duracion del blend de camara al entrar y salir. Conserva la curva del Brain y no cambia los TP.")]
    [SerializeField, Min(0f)] private float duracionCamaraEntradaCuadro = 0.25f;

    private bool bloqueadoPorPresentacionHikari;
    public bool entrandoAlCuadro = false;
    private cuadroscript cuadroSaliendo;

    [Header("Luz al entrar y salir de cuadros")]
    [Tooltip("Si queda vacia, usa la Light2D hija de Jesus.")]
    [SerializeField] private Light2D luzJesus;
    [Tooltip("Opcional. Si queda vacia, crea una replica de la luz de Jesus en la Main Camera al entrar.")]
    [SerializeField] private Light2D luzCamaraCuadros;
    [SerializeField, Min(0f)] private float duracionCambioLuz = 0.2f;

    private LuzCuadros lucesCuadros;

    [Header("Encuadre durante el TP")]
    [SerializeField] private bool abrirVistaDuranteTP = true;
    [Tooltip("Opcional. Si queda vacia, busca la CinemachineCamera que sigue a Jesus.")]
    [SerializeField] private CinemachineCamera camaraJesus;
    [SerializeField, Min(0f)] private float duracionAbrirZoomTP = 0.2f;
    [SerializeField, Min(0f)] private float duracionCerrarZoomTP = 0.2f;

    private ZoomCuadros zoomCuadros;

    private FilaAjolotes fila;

    [Header("Ref Visual Cue")]
    [SerializeField] private visualcuecercania indicador;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        movimiento = GetComponent<movementpj>();
        playerCollider = GetComponent<Collider2D>();
        fila = GetComponent<FilaAjolotes>();
        if (luzJesus == null)
            luzJesus = GetComponentInChildren<Light2D>(true);
        lucesCuadros = new LuzCuadros(luzJesus, luzCamaraCuadros, duracionCambioLuz);
        zoomCuadros = new ZoomCuadros(transform, camaraJesus,
            duracionAbrirZoomTP, duracionCerrarZoomTP);
        ActualizarTextoAjolotes();
        ActualizarTextoAlmacen();
    }

    private void AjustarBlendEntradaCuadro(CinemachineCore.BlendEventParams evento)
    {
        if (!entrandoAlCuadro || teletransportando || cuadroActual == null ||
            evento.Blend == null || evento.Origin is not CinemachineBrain brain ||
            brain.OutputCamera != Camera.main)
        {
            return;
        }

        if (evento.Blend.CamB is CinemachineVirtualCameraBase destino &&
            cuadroActual.EsCamaraDelCuadro(destino.transform))
        {
            // Mantener Ease In Out (o la curva elegida) y ajustar solo esta entrada.
            evento.Blend.Duration = Mathf.Max(0f, duracionCamaraEntradaCuadro);
        }
    }

    private void AjustarBlendSalidaCuadro(CinemachineCore.BlendEventParams evento)
    {
        if (entrandoAlCuadro || teletransportando || cuadroSaliendo == null ||
            evento.Blend == null || evento.Origin is not CinemachineBrain brain ||
            brain.OutputCamera != Camera.main)
            return;

        if (evento.Blend.CamA is not CinemachineVirtualCameraBase origen ||
            !cuadroSaliendo.EsCamaraDelCuadro(origen.transform) ||
            evento.Blend.CamB is not CinemachineVirtualCameraBase destino)
            return;

        Transform seguimiento = destino.Follow;
        if (seguimiento == null ||
            (seguimiento != transform && !seguimiento.IsChildOf(transform)))
            return;

        evento.Blend.Duration = Mathf.Max(0f, duracionCamaraEntradaCuadro);
        cuadroSaliendo = null;
        CinemachineCore.BlendCreatedEvent.RemoveListener(AjustarBlendSalidaCuadro);
    }

    private void Update()
    {
        lucesCuadros?.Actualizar(Time.deltaTime);

        if (bloqueadoPorPresentacionHikari)
            return;

        if (completandoNivel)
        {
            salidaPendiente = false;
            teclaTPPendiente = -1;
            return;
        }

        if (Time.timeScale == 0f)
            return;

        bool presionoE = ControlesJuego.InteraccionPulsada;
        if (cuadroActual != null && (cuadroActual.IsInside || entrandoAlCuadro || teletransportando) &&
            ControlesJuego.VolverPulsado)
        {
            presionoE = true;
            ControlesJuego.ConsumirVolver();
        }
        int teclaTP = LeerTeclaTP();

        bool enTransicion = entrandoAlCuadro ||
                            teletransportando ||
                            (cuadroActual != null && cuadroActual.EnTransicion);

        if (enTransicion)
        {
            // Recordar una salida mientras entra o llega por TP.
            if (presionoE && cuadroActual != null)
            {
                salidaPendiente = true;
                teclaTPPendiente = -1;
            }
            else if (!salidaPendiente && teclaTP >= 0)
            {
                // Guardar la direccion, para usar las conexiones del cuadro de llegada.
                teclaTPPendiente = teclaTP;
            }

            return;
        }

        // Consumir primero la salida que quedó guardada.
        if (salidaPendiente)
        {
            salidaPendiente = false;
            teclaTPPendiente = -1;

            if (cuadroActual != null && cuadroActual.IsInside)
            {
                Interactuar();
                return;
            }
        }

        if (presionoE)
        {
            teclaTPPendiente = -1;
            if (cuadroActual != null)
            {
                Interactuar();
                // Guardar E hasta terminar trans.
                if (entrandoAlCuadro && teclaTP >= 0)
                    teclaTPPendiente = teclaTP;
            }
            else if (almacenTrigger)
            {
                if (AvisoAlmacen != null)
                    AvisoAlmacen.SetActive(false);

                DepositarAjolotes();
            }
            return;
        }

        if (cuadroActual == null || !cuadroActual.IsInside)
        {
            teclaTPPendiente = -1;
            return;
        }

        if (teclaTP >= 0)
            teclaTPPendiente = teclaTP;

        if (teclaTPPendiente < 0 || !cuadroActual.ListoParaTP)
            return;

        // Consumir una sola vez, incluso si este cuadro no tiene esa direccion.
        int direccion = teclaTPPendiente;
        teclaTPPendiente = -1;
        cuadroscript destino = cuadroActual.GetDestinoTP(direccion);
        if (destino != null)
            TeletransportarACuadro(destino);
    }

    private static int LeerTeclaTP()
    {
        return ControlesJuego.DireccionTeleport();
    }
    private void DepositarAjolotes()
    {
        if (completandoNivel)
            return;

        // Rojo si no lleva ninguno
        if (ajolotesRecolectados <= 0)
        {
            SonarAlmacen(sonidoSinAjolotes);

            if (spriteCofre != null)
            {
                if (efectoCofre != null)
                    StopCoroutine(efectoCofre);

                efectoCofre = StartCoroutine(EfectoCofre(Color.red));
            }

            return;
        }

        ajolotesAlmacenados += ajolotesRecolectados;

        ProgresoGaleria.RegistrarDeposito(idNivelGaleria,ajolotesAlmacenados);

        ajolotesRecolectados = 0;

        fila.Limpiar();
        ajolotesRecolectadosObjetos.Clear();

        ActualizarTextoAlmacen();

        ActualizarTextoAjolotes();

        if (spriteCofre != null)
        {
            if (efectoCofre != null)
                StopCoroutine(efectoCofre);

            efectoCofre = StartCoroutine(EfectoCofre(Color.green));
        }

        // Verde y se completa el nivel
        if (!pasadizoFinalAbierto && ajolotesAlmacenados >= ajolotesTotales)
        {
            completandoNivel = true;
            escalaTiempoAnterior = Time.timeScale;
            Time.timeScale = 0f;

            SonarAlmacen(sonidoCompletado);

            StartCoroutine(CompletarNivel());
        }
        else
        {
            // Verde + faltan aún
            SonarAlmacen(sonidoDeposito);
        }
    }
    private void Interactuar()
    {
        if (cuadroActual == null || entrandoAlCuadro)
            return;

        if (!cuadroActual.IsInside)
        {
            StartCoroutine(EntrarAlCuadro());
        }
        else
        {
            teclaTPPendiente = -1;

            // Guardar transform antes de desactivar su camara.
            cuadroSaliendo = cuadroActual;
            CinemachineCore.BlendCreatedEvent.RemoveListener(AjustarBlendSalidaCuadro);
            CinemachineCore.BlendCreatedEvent.AddListener(AjustarBlendSalidaCuadro);
            cuadroActual.SalirDelCuadro();
            lucesCuadros?.Salir();

            spriteRenderer.enabled = true;
            movimiento.enabled = true;

            if (indicador != null)
                indicador.SetDentroDeCuadro(false);
        }
    }

    private IEnumerator EntrarAlCuadro()
    {
        CinemachineCore.BlendCreatedEvent.RemoveListener(AjustarBlendSalidaCuadro);
        cuadroSaliendo = null;
        entrandoAlCuadro = true;

        // Guardamos el cuadro para mantener la misma referencia.
        cuadroscript destino = cuadroActual;

        // Se queda quieto, pero todavía es visible y vulnerable.
        movimiento.enabled = false;
        destino.OcultarAviso();

        yield return new WaitForSeconds(demoraEntrada);

        // Recién ahora se considera oculto.
        PerderAjolotes();
        spriteRenderer.enabled = false;
        lucesCuadros?.Entrar(Camera.main);

        if (indicador != null)
            indicador.SetDentroDeCuadro(true);

        // Cinemachine reinicia BlendCreatedEvent despues de OnEnable al arrancar Play.
        // Escuchar el evento actual justo antes de activar la camara de entrada.
        CinemachineCore.BlendCreatedEvent.RemoveListener(AjustarBlendEntradaCuadro);
        CinemachineCore.BlendCreatedEvent.AddListener(AjustarBlendEntradaCuadro);
        yield return destino.EntrarConTransicion();
        CinemachineCore.BlendCreatedEvent.RemoveListener(AjustarBlendEntradaCuadro);

        entrandoAlCuadro = false;
    }

    public void TeletransportarACuadro(cuadroscript destino)
    {
        if (completandoNivel || destino == null ||
            destino == cuadroActual ||
            teletransportando ||
            entrandoAlCuadro ||
            cuadroActual == null ||
            !cuadroActual.ListoParaTP)
        {
            return;
        }

        Transform salida = destino.GetPuntoSalida();

        if (salida == null)
            return;

        teclaTPPendiente = -1;
        StartCoroutine(TransicionEntreCuadros(destino, salida));
    }

    private IEnumerator TransicionEntreCuadros(cuadroscript destino, Transform salida)
    {
        teletransportando = true;

        // Apaga visual cue
        if (indicador != null)
            indicador.SetTeletransportandose(true);

        // Abrir el encuadre antes del salto, con Jesus todavia en el cuadro de origen
        if (abrirVistaDuranteTP)
            yield return zoomCuadros.Abrir();

        // Apagar el contenido del cuadro anterior
        cuadroActual.DesactivarEvento();
        cuadroActual.OcultarAviso();

        // Mantener a Jesús oculto y sin movimiento
        spriteRenderer.enabled = false;
        movimiento.enabled = false;

        // Marcar el destino antes de moverlo para mantenerlo protegido
        cuadroActual = destino;
        destino.IsInside = true;

        transform.position = salida.position;

        // Sprite del cuadro → flechas → parpadeo y TP
        IEnumerator llegadaCamara = zoomCuadros.Activo ? zoomCuadros.Llegar() : null;
        yield return destino.EntrarConTransicion(true, llegadaCamara);

        teletransportando = false;

        if (indicador != null)
        {
            indicador.SetDentroDeCuadro(true);
            indicador.SetTeletransportandose(false);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (completandoNivel)
            return;

        if (other.CompareTag("Cuadro"))
        {
            cuadroscript cuadro = other.GetComponent<cuadroscript>();

            if (cuadro != null)
            {
                // Si esta haciendo un TP, no modificara cuadroActual
                if (!teletransportando)
                {
                    cuadroActual = cuadro;
                }

                // Mostrar aviso solamente si no esta dentro
                if (cuadro != cuadroActual || !cuadro.IsInside)
                {
                    cuadro.MostrarAviso();
                }
            }
        }

        if (other.CompareTag("Almacen"))
        {
            almacenTrigger = true;

            if (AvisoAlmacen != null)
            {
                AvisoAlmacen.SetActive(true);
            }
        }

        if (other.CompareTag("Ajolote") &&
            !ajolotesEsperandoSalida.Contains(other.gameObject) &&
            !ajolotesRecolectadosObjetos.Contains(other.gameObject))
        {
            ajolotesRecolectados++;

            ajolotesRecolectadosObjetos.Add(other.gameObject);

            SonarRecoleccion();

            ActualizarTextoAjolotes();

            other.gameObject.SetActive(false);


            fila.Agregar(other.gameObject);
        }
    }

    private IEnumerator EfectoCofre(Color color)
    {
        spriteCofre.color = color;

        yield return new WaitForSeconds(0.15f);

        spriteCofre.color = Color.white;
        efectoCofre = null;
    }

    public void PerderAjolote(GameObject ajolote)
    {
        if (completandoNivel || ajolote == null ||
            !ajolotesRecolectadosObjetos.Remove(ajolote))
        {
            return;
        }

        fila.Quitar(ajolote);
        ajolote.SetActive(true);

        // Si reaparece debajo de Jesus, esperar a que salga antes de recogerlo otra vez.
        if (EstaTocandoAjolote(ajolote.GetComponent<Collider2D>()))
            ajolotesEsperandoSalida.Add(ajolote);

        ajolotesRecolectados = ajolotesRecolectadosObjetos.Count;
        ActualizarTextoAjolotes();
        SonarPerdidaAjolotes();
    }

    private bool EstaTocandoAjolote(Collider2D ajolote)
    {
        if (playerCollider == null || ajolote == null)
            return false;

        ColliderDistance2D distancia = Physics2D.Distance(playerCollider, ajolote);
        return distancia.isValid && distancia.distance <= 0f;
    }

    private void PerderAjolotes()
    {
        bool teniaAjolotes = ajolotesRecolectadosObjetos.Count > 0;
        fila.Limpiar();

        foreach (GameObject ajolote in ajolotesRecolectadosObjetos)
        {
            ajolote.SetActive(true);
        }

        ajolotesRecolectadosObjetos.Clear();

        ajolotesRecolectados = 0;

        ActualizarTextoAjolotes();

        if (teniaAjolotes)
            SonarPerdidaAjolotes();
    }
    private void OnTriggerExit2D(Collider2D other)
    {
        if (completandoNivel)
            return;

        // Ignorar salidas antiguas de cuando el original se desactivo al recogerlo.
        if (other.CompareTag("Ajolote") && !EstaTocandoAjolote(other))
            ajolotesEsperandoSalida.Remove(other.gameObject);

        if (other.CompareTag("Almacen"))
        {
            almacenTrigger = false;

            if (AvisoAlmacen != null)
            {
                AvisoAlmacen.SetActive(false);
            }
        }

        if (other.CompareTag("Cuadro"))
        {
            cuadroscript cuadro = other.GetComponent<cuadroscript>();

            if (cuadro != null)
            {

                if (cuadro == cuadroActual && !teletransportando && !entrandoAlCuadro && !cuadro.IsInside)
                {
                    cuadroActual.OcultarAviso();
                    cuadroActual = null;
                }
                else
                {
                    cuadro.OcultarAviso();
                }
            }
        }
    }

    public void EstablecerBloqueoPresentacionHikari(bool bloqueado)
    {
        bloqueadoPorPresentacionHikari = bloqueado;
        salidaPendiente = false;
        teclaTPPendiente = -1;
    }

    // Estado logico: el sprite/collider de Jesus no tiene que estar sobre el cuadro.
    public bool DentroDeCuadro => cuadroActual != null && cuadroActual.IsInside;
    public cuadroscript CuadroActual => DentroDeCuadro ? cuadroActual : null;

    public bool EstaDentroDelCuadro() => DentroDeCuadro;

    private string NumeroConSprites(int numero)
    {
        string resultado = "";

        foreach (char digito in numero.ToString())
        {
            resultado += $"<sprite name=\"{digito}\">";
        }

        return resultado;
    }

    private void ActualizarTextoAjolotes()
    {
        if (textoAjolotes != null)
        {
            textoAjolotes.text = "Recolectados: " + ajolotesRecolectados + "/" +
                (ajolotesTotales - ajolotesAlmacenados);
        }
    }

    private void ActualizarTextoAlmacen()
    {
        if (textoAlmacen != null)
        {
            textoAlmacen.text = $"<voffset=0.1em>{NumeroConSprites(ajolotesAlmacenados)}  </voffset>  " + $"<space=0.2em>{NumeroConSprites(ajolotesTotales)}";
        }
    }



    private void SonarRecoleccion()
    {
        if (fuenteRecoleccion == null ||
            sonidoRecoleccion == null ||
            pitchesRecoleccion == null ||
            pitchesRecoleccion.Length == 0)
        {
            return;
        }

        int progreso = ajolotesAlmacenados + ajolotesRecolectados;
        int total = Mathf.Max(1, ajolotesTotales);

        // Primer ajolote: primera variante.
        // Último ajolote: última variante.
        float proporcion = total > 1
            ? Mathf.Clamp01((progreso - 1f) / (total - 1f))
            : 0f;

        int variante = Mathf.RoundToInt(
            proporcion * (pitchesRecoleccion.Length - 1)
        );

        fuenteRecoleccion.pitch = Mathf.Clamp(
            pitchesRecoleccion[variante],
            0.1f,
            3f
        );

        fuenteRecoleccion.PlayOneShot(
            sonidoRecoleccion,
            volumenRecoleccion
        );
    }



    private void SonarPerdidaAjolotes()
    {
        if (sonidoPerdidaAjolotes == null)
            return;

        if (fuentePerdidaAjolotes == null)
        {
            fuentePerdidaAjolotes = gameObject.AddComponent<AudioSource>();
            fuentePerdidaAjolotes.playOnAwake = false;
            fuentePerdidaAjolotes.spatialBlend = 0f;
        }

        fuentePerdidaAjolotes.PlayOneShot(sonidoPerdidaAjolotes, volumenPerdidaAjolotes);
    }

    private void SonarAlmacen(AudioClip clip)
    {
        if (fuenteAlmacen != null && clip != null)
        {
            fuenteAlmacen.PlayOneShot(clip, volumenAlmacen);
        }
    }

    private IEnumerator CompletarNivel()
    {
        // Esperar a que termine el sonido de completar el almacén.
        float espera = 0f;

        if (fuenteAlmacen != null && sonidoCompletado != null)
        {
            espera = sonidoCompletado.length /
                     Mathf.Max(0.01f, Mathf.Abs(fuenteAlmacen.pitch));
        }

        yield return new WaitForSecondsRealtime(espera);

        // Restaurar el tiempo antes de que se inicialice la siguiente escena.
        scenemanagerboton.nivelParaReplay =
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex;
        Time.timeScale = escalaTiempoAnterior;

        ProgresoGaleria.RegistrarNivelCompletado(idNivelGaleria);
        if (esUltimoNivel)
            ProgresoGaleria.RegistrarFinal(); //Curi foto real

        if (bloquePasadizoFinal != null)
        {
            pasadizoFinalAbierto = true;
            completandoNivel = false;
            bloquePasadizoFinal.SetActive(false);
            if (hikariAlAbrirPasadizo != null)
                hikariAlAbrirPasadizo.SetActive(false);
            if (fuenteAlmacen != null && sonidoAperturaPasadizo != null)
                fuenteAlmacen.PlayOneShot(sonidoAperturaPasadizo, volumenAperturaPasadizo);
            yield break;
        }

        UnityEngine.SceneManagement.SceneManager.LoadScene(escenaSiguiente);
    }

    private void OnDisable()
    {
        salidaPendiente = false;
        teclaTPPendiente = -1;
        CinemachineCore.BlendCreatedEvent.RemoveListener(AjustarBlendEntradaCuadro);
        CinemachineCore.BlendCreatedEvent.RemoveListener(AjustarBlendSalidaCuadro);
        cuadroSaliendo = null;
        lucesCuadros?.Restaurar();
        zoomCuadros?.Cancelar();

        if (completandoNivel)
        {
            Time.timeScale = escalaTiempoAnterior;
            StopAllCoroutines();
            completandoNivel = false;
        }
    }

    private void OnDestroy()
    {
        lucesCuadros?.Liberar();
        zoomCuadros?.Cancelar();
    }

    public void ConfigurarObjetivoAjolotes(int cantidad)
    {
        ajolotesTotales = Mathf.Max(1, cantidad);

        ActualizarTextoAjolotes();
        ActualizarTextoAlmacen();
    }

}
