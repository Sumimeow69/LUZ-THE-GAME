using UnityEngine;
using UnityEngine.InputSystem;

public class PausaScript : MonoBehaviour
{
    [SerializeField] private GameObject panelPausa;
    [SerializeField] private UnityEngine.UI.Image visualBotonPausa;

    private bool enPausa;
    private UnityEngine.UI.Button botonPausa;
    private float alfaBotonInicial = 1f;
    private bool raycastInicial;
    private bool interactuableInicial;

    private void Awake()
    {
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

        if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
        {
            if (enPausa)
                Reanudar();
            else
                Pausar();
        }
        ActualizarBotonPausa();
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
        panelPausa.SetActive(true);
        ActualizarBotonPausa();
    }

    public void Reanudar()
    {
        if (!enPausa)
            return;
        enPausa = false;
        if (panelPausa != null)
            panelPausa.SetActive(false);
        BloqueoModalUI.Liberar(this);
        ActualizarBotonPausa();
    }

    private void OnDisable() => Reanudar();
}
