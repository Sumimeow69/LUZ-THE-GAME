using System.Collections;
using UnityEngine;
using Unity.Cinemachine;

// Presentation-only override. The live Cinemachine camera keeps its own lens and state.
public sealed class ZoomDeteccionHikari
{
    private readonly System.Func<float> pasoTiempo;
    public ZoomDeteccionHikari(System.Func<float> pasoTiempo = null)
    {
        this.pasoTiempo = pasoTiempo ?? (() => Time.deltaTime);
    }

    private Camera salida;
    private CinemachineBrain cerebro;
    private Vector3 posicionInicial;
    private Quaternion rotacionInicial;
    private float tamanoInicial;
    private Vector3 enfoque;
    private float tamanoEnfoque;
    private float mezcla;
    private bool regresando;
    public bool Activo { get; private set; }

    public IEnumerator Enfocar(Vector3 centro, float tamano, float duracion, Camera camara = null)
    {
        Cancelar();
        salida = camara != null ? camara : Camera.main;
        if (salida == null || !salida.orthographic || !salida.TryGetComponent(out cerebro))
            yield break;

        posicionInicial = salida.transform.position;
        rotacionInicial = salida.transform.rotation;
        tamanoInicial = salida.orthographicSize;
        enfoque = new Vector3(centro.x, centro.y, posicionInicial.z);
        tamanoEnfoque = Mathf.Max(0.01f, tamano);
        mezcla = 0f;
        regresando = false;
        Activo = true;
        CinemachineCore.CameraUpdatedEvent.AddListener(Aplicar);
        yield return Mezclar(duracion);
    }

    public IEnumerator Regresar(float duracion)
    {
        if (!Activo)
            yield break;
        regresando = true;
        mezcla = 0f;
        yield return Mezclar(duracion);
        Cancelar();
    }

    private IEnumerator Mezclar(float duracion)
    {
        float tiempo = 0f;
        while (Activo && salida != null && tiempo < duracion)
        {
            tiempo += Mathf.Max(0f, pasoTiempo());
            mezcla = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tiempo / duracion));
            Aplicar(cerebro);
            yield return null;
        }
        if (Activo)
        {
            mezcla = 1f;
            Aplicar(cerebro);
        }
    }

    private void Aplicar(CinemachineBrain actualizado)
    {
        if (!Activo || salida == null || cerebro == null || actualizado != cerebro)
            return;
        Vector3 posicion;
        Quaternion rotacion;
        float tamano;
        if (regresando)
        {
            // Return to the current brain state, including its damping or confiner.
            posicion = Vector3.Lerp(enfoque, cerebro.State.GetFinalPosition(), mezcla);
            rotacion = Quaternion.Slerp(rotacionInicial, cerebro.State.GetFinalOrientation(), mezcla);
            tamano = Mathf.Lerp(tamanoEnfoque, cerebro.State.Lens.OrthographicSize, mezcla);
        }
        else
        {
            posicion = Vector3.Lerp(posicionInicial, enfoque, mezcla);
            rotacion = rotacionInicial;
            tamano = Mathf.Lerp(tamanoInicial, tamanoEnfoque, mezcla);
        }
        salida.transform.SetPositionAndRotation(posicion, rotacion);
        salida.orthographicSize = Mathf.Max(0.01f, tamano);
    }

    public void Cancelar()
    {
        CinemachineCore.CameraUpdatedEvent.RemoveListener(Aplicar);
        if (Activo && salida != null)
        {
            salida.transform.SetPositionAndRotation(
                cerebro != null ? cerebro.State.GetFinalPosition() : posicionInicial,
                cerebro != null ? cerebro.State.GetFinalOrientation() : rotacionInicial);
            salida.orthographicSize = Mathf.Max(0.01f,
                cerebro != null ? cerebro.State.Lens.OrthographicSize : tamanoInicial);
        }
        Activo = false;
    }
}
