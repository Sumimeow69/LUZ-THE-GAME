using UnityEngine;

public enum PasoTutorial
{
    M01_FindAxolotls,
    M02_FindAnotherWay,
    M03_UsePaintingE,
    M04_ChangePaintingsWASD,
    M05_ExitPaintingE,
    M06_GotFirstAxolotl,
    M07_OneMoreToGo,
    M08_GetThemToSafety,
    M09_TravelPaintingsAgain,
    M10_AxolotlsCantFollow,
    M11_GatherThemAgain,
    M12_ClearTheWay,
    M13_StoreThemE
}

public class TextosCase : MonoBehaviour
{
    [Header("Elige qué mensaje activa este trigger")]
    [SerializeField] private PasoTutorial paso;

    [Header("Orden secuencial")]
    [SerializeField] private GameObject siguienteZona;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        TutorialTexto.Instancia?.Mostrar(ObtenerTexto(paso));

        if (siguienteZona != null)
        {
            siguienteZona.SetActive(true);
        }

        gameObject.SetActive(false);
    }

    public static string ObtenerTexto(PasoTutorial pasoActual)
    {
        switch (pasoActual)
        {
            case PasoTutorial.M01_FindAxolotls:
                return "Find the axolotls!";
            case PasoTutorial.M02_FindAnotherWay:
                return "You'll need to find another way";
            case PasoTutorial.M03_UsePaintingE:
                return "Use the paintings to travel, enter with \"E\"";
            case PasoTutorial.M04_ChangePaintingsWASD:
                return "Change paintings with \"WASD\"";
            case PasoTutorial.M05_ExitPaintingE:
                return "Great! now go for it! exit with \"E\"";
            case PasoTutorial.M06_GotFirstAxolotl:
                return "You got the first one! Save them all!";
            case PasoTutorial.M07_OneMoreToGo:
                return "One more to go...";
            case PasoTutorial.M08_GetThemToSafety:
                return "Excellent! now get them to safety";
            case PasoTutorial.M09_TravelPaintingsAgain:
                return "Seems like you will need to travel thorugh paintings again";
            case PasoTutorial.M10_AxolotlsCantFollow:
                return "Oh no! The Axolotls can't follow you here!";
            case PasoTutorial.M11_GatherThemAgain:
                return "Gather them again!";
            case PasoTutorial.M12_ClearTheWay:
                return "Let's clear the way... Now you can go!";
            case PasoTutorial.M13_StoreThemE:
                return "They will be safe here, store them with \"E\"";
            default:
                return string.Empty;
        }
    }
}