using UnityEngine;

// The pause menu and gallery details are exclusive. Only the panel which
// acquired the pause can restore time; closing it cannot unlock another panel.
public static class BloqueoModalUI
{
    private static Object propietario;
    private static float escalaAnterior = 1f;
    private static int ultimoFrameCambio = -1;

    public static bool PuedeAbrir => propietario == null && Time.timeScale > 0f
        && ultimoFrameCambio != Time.frameCount;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        propietario = null;
        escalaAnterior = 1f;
        ultimoFrameCambio = -1;
    }

    public static bool IntentarAbrir(Object solicitante)
    {
        if (solicitante == null || !PuedeAbrir)
            return false;
        propietario = solicitante;
        escalaAnterior = Time.timeScale;
        ultimoFrameCambio = Time.frameCount;
        Time.timeScale = 0f;
        return true;
    }

    public static void Liberar(Object solicitante)
    {
        if (propietario == null || propietario != solicitante)
            return;
        propietario = null;
        ultimoFrameCambio = Time.frameCount;
        Time.timeScale = escalaAnterior;
    }
}
