using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

// Cambia solo el encuadre final durante el TP, sin retocar las lentes de los cuadros.
internal sealed class ZoomCuadros
{
    private readonly Transform jugador;
    private readonly float duracionAbrir;
    private readonly float duracionCerrar;
    private CinemachineCamera camaraJesus;
    private CinemachineBrain cerebro;
    private Camera camara;
    private float tamanoMostrado;
    private float tamanoAnterior;

    public bool Activo { get; private set; }

    public ZoomCuadros(Transform jugador, CinemachineCamera camaraJesus,
        float duracionAbrir, float duracionCerrar)
    {
        this.jugador = jugador;
        this.camaraJesus = camaraJesus;
        this.duracionAbrir = Mathf.Max(0f, duracionAbrir);
        this.duracionCerrar = Mathf.Max(0f, duracionCerrar);
    }

    public IEnumerator Abrir()
    {
        Cancelar();
        camara = Camera.main;

        if (camara == null || !camara.orthographic ||
            !camara.TryGetComponent(out cerebro))
            yield break;

        if (camaraJesus == null)
        {
            foreach (CinemachineCamera candidata in
                Object.FindObjectsByType<CinemachineCamera>(FindObjectsSortMode.None))
            {
                Transform seguimiento = candidata.Follow;
                if (seguimiento != null &&
                    (seguimiento == jugador || seguimiento.IsChildOf(jugador)))
                {
                    camaraJesus = candidata;
                    break;
                }
            }
        }

        if (camaraJesus == null)
            yield break;

        tamanoAnterior = camara.orthographicSize;
        tamanoMostrado = tamanoAnterior;
        Activo = true;
        CinemachineCore.CameraUpdatedEvent.AddListener(AplicarDespuesDeCinemachine);

        yield return CambiarTamano(camaraJesus.Lens.OrthographicSize, duracionAbrir);
    }

    public IEnumerator Llegar()
    {
        if (!Activo)
            yield break;

        // Dejar que el Brain detecte la camara de destino activada en este fotograma.
        yield return null;

        float espera = 0f;
        while (Activo && cerebro != null && cerebro.IsBlending && espera < 5f)
        {
            espera += Time.deltaTime;
            yield return null;
        }

        if (Activo && cerebro != null)
        {
            // State mantiene el zoom original del destino aunque la salida este ampliada.
            yield return CambiarTamano(cerebro.State.Lens.OrthographicSize, duracionCerrar);
        }

        Cancelar();
    }

    private IEnumerator CambiarTamano(float destino, float duracion)
    {
        float origen = tamanoMostrado;
        float tiempo = 0f;

        while (Activo && camara != null && tiempo < duracion)
        {
            tiempo += Time.deltaTime;
            float avance = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tiempo / duracion));
            tamanoMostrado = Mathf.Lerp(origen, destino, avance);
            AplicarDespuesDeCinemachine(cerebro);
            yield return null;
        }

        if (Activo)
        {
            tamanoMostrado = destino;
            AplicarDespuesDeCinemachine(cerebro);
        }
    }

    private void AplicarDespuesDeCinemachine(CinemachineBrain actualizado)
    {
        if (Activo && actualizado == cerebro && camara != null)
            camara.orthographicSize = Mathf.Max(0.01f, tamanoMostrado);
    }

    public void Cancelar()
    {
        CinemachineCore.CameraUpdatedEvent.RemoveListener(AplicarDespuesDeCinemachine);

        if (Activo && camara != null)
        {
            camara.orthographicSize = cerebro != null
                ? cerebro.State.Lens.OrthographicSize
                : tamanoAnterior;
        }

        Activo = false;
    }
}
