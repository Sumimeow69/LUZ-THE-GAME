using UnityEngine;

public enum PasoTutorial
{
    N1_FindAxolotls,
    N2_FindAnotherWay,
    N3_UsePaintingE,
    N4_ChangePaintingsWASD,
    N5_ExitPaintingE,
    N6_CollectTheAxolotls,
    N7_OneMoreToGo,
    N8_GetThemToSafety,
    N9_TravelPaintingsAgain,
    N10_AxolotlsCantFollow,
    N11_GatherThemAgain,
    N12_ClearTheWay,
    N13_StoreThemE
}

public enum ActivacionTextoTutorial
{
    EntrarEnZona,
    DentroDeCuadro
}

public class TextosCase : MonoBehaviour
{
    [Header("Elige qué mensaje activa este trigger")]
    [SerializeField] private bool mostrarTextoPropio = true;
    [SerializeField] private PasoTutorial paso;

    [Header("Orden secuencial")]
    [Tooltip("Opcional: si este trigger pertenece a un grupo (ej. 3 triggers), arrastra aquí el GrupoTriggersTutorial.")]
    [SerializeField] private GrupoTriggersTutorial grupoPadre;
    [Tooltip("Solo se usa si Grupo Padre está vacío. Si está en un grupo, pon Siguiente Zona en el GrupoTriggersTutorial.")]
    [SerializeField] private GameObject siguienteZona;
    [Tooltip("Opcional: desvanece y apaga una lista de objetos al activarse este trigger.")]
    [SerializeField] private Desvaneceritems desvanecerObjetos;
    [Tooltip("Opcional: CircleCollider2D especifico que se desactivara cuando se active este mensaje.")]
    [SerializeField] private CircleCollider2D circleColliderADesactivar;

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

        if (mostrarTextoPropio)
        {
            TutorialTexto.Instancia?.Mostrar(ObtenerTexto(paso));
        }

        if (circleColliderADesactivar != null) circleColliderADesactivar.enabled = false;

        if (desvanecerObjetos != null)
        {
            desvanecerObjetos.IniciarDesvanecimiento();
        }

        if (grupoPadre != null)
        {
            grupoPadre.RegistrarTriggerCompletado();
        }
        else if (siguienteZona != null)
        {
            siguienteZona.SetActive(true);
        }

        gameObject.SetActive(false);
    }

    public static string ObtenerTexto(PasoTutorial pasoActual)
    {
        switch (pasoActual)
        {
            case PasoTutorial.N1_FindAxolotls:
                return "Find the axolotls!";
            case PasoTutorial.N2_FindAnotherWay:
                return "You'll need to find another way";
            case PasoTutorial.N3_UsePaintingE:
                return "Use the paintings to travel, enter with \"E\"";
            case PasoTutorial.N4_ChangePaintingsWASD:
                return "Change paintings with \"WASD\"";
            case PasoTutorial.N5_ExitPaintingE:
                return "Great! now go for it! exit with \"E\"";
            case PasoTutorial.N6_CollectTheAxolotls:
                return "Collect the Axolotls";
            case PasoTutorial.N7_OneMoreToGo:
                return "One more to go...";
            case PasoTutorial.N8_GetThemToSafety:
                return "Excellent! now get them to safety";
            case PasoTutorial.N9_TravelPaintingsAgain:
                return "Seems like you will need to travel through paintings again";
            case PasoTutorial.N10_AxolotlsCantFollow:
                return "Oh no! The Axolotls can't follow you here!";
            case PasoTutorial.N11_GatherThemAgain:
                return "Gather them again!";
            case PasoTutorial.N12_ClearTheWay:
                return "Let's clear the way";
            case PasoTutorial.N13_StoreThemE:
                return "They will be safe here, store them with \"E\"";
            default:
                return string.Empty;
        }
    }
}