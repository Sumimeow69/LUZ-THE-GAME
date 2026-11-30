using UnityEngine;

public class ProgresoGaleria : MonoBehaviour
{
    private const string PrefijoCuadro = "galeria.cuadro.";
    private const string PrefijoAjolotes = "galeria.ajolotes.";
    private const string ClaveFinal = "galeria.juegoTerminado";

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
        PlayerPrefs.Save();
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
        PlayerPrefs.Save();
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
        PlayerPrefs.Save();
    }
}
