using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// El InputSystemUIInputModule conserva Submit/Navigate/Cancel y sus bindings existentes.
// Este componente recupera el foco y hace funcionar Volver en las pantallas del juego.
public class MandoMenus : MonoBehaviour
{
    private EventSystem eventos;
    private movementpj jugador;
    private PausaScript pausa;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        SceneManager.sceneLoaded -= Instalar;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Iniciar()
    {
        SceneManager.sceneLoaded -= Instalar;
        SceneManager.sceneLoaded += Instalar;
        Instalar(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void Instalar(Scene escena, LoadSceneMode modo)
    {
        ControlesJuego.ConsumirInteraccion();
        ControlesJuego.ConsumirVolver();
        foreach (EventSystem sistema in Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None))
            if (sistema.GetComponent<MandoMenus>() == null) sistema.gameObject.AddComponent<MandoMenus>();
    }

    private void Awake()
    {
        eventos = GetComponent<EventSystem>();
        jugador = FindFirstObjectByType<movementpj>();
        pausa = FindFirstObjectByType<PausaScript>();
        eventos.sendNavigationEvents = true;
        // Las escenas del proyecto ya tienen este modulo. Completar solo si falta.
        if (GetComponent<BaseInputModule>() == null)
            gameObject.AddComponent<InputSystemUIInputModule>();
    }

    private void LateUpdate()
    {
        if (Gamepad.current == null || eventos == null || EventSystem.current != eventos) return;
        int escena = SceneManager.GetActiveScene().buildIndex;
        var tutorial = FindFirstObjectByType<TutorialSprites>();

        if (tutorial == null && jugador != null && (pausa == null || !pausa.EnPausa))
        {
            // A interactua con el mundo, no con un boton de UI que quedo seleccionado.
            if (Time.timeScale > 0f) eventos.SetSelectedGameObject(null);
            if (escena == 1 && BloqueoModalUI.PuedeAbrir && ControlesJuego.VolverPulsado)
                VolverAEscena(0);
            return;
        }

        Selectable[] opciones;
        if (tutorial != null && tutorial.isActiveAndEnabled)
            opciones = tutorial.GetComponentsInChildren<Selectable>(false).Where(Disponible).ToArray();
        else if (pausa != null && pausa.EnPausa)
            opciones = pausa.PanelPausa.GetComponentsInChildren<Selectable>(false).Where(Disponible).ToArray();
        else
            opciones = Object.FindObjectsByType<Selectable>(FindObjectsSortMode.None).Where(Disponible)
                .OrderByDescending(b => b.GetComponentInParent<Canvas>()?.sortingOrder ?? 0)
                .ThenByDescending(b => b.transform.position.y).ThenBy(b => b.transform.position.x).ToArray();

        if (opciones.Length == 0) return;
        var seleccionado = eventos.currentSelectedGameObject != null
            ? eventos.currentSelectedGameObject.GetComponent<Selectable>() : null;
        if (seleccionado == null || !opciones.Contains(seleccionado))
        {
            Selectable primero = opciones.FirstOrDefault(b => b.gameObject == eventos.firstSelectedGameObject) ?? opciones[0];
            eventos.SetSelectedGameObject(primero.gameObject);
        }

        if (!ControlesJuego.VolverPulsado || (pausa != null && pausa.EnPausa) || tutorial != null) return;
        if (escena == 2) VolverAEscena(0);
        else if (escena == 5 || escena == 6) VolverAEscena(2);
        else if (escena == 7) VolverAEscena(0);
    }

    private static bool Disponible(Selectable opcion)
    {
        if (!opcion.IsActive() || !opcion.IsInteractable()) return false;
        foreach (CanvasGroup grupo in opcion.GetComponentsInParent<CanvasGroup>())
        {
            if (grupo.alpha <= 0.01f || !grupo.interactable) return false;
            if (grupo.ignoreParentGroups) break;
        }
        return true;
    }

    private static void VolverAEscena(int indice)
    {
        ControlesJuego.ConsumirVolver();
        var transicion = FindFirstObjectByType<transicionescenas>();
        if (transicion != null) transicion.IrAEscena(indice);
        else SceneManager.LoadScene(indice);
    }
}
