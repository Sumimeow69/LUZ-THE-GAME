using UnityEngine;
using UnityEngine.Rendering.Universal;

// Mantiene la luz del recorrido separada del personaje mientras esta en un cuadro.
internal sealed class LuzCuadros
{
    private readonly Light2D luzJesus;
    private readonly float alfaHabitual;
    private readonly float duracionCambio;
    private Light2D luzCamara;
    private bool replicaPropia;
    private bool dentroDelCuadro;
    private bool cambiando;
    private float tiempoCambio;
    private float alfaJesusInicial;
    private float alfaCamaraInicial;

    public LuzCuadros(Light2D luzJesus, Light2D luzCamara, float duracionCambio)
    {
        this.luzJesus = luzJesus;
        this.luzCamara = luzCamara != luzJesus ? luzCamara : null;
        this.duracionCambio = Mathf.Max(0f, duracionCambio);
        alfaHabitual = luzJesus != null ? luzJesus.color.a : 1f;

        PonerAlpha(this.luzCamara, 0f);
    }

    public void Entrar(Camera camara)
    {
        if (dentroDelCuadro || luzJesus == null || camara == null)
            return;

        if (luzCamara == null)
        {
            // Copiar la luz conserva sus sorting layers y opciones volumetricas.
            luzCamara = Object.Instantiate(luzJesus, camara.transform, true);
            luzCamara.name = "Luz cuadros (camara)";
            replicaPropia = true;
            PonerAlpha(luzCamara, 0f);
        }
        else
        {
            luzCamara.transform.SetParent(camara.transform, true);
        }

        ConfigurarLuzCuadros();

        // Comenzar exactamente sobre la luz original, conservando su Z del mundo.
        // A partir de aqui, el parentesco acompana el movimiento final de Cinemachine.
        // Si se vuelve a entrar durante el fade de salida, no desplazar una luz visible.
        if (luzCamara.color.a <= 0.0001f)
        {
            luzCamara.transform.SetPositionAndRotation(
                luzJesus.transform.position,
                luzJesus.transform.rotation
            );
        }

        ComenzarCambio(true);
    }

    private void ConfigurarLuzCuadros()
    {
        // Valores de la luz de cuadros elegidos en el Inspector.
        // Conservar el alpha actual permite continuar los fades de entrada y salida.
        luzCamara.lightType = Light2D.LightType.Point;
        luzCamara.color = new Color(1f, 1f, 1f, luzCamara.color.a);
        luzCamara.intensity = 0.87f;
        luzCamara.pointLightInnerRadius = 0f;
        luzCamara.pointLightOuterRadius = 41.5f;
        luzCamara.pointLightInnerAngle = 360f;
        luzCamara.pointLightOuterAngle = 360f;
        luzCamara.falloffIntensity = 1f;
        luzCamara.blendStyleIndex = 0;
        luzCamara.lightOrder = 0;
        luzCamara.overlapOperation = Light2D.OverlapOperation.Additive;
        luzCamara.shadowsEnabled = true;
        luzCamara.shadowIntensity = 0.75f;
        luzCamara.shadowSoftness = 0.3f;
        luzCamara.shadowSoftnessFalloffIntensity = 0.5f;
    }

    public void Salir()
    {
        if (dentroDelCuadro)
            ComenzarCambio(false);
    }

    private void ComenzarCambio(bool dentro)
    {
        dentroDelCuadro = dentro;
        alfaJesusInicial = luzJesus != null ? luzJesus.color.a : 0f;
        alfaCamaraInicial = luzCamara != null ? luzCamara.color.a : 0f;
        tiempoCambio = 0f;
        cambiando = true;

        if (duracionCambio == 0f)
            Actualizar(0f);
    }

    public void Actualizar(float deltaTime)
    {
        if (luzJesus == null)
            return;

        // Si desaparece la camara, conservar la iluminacion normal del personaje.
        if (luzCamara == null)
        {
            if (dentroDelCuadro || cambiando)
                Restaurar();
            return;
        }

        if (!cambiando)
            return;

        tiempoCambio += deltaTime;
        float avance = duracionCambio > 0f
            ? Mathf.Clamp01(tiempoCambio / duracionCambio)
            : 1f;
        float suavizado = Mathf.SmoothStep(0f, 1f, avance);

        PonerAlpha(luzJesus, Mathf.Lerp(
            alfaJesusInicial, dentroDelCuadro ? 0f : alfaHabitual, suavizado));
        PonerAlpha(luzCamara, Mathf.Lerp(
            alfaCamaraInicial, dentroDelCuadro ? alfaHabitual : 0f, suavizado));

        if (avance >= 1f)
            cambiando = false;
    }

    public void Restaurar()
    {
        cambiando = false;
        dentroDelCuadro = false;
        PonerAlpha(luzJesus, alfaHabitual);
        PonerAlpha(luzCamara, 0f);
    }

    public void Liberar()
    {
        Restaurar();

        if (replicaPropia && luzCamara != null)
            Object.Destroy(luzCamara.gameObject);

        luzCamara = null;
    }

    private static void PonerAlpha(Light2D luz, float alpha)
    {
        if (luz == null)
            return;

        Color color = luz.color;
        color.a = alpha;
        luz.color = color;
    }
}
