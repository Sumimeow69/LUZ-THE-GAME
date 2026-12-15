using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;


[RequireComponent(typeof(BoxCollider2D))]
public class CudroGaleria : MonoBehaviour
{

    [Header("Desbloqueo")]
    [SerializeField] private string idCuadro;
    [SerializeField] private bool esCuadroCreditos;

    [Header("Aspecto en la sala")]
    [SerializeField] private GameObject arteEnPared;
    [SerializeField] private GameObject visualBloqueado;

    [Header("Flecha de cambio de version")]
    [SerializeField] private GameObject flechaSiguiente;

    private bool desbloqueado;
    private bool cristianaDesbloqueada;

    [Header("//////////////////////")]

    [Header("Objetos de este cuadro")]
    [SerializeField] private GameObject avisoE;
    [SerializeField] private GameObject canvasDetalle;
    [SerializeField] private GameObject versionSatanica;
    [SerializeField] private GameObject versionCristiana;

    private readonly HashSet<Collider2D> contactosJugador = new();

    private bool abierto;

    // Solo un cuadro a la vez
    private static CudroGaleria cuadroAbierto;

    // Evita que 'E' cierre uno y abra otro en 1 mismo frame
    private static int ultimoFrameE = -1;

    private void Awake()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;

        desbloqueado =
            esCuadroCreditos ||
            ProgresoGaleria.CuadroDesbloqueado(idCuadro);

        cristianaDesbloqueada =
            !esCuadroCreditos ||
            ProgresoGaleria.JuegoTerminado;

        canvasDetalle.SetActive(false);
        avisoE.SetActive(false);

        if (arteEnPared != null)
            arteEnPared.SetActive(desbloqueado);

        if (visualBloqueado != null)
            visualBloqueado.SetActive(!desbloqueado);

        MostrarVersion(false);
    }

    private void Update()
    {
        // Muestrear tambien al caminar: abrir el cuadro con un stick mantenido
        // no debe cambiar de version hasta soltarlo y volver a inclinarlo.
        int direccion = ControlesJuego.DireccionTeleport();
        if (abierto)
        {
            if (ControlesJuego.InteraccionPulsada || ControlesJuego.VolverPulsado)
            {
                ControlesJuego.ConsumirInteraccion();
                ControlesJuego.ConsumirVolver();
                ultimoFrameE = Time.frameCount;
                Cerrar();
                return;
            }

            bool derecha = ControlesJuego.PaginaDerecha || direccion == 3;
            bool izquierda = ControlesJuego.PaginaIzquierda || direccion == 1;

            if (derecha)
                MostrarVersion(true);
            else if (izquierda)
                MostrarVersion(false);

            return;
        }

        bool puedeAbrir =
            desbloqueado &&
            contactosJugador.Count > 0 &&
            cuadroAbierto == null &&
            BloqueoModalUI.PuedeAbrir;

        avisoE.SetActive(puedeAbrir);

        if (puedeAbrir &&
            ControlesJuego.InteraccionPulsada &&
            ultimoFrameE != Time.frameCount)
        {
            ultimoFrameE = Time.frameCount;
            ControlesJuego.ConsumirInteraccion();
            Abrir();
        }
    }

    private void Abrir()
    {
        if (abierto || cuadroAbierto != null || !BloqueoModalUI.IntentarAbrir(this))
            return;

        abierto = true;
        cuadroAbierto = this;

        // Cada apertura comienza en satanica
        MostrarVersion(false);

        avisoE.SetActive(false);
        canvasDetalle.SetActive(true);
        if (!esCuadroCreditos) ProgresoGaleria.RevisarCuadro(idCuadro);
    }

    private void MostrarVersion(bool cristiana)
    {
        bool mostrarCristiana =
            cristiana && cristianaDesbloqueada;

        versionSatanica.SetActive(!mostrarCristiana);
        versionCristiana.SetActive(mostrarCristiana);
        if (abierto && esCuadroCreditos && mostrarCristiana)
            ProgresoGaleria.RevisarFinal();

        if (flechaSiguiente != null)
            flechaSiguiente.SetActive(cristianaDesbloqueada);
    }

    private void Cerrar()
    {
        if (!abierto)
            return;

        abierto = false;
        if (canvasDetalle != null)
            canvasDetalle.SetActive(false);

        BloqueoModalUI.Liberar(this);

        if (cuadroAbierto == this)
            cuadroAbierto = null;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<movementpj>() != null)
            contactosJugador.Add(other);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        contactosJugador.Remove(other);
    }

    private void OnDisable()
    {
        Cerrar();

        contactosJugador.Clear();

        if (avisoE != null)
            avisoE.SetActive(false);
    }
}
