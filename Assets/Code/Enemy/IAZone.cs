using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

public enum EstadoIA { Patrullando, Persiguiendo }

[System.Serializable]
public struct ZonaPatrulla
{
    public string nombreZona;
    public Transform[] puntosDeZona;
    public float tiempoEnZona;
}

public class IAZone : MonoBehaviour
{
    [Header("Configuración de Zonas")]
    public List<ZonaPatrulla> zonas;
    private int zonaActualIndex = 0;
    private int puntoActualIndex = 0;
    private float timerZona = 0f;
    private bool timerZonaActivo = false;

    [Header("Giro Rápido al Llegar")]
    [SerializeField] private float duracionMirarCadaLado = 0.45f;
    [SerializeField] private float duracionMirarAlPerderVista = 1.1f;
    [SerializeField, Range(0f, 1f)] private float velocidadAnimacionAlGirar = 0.25f;
    private bool mirandoAlrededor = false;
    private float timerGiro = 0f;
    private float duracionGiroActual = 0.45f;
    private bool mirarPrimeroIzquierda = true;

    [Header("Encuentros por Cercanía")]
    [SerializeField] private float distanciaMinimaCerca = 6f;
    [SerializeField] private float distanciaMaximaCerca = 14f;
    [SerializeField, Range(0f, 1f)] private float probabilidadZonaCercana = 0.75f;

    [Header("Detección y Persecución")]
    public float radioDeteccion = 4f;
    public LayerMask capaJugador;
    public LayerMask capaObstaculos;
    public Transform transformJugador;
    public float tiempoParaPerderVista = 3f;
    private float timerPerdidaVista = 0f;

    [Header("Transformación y Cámara")]
    [SerializeField] private float duracionTransformacion = 0.65f;
    [SerializeField] private MonoBehaviour scriptMovimientoJugador;
    [SerializeField] private Transform camaraParaShake;
    [SerializeField] private float duracionShake = 0.3f;
    [SerializeField] private float intensidadShake = 0.25f;

    [Header("Zoom de la primera deteccion")]
    [SerializeField] private bool zoomPrimeraDeteccion = true;
    [SerializeField, Min(0f)] private float duracionAcercamientoHikari = 0.25f;
    [SerializeField, Min(0.01f)] private float tamanoCamaraHikari = 2.63f;
    [SerializeField, Min(0f)] private float duracionRegresoDeHikari = 0.25f;
    [Tooltip("Se suma al centro visible del sprite de Hikari.")]
    [SerializeField] private Vector2 desplazamientoEnfoqueHikari;

    [Header("Derrota al tocar a Jesus")]
    [SerializeField] private TransicionDerrotaHikari.Ajustes transicionDerrota = new();

    private readonly ZoomDeteccionHikari zoomDeteccion = new();
    private Coroutine presentacionPrimeraDeteccion;
    private MonoBehaviour movimientoBloqueado;
    private bool movimientoEstabaHabilitado;
    private Playerinteract interaccionBloqueada;
    private Rigidbody2D cuerpoBloqueado;
    private RigidbodyConstraints2D restriccionesPrevias;
    private Animator animacionJugadorBloqueada;
    private float velocidadAnimacionJugadorPrevia;
    private bool controlesBloqueados;
    private movementpj movimientoInformado;

    private bool transformandose = false;
    private bool transformacionPermanente = false;

    [Header("Velocidades")]
    public float velocidadPatrulla = 5f;
    public float velocidadPersecucion = 5.5f;
    [SerializeField] private float limiteVelocidadPersecucion = 7f;
    [SerializeField] private float tiempoParaVelocidadMaxima = 10f;
    private float velocidadActualPersecucion;

    [Header("Giros mas rapidos durante la persecucion")]
    [SerializeField, Min(1f)] private float aceleracionGiroMaxima = 80f;
    [SerializeField, Min(0.1f)] private float tiempoParaGiroMaximo = 10f;
    private float aceleracionGiroInicial;
    private float tiempoPersiguiendo;

    private NavMeshAgent agent;
    private EstadoIA estadoActual = EstadoIA.Patrullando;

    private Animator animator;

    [Header("Iluminacion de Persecucion")]
    [SerializeField] private Light2D luzPersecucion;
    [SerializeField, Range(0f, 1f)] private float opacidadMaxima = 1f;
    [SerializeField, Min(0.01f)] private float velocidadOpacidad = 0.5f;

    [Header("Sonido de detección")]
    [SerializeField] private AudioSource fuenteDeteccion;
    [SerializeField] private AudioClip sonidoDeteccion;
    [SerializeField, Range(0f, 1f)] private float volumenDeteccion = 1f;

    [Header("Filtro de persecución")]
    [SerializeField] private Volume filtroPersecucion;
    [SerializeField, Min(0.01f)] private float duracionFade = 0.25f;

    [Header("Tension por cercania antes de detectar")]
    [SerializeField] private bool tensionPorCercania = true;
    [Tooltip("Misma distancia lejana del pitch de la musica en tus niveles.")]
    [SerializeField, Min(0.1f)] private float distanciaInicioTension = 13f;
    [SerializeField, Min(0f)] private float distanciaMaximaTension = 2f;
    [SerializeField, Range(0f, 0.9f)] private float pesoCrtMaximoCercania = 0.4f;
    [SerializeField, Range(0f, 0.9f)] private float luzMaximaCercania = 0.45f;
    [SerializeField, Min(0.01f)] private float duracionTensionCercania = 0.7f;

    private Transform jugadorParaTension;
    private Light2D luzPreparada;
    private float intensidadOriginalLuz;
    private Color colorOriginalLuz;
    private float nivelLuzActual;

    [Header("Ref Visual Cue")]
    [SerializeField] private visualcuecercania indicador;

    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        velocidadActualPersecucion = velocidadPersecucion;
        PrepararLuzDeTension();
    }

    void Start()
    {
        if (filtroPersecucion != null)
        {
            filtroPersecucion.weight = 0f;
        }

        if (camaraParaShake == null && Camera.main != null)
        {
            camaraParaShake = Camera.main.transform;
        }

        duracionGiroActual = duracionMirarCadaLado;
        agent = GetComponent<NavMeshAgent>();
        aceleracionGiroInicial = agent.acceleration;
        agent.speed = velocidadPatrulla;
        velocidadActualPersecucion = velocidadPersecucion;

        PrepararNuevaZona(true, false);
    }

    private void OnValidate()
    {
        if (tiempoParaVelocidadMaxima < 0.01f)
        {
            tiempoParaVelocidadMaxima = 0.01f;
        }

        if (limiteVelocidadPersecucion < velocidadPersecucion)
        {
            limiteVelocidadPersecucion = velocidadPersecucion;
        }
    }

    private void PrepararLuzDeTension()
    {
        if (luzPersecucion == null || luzPreparada == luzPersecucion)
            return;
        luzPreparada = luzPersecucion;
        intensidadOriginalLuz = luzPersecucion.intensity;
        colorOriginalLuz = luzPersecucion.color;
        nivelLuzActual = 0f;
        luzPersecucion.intensity = 0f;
    }

    private float CalcularCercaniaParaTension()
    {
        if (!tensionPorCercania)
            return 0f;
        Transform objetivo = transformJugador;
        if (objetivo == null)
        {
            if (jugadorParaTension == null)
            {
                GameObject jugador = GameObject.FindGameObjectWithTag("Player");
                if (jugador != null)
                    jugadorParaTension = jugador.transform;
            }
            objetivo = jugadorParaTension;
        }
        if (objetivo == null)
            return 0f;
        Playerinteract interaccion = objetivo.GetComponentInParent<Playerinteract>(true);
        if (interaccion != null && interaccion.EstaDentroDelCuadro())
            return 0f;
        float lejos = Mathf.Max(distanciaInicioTension, distanciaMaximaTension + 0.1f);
        float cercania = 1f - Mathf.InverseLerp(distanciaMaximaTension, lejos,
            Vector2.Distance(transform.position, objetivo.position));
        return Mathf.SmoothStep(0f, 1f, cercania);
    }

    private void ActualizarTensionVisual(float deltaTime)
    {
        bool persiguiendo = estadoActual == EstadoIA.Persiguiendo;
        float cercania = CalcularCercaniaParaTension();
        float topeCrt = Mathf.Clamp(pesoCrtMaximoCercania, 0f, 0.9f);
        float topeLuz = Mathf.Clamp(luzMaximaCercania, 0f, 0.9f);
        float objetivoCrt = persiguiendo ? 1f : cercania * topeCrt;
        float objetivoLuz = persiguiendo ? 1f : cercania * topeLuz;
        float respuesta = Mathf.Max(0.01f, duracionTensionCercania);
        // Reserve the final jump for detection. Even at contact proximity alone stays below 1.
        float pasoCrt = persiguiendo ? 1f / Mathf.Max(0.01f, duracionFade)
            : Mathf.Max(topeCrt, 0.1f) / respuesta;
        float pasoLuz = persiguiendo ? Mathf.Max(velocidadOpacidad, pasoCrt)
            : Mathf.Max(velocidadOpacidad, Mathf.Max(topeLuz, 0.1f) / respuesta);
        if (filtroPersecucion != null)
            filtroPersecucion.weight = Mathf.MoveTowards(filtroPersecucion.weight,
                objetivoCrt, pasoCrt * deltaTime);

        PrepararLuzDeTension();
        nivelLuzActual = Mathf.MoveTowards(nivelLuzActual, objetivoLuz, pasoLuz * deltaTime);
        if (luzPersecucion != null)
        {
            // Modulate the real light intensity while preserving the authored purple hue.
            Color color = colorOriginalLuz;
            color.a = 1f;
            luzPersecucion.color = color;
            luzPersecucion.intensity = intensidadOriginalLuz * opacidadMaxima * nivelLuzActual;
        }
    }

    void Update()
    {
        if (Time.timeScale == 0f)
        {
            return;
        }

        DeteccionJugador();

        if (estadoActual == EstadoIA.Patrullando)
        {
            ActualizarPatrullaje();
        }
        else if (estadoActual == EstadoIA.Persiguiendo)
        {
            ActualizarPersecucion();
        }

        ActualizarVelocidadDelJugador();

        if (indicador != null)
        {
            bool estaPersiguiendo = false;
            if (estadoActual == EstadoIA.Persiguiendo)
            {
                estaPersiguiendo = true;
            }
            indicador.SetEnPersecucion(estaPersiguiendo);
        }

        ActualizarTensionVisual(Time.deltaTime);

        Animaciones();
    }

    void Animaciones()
    {
        if (mirandoAlrededor || transformandose)
        {
            return;
        }

        if (animator != null)
        {
            animator.speed = 1f;
        }

        Vector3 velocidadAgente = agent.velocity;

        if (Mathf.Abs(velocidadAgente.x) > 0.01f || Mathf.Abs(velocidadAgente.y) > 0.01f)
        {
            Vector2 direccion = velocidadAgente.normalized;

            animator.SetFloat("VelocidadX", direccion.x);
            animator.SetFloat("VelocidadY", direccion.y);
        }
    }

    void DeteccionJugador()
    {
        if (transformandose)
        {
            return;
        }

        if (JugadorEstaOculto(transformJugador))
        {
            if (estadoActual == EstadoIA.Persiguiendo)
            {
                OlvidarJugador();
            }
            return;
        }

        Collider2D jugadorDetectado = Physics2D.OverlapCircle(transform.position, radioDeteccion, capaJugador);

        if (jugadorDetectado != null)
        {
            if (JugadorEstaOculto(jugadorDetectado.transform))
            {
                return;
            }

            RaycastHit2D hit = Physics2D.Linecast(transform.position, jugadorDetectado.transform.position, capaObstaculos);

            if (hit.collider != null)
            {
                if (estadoActual == EstadoIA.Persiguiendo)
                {
                    timerPerdidaVista += Time.deltaTime;
                    if (timerPerdidaVista >= tiempoParaPerderVista)
                    {
                        OlvidarJugador();
                    }
                }
                return;
            }

            transformJugador = jugadorDetectado.transform;

            if (estadoActual == EstadoIA.Patrullando)
            {
                estadoActual = EstadoIA.Persiguiendo;
                tiempoPersiguiendo = 0f;
                mirandoAlrededor = false;
                velocidadActualPersecucion = velocidadPersecucion;

                bool debeTransformar = false;
                if (!transformacionPermanente)
                {
                    transformacionPermanente = true;
                    debeTransformar = true;
                }

                if (animator != null)
                {
                    animator.speed = 1f;
                }

                if (fuenteDeteccion != null && sonidoDeteccion != null)
                {
                    fuenteDeteccion.PlayOneShot(
                        sonidoDeteccion,
                        volumenDeteccion
                    );
                }

                if (debeTransformar)
                {
                    presentacionPrimeraDeteccion = StartCoroutine(SecuenciaTransformacion());
                }
                else if (agent != null)
                {
                    agent.isStopped = false;
                    agent.speed = velocidadActualPersecucion;
                }
            }

            timerPerdidaVista = 0f;
        }
        else if (estadoActual == EstadoIA.Persiguiendo)
        {
            timerPerdidaVista += Time.deltaTime;

            if (timerPerdidaVista >= tiempoParaPerderVista)
            {
                OlvidarJugador();
            }
        }
    }

    private IEnumerator SecuenciaTransformacion()
    {
        transformandose = true;
        velocidadActualPersecucion = velocidadPersecucion;
        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
            agent.velocity = Vector3.zero;
        }
        BloquearJugadorDurantePresentacion();
        try
        {
            if (zoomPrimeraDeteccion)
            {
                if (animator != null)
                    animator.speed = 0f;
                SpriteRenderer spriteHikari = animator != null
                    ? animator.GetComponentInChildren<SpriteRenderer>()
                    : GetComponentInChildren<SpriteRenderer>();
                Vector3 centro = spriteHikari != null ? spriteHikari.bounds.center : transform.position;
                centro += (Vector3)desplazamientoEnfoqueHikari;
                yield return zoomDeteccion.Enfocar(centro, tamanoCamaraHikari,
                    duracionAcercamientoHikari);
            }

            // The animation starts after the camera arrives, with its full original length.
            if (animator != null)
            {
                animator.speed = 1f;
                animator.SetBool("Transformacion", true);
            }
            yield return new WaitForSeconds(DuracionCompletaTransformacion());

            if (zoomDeteccion.Activo)
                yield return zoomDeteccion.Regresar(duracionRegresoDeHikari);
            else
                yield return ShakeCamara(duracionShake, intensidadShake);

            // Refresh held/released keys while physics is still locked for this frame.
            if (movimientoBloqueado != null)
                movimientoBloqueado.enabled = movimientoEstabaHabilitado;
            yield return null;
        }
        finally
        {
            zoomDeteccion.Cancelar();
            LiberarJugadorDePresentacion();
            if (animator != null)
                animator.speed = 1f;
            transformandose = false;
            presentacionPrimeraDeteccion = null;
        }

        timerPerdidaVista = 0f;
        if (JugadorEstaOculto(transformJugador))
        {
            OlvidarJugador();
            yield break;
        }
        if (agent != null && agent.isOnNavMesh && estadoActual == EstadoIA.Persiguiendo)
        {
            agent.isStopped = false;
            agent.speed = velocidadActualPersecucion;
        }
    }

    private float DuracionCompletaTransformacion()
    {
        float duracion = Mathf.Max(0f, duracionTransformacion);
        if (animator != null && animator.runtimeAnimatorController != null)
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
                if (string.Equals(clip.name, "Transformacion", System.StringComparison.OrdinalIgnoreCase))
                    duracion = Mathf.Max(duracion, clip.length);
        return duracion;
    }

    private void BloquearJugadorDurantePresentacion()
    {
        if (transformJugador == null)
            return;
        controlesBloqueados = true;
        movimientoBloqueado = scriptMovimientoJugador != null
            ? scriptMovimientoJugador : transformJugador.GetComponentInParent<movementpj>(true);
        if (movimientoBloqueado != null)
        {
            movimientoEstabaHabilitado = movimientoBloqueado.enabled;
            movimientoBloqueado.enabled = false;
        }
        interaccionBloqueada = transformJugador.GetComponentInParent<Playerinteract>(true);
        interaccionBloqueada?.EstablecerBloqueoPresentacionHikari(true);
        cuerpoBloqueado = transformJugador.GetComponentInParent<Rigidbody2D>(true);
        if (cuerpoBloqueado != null)
        {
            restriccionesPrevias = cuerpoBloqueado.constraints;
            cuerpoBloqueado.linearVelocity = Vector2.zero;
            cuerpoBloqueado.constraints |= RigidbodyConstraints2D.FreezePositionX
                | RigidbodyConstraints2D.FreezePositionY;
        }
        animacionJugadorBloqueada = transformJugador.GetComponentInChildren<Animator>(true);
        if (animacionJugadorBloqueada != null)
        {
            velocidadAnimacionJugadorPrevia = animacionJugadorBloqueada.speed;
            animacionJugadorBloqueada.speed = 0f;
        }
    }

    private void LiberarJugadorDePresentacion()
    {
        if (!controlesBloqueados)
            return;
        if (movimientoBloqueado != null)
            movimientoBloqueado.enabled = movimientoEstabaHabilitado;
        interaccionBloqueada?.EstablecerBloqueoPresentacionHikari(false);
        if (cuerpoBloqueado != null)
        {
            cuerpoBloqueado.linearVelocity = Vector2.zero;
            cuerpoBloqueado.constraints = restriccionesPrevias;
        }
        if (animacionJugadorBloqueada != null)
            animacionJugadorBloqueada.speed = velocidadAnimacionJugadorPrevia;
        controlesBloqueados = false;
    }

    private void ActualizarVelocidadDelJugador()
    {
        bool persiguiendo = estadoActual == EstadoIA.Persiguiendo && !transformandose;
        movementpj objetivo = persiguiendo && transformJugador != null
            ? transformJugador.GetComponentInParent<movementpj>(true) : null;
        if (movimientoInformado != null && movimientoInformado != objetivo)
            movimientoInformado.EstablecerPersecucion(this, false);
        movimientoInformado = objetivo;
        if (movimientoInformado != null)
            movimientoInformado.EstablecerPersecucion(this, true);
    }

    private void DetenerVelocidadDeHuida()
    {
        if (movimientoInformado != null)
            movimientoInformado.EstablecerPersecucion(this, false);
        movimientoInformado = null;
    }

    private void OnDisable()
    {
        if (filtroPersecucion != null)
            filtroPersecucion.weight = 0f;
        if (luzPersecucion != null)
            luzPersecucion.intensity = 0f;
        nivelLuzActual = 0f;
        DetenerVelocidadDeHuida();
        bool cancelandoPresentacion = transformandose;
        if (presentacionPrimeraDeteccion != null)
        {
            StopCoroutine(presentacionPrimeraDeteccion);
            presentacionPrimeraDeteccion = null;
        }
        zoomDeteccion.Cancelar();
        LiberarJugadorDePresentacion();
        if (cancelandoPresentacion && animator != null)
            animator.speed = 1f;
        if (cancelandoPresentacion && agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
            agent.isStopped = false;
        transformandose = false;
    }

    private IEnumerator ShakeCamara(float duracion, float magnitud)
    {
        if (camaraParaShake == null && Camera.main != null)
        {
            camaraParaShake = Camera.main.transform;
        }

        if (camaraParaShake == null)
        {
            yield break;
        }

        Vector3 posOriginal = camaraParaShake.localPosition;
        float elapsed = 0f;

        while (elapsed < duracion)
        {
            float offsetX = Random.Range(-1f, 1f) * magnitud;
            float offsetY = Random.Range(-1f, 1f) * magnitud;

            camaraParaShake.localPosition = posOriginal + new Vector3(offsetX, offsetY, 0f);

            elapsed += Time.deltaTime;
            yield return null;
        }

        camaraParaShake.localPosition = posOriginal;
    }

    private bool JugadorEstaOculto(Transform objetivo)
    {
        if (objetivo == null)
        {
            return false;
        }

        Playerinteract jugador = objetivo.GetComponentInParent<Playerinteract>();
        if (jugador == null)
        {
            return false;
        }

        return jugador.EstaDentroDelCuadro();
    }

    private void OlvidarJugador()
    {
        bool estabaPersiguiendo = false;
        if (estadoActual == EstadoIA.Persiguiendo)
        {
            estabaPersiguiendo = true;
        }

        estadoActual = EstadoIA.Patrullando;
        tiempoPersiguiendo = 0f;
        if (agent != null) agent.acceleration = aceleracionGiroInicial;
        DetenerVelocidadDeHuida();
        transformandose = false;
        velocidadActualPersecucion = velocidadPersecucion;

        LiberarJugadorDePresentacion();

        if (animator != null)
        {
            animator.speed = 1f;
        }

        timerPerdidaVista = 0f;
        timerZona = 0f;
        timerZonaActivo = false;

        if (agent != null)
        {
            agent.isStopped = false;
            agent.speed = velocidadPatrulla;
            agent.ResetPath();
        }

        if (estabaPersiguiendo)
        {
            mirandoAlrededor = true;
            timerGiro = 0f;
            duracionGiroActual = duracionMirarAlPerderVista;
            mirarPrimeroIzquierda = Random.value > 0.5f;
            return;
        }

        mirandoAlrededor = false;
        duracionGiroActual = duracionMirarCadaLado;
        PrepararNuevaZona(false, true);
    }

    private void PrepararNuevaZona(bool elegirPorCercania, bool puntoInicialAleatorio)
    {
        timerZona = 0f;
        timerZonaActivo = false;

        if (zonas.Count == 0)
        {
            return;
        }

        if (elegirPorCercania)
        {
            ElegirSiguienteZonaPorCercania();
        }
        else if (zonas.Count > 1)
        {
            int siguienteZona = Random.Range(0, zonas.Count - 1);
            if (siguienteZona >= zonaActualIndex)
            {
                siguienteZona++;
            }
            zonaActualIndex = siguienteZona;
        }

        Transform[] puntos = zonas[zonaActualIndex].puntosDeZona;
        if (puntoInicialAleatorio && puntos != null && puntos.Length > 0)
        {
            puntoActualIndex = Random.Range(0, puntos.Length);
        }
        else
        {
            puntoActualIndex = 0;
        }

        IrAlSiguientePunto();
    }

    void ActualizarPatrullaje()
    {
        if (zonas.Count == 0)
        {
            return;
        }

        ZonaPatrulla zonaActual = zonas[zonaActualIndex];
        if (zonaActual.puntosDeZona == null || zonaActual.puntosDeZona.Length == 0)
        {
            return;
        }

        if (timerZonaActivo)
        {
            timerZona += Time.deltaTime;
        }

        if (mirandoAlrededor)
        {
            timerGiro += Time.deltaTime;
            if (animator != null)
            {
                animator.speed = velocidadAnimacionAlGirar;

                float dirX = 0f;
                if (timerGiro < duracionGiroActual)
                {
                    if (mirarPrimeroIzquierda)
                    {
                        dirX = -1f;
                    }
                    else
                    {
                        dirX = 1f;
                    }
                }
                else
                {
                    if (mirarPrimeroIzquierda)
                    {
                        dirX = 1f;
                    }
                    else
                    {
                        dirX = -1f;
                    }
                }

                animator.SetFloat("VelocidadX", dirX);
                animator.SetFloat("VelocidadY", 0f);
            }

            if (timerGiro >= duracionGiroActual * 2f)
            {
                mirandoAlrededor = false;
                duracionGiroActual = duracionMirarCadaLado;
                if (animator != null)
                {
                    animator.speed = 1f;
                }

                if (timerZonaActivo && timerZona >= zonaActual.tiempoEnZona)
                {
                    PrepararNuevaZona(true, false);
                    return;
                }

                puntoActualIndex = (puntoActualIndex + 1) % zonaActual.puntosDeZona.Length;
                IrAlSiguientePunto();
            }
            return;
        }

        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.15f)
        {
            if (puntoActualIndex == 0)
            {
                timerZonaActivo = true;
            }

            mirandoAlrededor = true;
            timerGiro = 0f;
            duracionGiroActual = duracionMirarCadaLado;
            mirarPrimeroIzquierda = Random.value > 0.5f;
        }
    }

    private void ElegirSiguienteZonaPorCercania()
    {
        if (zonas.Count <= 1)
        {
            zonaActualIndex = 0;
            return;
        }

        if (transformJugador != null && Random.value <= probabilidadZonaCercana)
        {
            List<int> zonasCercanas = new List<int>();

            for (int i = 0; i < zonas.Count; i++)
            {
                if (i == zonaActualIndex)
                {
                    continue;
                }
                if (zonas[i].puntosDeZona == null || zonas[i].puntosDeZona.Length == 0)
                {
                    continue;
                }

                bool tienePuntoEnRango = false;
                for (int p = 0; p < zonas[i].puntosDeZona.Length; p++)
                {
                    if (zonas[i].puntosDeZona[p] == null)
                    {
                        continue;
                    }

                    float dist = Vector2.Distance(zonas[i].puntosDeZona[p].position, transformJugador.position);
                    if (dist >= distanciaMinimaCerca && dist <= distanciaMaximaCerca)
                    {
                        tienePuntoEnRango = true;
                        break;
                    }
                }

                if (tienePuntoEnRango)
                {
                    zonasCercanas.Add(i);
                }
            }

            if (zonasCercanas.Count > 0)
            {
                zonaActualIndex = zonasCercanas[Random.Range(0, zonasCercanas.Count)];
                return;
            }
        }

        int siguienteZona = Random.Range(0, zonas.Count - 1);
        if (siguienteZona >= zonaActualIndex)
        {
            siguienteZona++;
        }
        zonaActualIndex = siguienteZona;
    }

    void IrAlSiguientePunto()
    {
        if (zonas.Count == 0)
        {
            return;
        }

        ZonaPatrulla zonaActual = zonas[zonaActualIndex];
        if (zonaActual.puntosDeZona != null && zonaActual.puntosDeZona.Length > 0)
        {
            agent.SetDestination(zonaActual.puntosDeZona[puntoActualIndex].position);
        }
    }

    void ActualizarPersecucion()
    {
        if (transformandose)
        {
            return;
        }

        if (transformJugador != null && agent != null && !agent.isStopped)
        {
            float aceleracion = (limiteVelocidadPersecucion - velocidadPersecucion) / tiempoParaVelocidadMaxima;

            velocidadActualPersecucion = Mathf.MoveTowards(
                velocidadActualPersecucion,
                limiteVelocidadPersecucion,
                aceleracion * Time.deltaTime
            );

            agent.speed = velocidadActualPersecucion;
            agent.SetDestination(transformJugador.position);
            tiempoPersiguiendo += Time.deltaTime;
            agent.acceleration = Mathf.Lerp(aceleracionGiroInicial,
                Mathf.Max(aceleracionGiroInicial, aceleracionGiroMaxima),
                Mathf.Clamp01(tiempoPersiguiendo / Mathf.Max(0.1f, tiempoParaGiroMaximo)));
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radioDeteccion);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, distanciaMinimaCerca);
        Gizmos.DrawWireSphere(transform.position, distanciaMaximaCerca);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (Time.timeScale == 0f)
        {
            return;
        }

        if (other.CompareTag("Player"))
        {
            Playerinteract player = other.GetComponentInParent<Playerinteract>();

            if (player != null && player.EstaDentroDelCuadro())
            {
                return;
            }

            Transform jesus = player != null ? player.transform : other.transform;
            TransicionDerrotaHikari.Iniciar(jesus, transform, transicionDerrota);
        }
    }
}
