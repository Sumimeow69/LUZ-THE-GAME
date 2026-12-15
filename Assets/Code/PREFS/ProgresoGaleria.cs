using UnityEngine;

public class ProgresoGaleria : MonoBehaviour
{
    private const string PrefijoCuadro = "galeria.cuadro.";
    private const string PrefijoAjolotes = "galeria.ajolotes.";
    private const string ClaveFinal = "galeria.juegoTerminado";
    private const string PrefijoNivel = "progreso.completado.";
    private const string ClavePendientes = "galeria.pendientesRevisar";

    [System.Serializable]
    private class PendientesGaleria
    {
        public System.Collections.Generic.List<string> elementos = new();
    }

    public static event System.Action NovedadesCambiadas;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReiniciarEventos() => NovedadesCambiadas = null;

    private static PendientesGaleria LeerPendientes()
    {
        string json = PlayerPrefs.GetString(ClavePendientes, "");
        return string.IsNullOrEmpty(json) ? new PendientesGaleria()
            : JsonUtility.FromJson<PendientesGaleria>(json) ?? new PendientesGaleria();
    }

    public static bool HayNovedades => LeerPendientes().elementos.Count > 0;

    private static void AgregarPendiente(string id)
    {
        var pendientes = LeerPendientes();
        if (pendientes.elementos.Contains(id)) { PlayerPrefs.Save(); return; }
        pendientes.elementos.Add(id);
        GuardarPendientes(pendientes);
    }

    private static void QuitarPendiente(string id)
    {
        var pendientes = LeerPendientes();
        if (pendientes.elementos.Remove(id)) GuardarPendientes(pendientes);
    }

    private static void GuardarPendientes(PendientesGaleria pendientes)
    {
        PlayerPrefs.SetString(ClavePendientes, JsonUtility.ToJson(pendientes));
        PlayerPrefs.Save();
        NovedadesCambiadas?.Invoke();
    }

    public static void RevisarCuadro(string id) => QuitarPendiente("cuadro:" + id);
    public static void RevisarFinal() => QuitarPendiente("final");

    public static void RevisarGaleria()
    {
        if (HayNovedades) GuardarPendientes(new PendientesGaleria());
    }

    public static void RevisarAjolotes()
    {
        var pendientes = LeerPendientes();
        if (pendientes.elementos.RemoveAll(id => id.StartsWith("ajolotes:")) > 0)
            GuardarPendientes(pendientes);
    }

    public static void NotificarReinicio() => NovedadesCambiadas?.Invoke();

    public static void RegistrarNivelCompletado(string id)
    {
        if (System.Array.IndexOf(IdsNiveles, id) < 0) return;
        PlayerPrefs.SetInt(PrefijoNivel + id, 1);
        PlayerPrefs.Save();
    }

    private static bool NivelCompletado(string id, int objetivo)
    {
        // Compatibilidad con partidas guardadas antes de agregar las claves de victoria.
        return PlayerPrefs.GetInt(PrefijoNivel + id, 0) == 1 ||
            PlayerPrefs.GetInt(PrefijoAjolotes + id, 0) >= objetivo || JuegoTerminado;
    }

    public static bool NivelDisponible(int indiceEscena)
    {
        if (indiceEscena == 4) return NivelCompletado("atico", 4);
        if (indiceEscena == 8) return NivelCompletado("atico", 4) && NivelCompletado("casa", 6);
        return true;
    }

    private static readonly string[] IdsNiveles =
    {
        "atico",
        "casa",
        "cueva"
    };

    public static bool CuadroDesbloqueado(string id)
    {
        return PlayerPrefs.GetInt(PrefijoCuadro + id, 0) == 1;
    }


    public static void DesbloquearCuadro(string id)
    {
        if (CuadroDesbloqueado(id))
            return;

        PlayerPrefs.SetInt(PrefijoCuadro + id, 1);
        AgregarPendiente("cuadro:" + id);
    }

    public static void RegistrarDeposito(
        string idNivel,
        int totalDepositadoEnEstaPartida)
    {
        if (System.Array.IndexOf(IdsNiveles, idNivel) < 0)
            return;

        string clave = PrefijoAjolotes + idNivel;
        int anterior = PlayerPrefs.GetInt(clave, 0);
        int nuevo = Mathf.Max(0, totalDepositadoEnEstaPartida);

        if (nuevo <= anterior)
            return;

        PlayerPrefs.SetInt(clave, nuevo);
        AgregarPendiente("ajolotes:" + idNivel);
    }

    public static int TotalAjolotes
    {
        get
        {
            int total = 0;

            foreach (string id in IdsNiveles)
            {
                total += Mathf.Max(
                    0,
                    PlayerPrefs.GetInt(PrefijoAjolotes + id, 0)
                );
            }

            return total;
        }
    }

    public static bool JuegoTerminado =>
        PlayerPrefs.GetInt(ClaveFinal, 0) == 1;

    public static void RegistrarFinal()
    {
        if (JuegoTerminado)
            return;

        PlayerPrefs.SetInt(ClaveFinal, 1);
        AgregarPendiente("final");
    }
}
