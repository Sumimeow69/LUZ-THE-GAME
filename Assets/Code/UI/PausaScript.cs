using UnityEngine;
using UnityEngine.InputSystem;

public class PausaScript : MonoBehaviour
{
    [SerializeField] private GameObject panelPausa;
    [SerializeField] private UnityEngine.UI.Image visualBotonPausa;
    [SerializeField, Range(0f, 1f)] private float opacidadFondoPausa = 0.65f;
    private UnityEngine.UI.Image fondoPausa;

    private bool enPausa;
    public bool EnPausa => enPausa;
    public GameObject PanelPausa => panelPausa;
    private UnityEngine.UI.Button botonPausa;
    private float alfaBotonInicial = 1f;
    private bool raycastInicial;
    private bool interactuableInicial;

    private void Awake()
    {
        ConfigurarPanelPausa();
        if (panelPausa != null && panelPausa.GetComponent<NavegacionMenu>() == null)
            panelPausa.AddComponent<NavegacionMenu>();
        if (visualBotonPausa == null)
            return;
        alfaBotonInicial = visualBotonPausa.color.a;
        raycastInicial = visualBotonPausa.raycastTarget;
        botonPausa = visualBotonPausa.GetComponent<UnityEngine.UI.Button>();
        if (botonPausa != null)
            interactuableInicial = botonPausa.interactable;
    }

    private void Start()
    {
        if (panelPausa != null)
            panelPausa.SetActive(false);
        ActualizarBotonPausa();
    }

    private void Update()
    {
        // A legacy external close must release only this menu's own lock.
        if (enPausa && (panelPausa == null || !panelPausa.activeSelf))
            Reanudar();

        if (ControlesJuego.PausaPulsada)
        {
            if (enPausa)
                Reanudar();
            else
                Pausar();
        }
        else if (enPausa && ControlesJuego.VolverPulsado)
        {
            ControlesJuego.ConsumirVolver();
            Reanudar();
        }
        ActualizarBotonPausa();
        if (fondoPausa != null && enPausa)
            fondoPausa.color = new Color(0f, 0f, 0f, opacidadFondoPausa);
    }

    private void ActualizarBotonPausa()
    {
        if (visualBotonPausa == null)
            return;
        bool disponible = !enPausa && BloqueoModalUI.PuedeAbrir;
        Color color = visualBotonPausa.color;
        color.a = disponible ? alfaBotonInicial : 0f;
        visualBotonPausa.color = color;
        visualBotonPausa.raycastTarget = disponible && raycastInicial;
        if (botonPausa != null)
            botonPausa.interactable = disponible && interactuableInicial;
    }

    // Both the UI button and Tab must enter through this method.
    public void Pausar()
    {
        if (enPausa || panelPausa == null || !BloqueoModalUI.IntentarAbrir(this))
            return;
        enPausa = true;
        if (fondoPausa != null) fondoPausa.gameObject.SetActive(true);
        panelPausa.SetActive(true);
        ActualizarBotonPausa();
    }

    public void Reanudar()
    {
        if (!enPausa)
            return;
        enPausa = false;
        if (fondoPausa != null) fondoPausa.gameObject.SetActive(false);
        if (panelPausa != null)
            panelPausa.SetActive(false);
        BloqueoModalUI.Liberar(this);
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        ActualizarBotonPausa();
    }

    private void OnDisable() => Reanudar();

    private void ConfigurarPanelPausa()
    {
        if (panelPausa == null) return;
        foreach (var imagen in panelPausa.GetComponentsInChildren<UnityEngine.UI.Image>(true))
        {
            if (imagen.name != "Image" || imagen.GetComponent<UnityEngine.UI.Button>() != null) continue;
            fondoPausa = imagen;
            RectTransform rect = imagen.rectTransform;
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null) rect.SetParent(canvas.rootCanvas.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
            imagen.color = new Color(0f, 0f, 0f, opacidadFondoPausa);
            imagen.raycastTarget = true;
            rect.SetAsFirstSibling();
            imagen.gameObject.SetActive(false);
        }
        foreach (var boton in panelPausa.GetComponentsInChildren<UnityEngine.UI.Button>(true))
        {
            if (boton.name == "Tutorial") { boton.gameObject.SetActive(false); continue; }
            if (boton.name == "Main Menu")
            {
                boton.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
                boton.onClick.AddListener(IrAlMenuPrincipal);
            }
            else if (boton.name == "Selector de niveles")
            {
                boton.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
                boton.onClick.AddListener(IrAlSelector);
            }
        }
    }

    public void IrAlMenuPrincipal() => SalirAPantalla(0);
    public void IrAlSelector() => SalirAPantalla(2);

    private void SalirAPantalla(int indice)
    {
        Reanudar();
        UnityEngine.SceneManagement.SceneManager.LoadScene(indice);
    }
}
