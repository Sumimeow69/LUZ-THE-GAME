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

public enum ActivacionTextoTutorial
{
    EntrarEnZona,
    DentroDeCuadro
}

public class TextosCase : MonoBehaviour
{
    [Header("Elige qué mensaje activa este trigger")]
    [SerializeField] private PasoTutorial paso;

    [Header("Orden secuencial")]
    [SerializeField] private GameObject siguienteZona;

    [Header("Como se activa el mensaje")]
    [SerializeField] private ActivacionTextoTutorial activacion;
    [Tooltip("Arrastra aqui el objeto que tiene cuadroscript. Si queda vacio, comprueba el cuadro situado dentro de esta zona.")]
    [SerializeField] private cuadroscript cuadroRequerido;

    private Playerinteract jugador;
    private Collider2D zona;
    private bool activado;

    private void OnEnable()
    {
        zona = GetComponent<Collider2D>();
        jugador = FindFirstObjectByType<Playerinteract>();
    }

    private void Update()
    {
        if (activacion != ActivacionTextoTutorial.DentroDeCuadro || activado) return;
        if (jugador == null) jugador = FindFirstObjectByType<Playerinteract>();
        if (jugador == null || !jugador.DentroDeCuadro) return;

        cuadroscript actual = jugador.CuadroActual;
        bool coincide = cuadroRequerido != null
            ? actual == cuadroRequerido
            : zona != null && zona.OverlapPoint(actual.transform.position);
        if (coincide) ActivarMensaje();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (activacion != ActivacionTextoTutorial.EntrarEnZona || !other.CompareTag("Player")) return;
        ActivarMensaje();
    }

    private void ActivarMensaje()
    {
        if (activado) return;
        activado = true;
        TutorialTexto.Instancia?.Mostrar(ObtenerTexto(paso));
        if (siguienteZona != null) siguienteZona.SetActive(true);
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