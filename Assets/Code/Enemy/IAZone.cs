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

    private bool transformandose = false;
    private bool transformacionPermanente = false;

    [Header("Velocidades")]
    public float velocidadPatrulla = 5f;
    public float velocidadPersecucion = 5.5f;
    [SerializeField] private float limiteVelocidadPersecucion = 7f;
    [SerializeField] private float tiempoParaVelocidadMaxima = 10f;
    private float velocidadActualPersecucion;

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

    [Header("Ref Visual Cue")]
    [SerializeField] private visualcuecercania indicador;

    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        velocidadActualPersecucion = velocidadPersecucion;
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

    private void ActualizarLuzPersecucion()
    {
        if (luzPersecucion == null)
        {
            return;
        }

        float objetivo = 0f;
        if (estadoActual == EstadoIA.Persiguiendo)
        {
            objetivo = opacidadMaxima;
        }

        Color color = luzPersecucion.color;
        color.a = Mathf.MoveTowards(
            color.a,
            objetivo,
            velocidadOpacidad * Time.deltaTime
        );

        luzPersecucion.color = color;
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

        if (indicador != null)
        {
            bool estaPersiguiendo = false;
            if (estadoActual == EstadoIA.Persiguiendo)
            {
                estaPersiguiendo = true;
            }
            indicador.SetEnPersecucion(estaPersiguiendo);
        }

        ActualizarLuzPersecucion();

        if (filtroPersecucion != null)
        {
            float objetivo = 0f;
            if (estadoActual == EstadoIA.Persiguiendo)
            {
                objetivo = 1f;
            }

            filtroPersecucion.weight = Mathf.MoveTowards(
                filtroPersecucion.weight,
                objetivo,
                Time.deltaTime / duracionFade
            );
        }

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
                    if (debeTransformar)
                    {
                        animator.SetBool("Transformacion", true);
                    }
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
                    StartCoroutine(SecuenciaTransformacion());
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

        if (agent != null)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }

        if (scriptMovimientoJugador != null)
        {
            scriptMovimientoJugador.enabled = false;
        }

        yield return new WaitForSeconds(duracionTransformacion);

        yield return StartCoroutine(ShakeCamara(duracionShake, intensidadShake));

        if (scriptMovimientoJugador != null)
        {
            scriptMovimientoJugador.enabled = true;
        }

        transformandose = false;

        if (JugadorEstaOculto(transformJugador))
        {
            OlvidarJugador();
            yield break;
        }

        if (agent != null && estadoActual == EstadoIA.Persiguiendo)
        {
            agent.isStopped = false;
            agent.speed = velocidadActualPersecucion;
        }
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
        transformandose = false;
        velocidadActualPersecucion = velocidadPersecucion;

        if (scriptMovimientoJugador != null)
        {
            scriptMovimientoJugador.enabled = true;
        }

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
            Playerinteract player = other.gameObject.GetComponent<Playerinteract>();

            if (player != null && player.EstaDentroDelCuadro())
            {
                return;
            }

            //GUARDAR INDEX PARA BOTON REPLAY
            scenemanagerboton.nivelParaReplay = SceneManager.GetActiveScene().buildIndex;

            SceneManager.LoadScene(5);
        }
    }
}