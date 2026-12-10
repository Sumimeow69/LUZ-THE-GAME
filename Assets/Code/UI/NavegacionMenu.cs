using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class NavegacionMenu : MonoBehaviour
{
    private void OnEnable()
    {
        StartCoroutine(ConfigurarNavegacion());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    private IEnumerator ConfigurarNavegacion()
    {
        yield return null;
        foreach (Button bloqueado in GetComponentsInChildren<Button>(false).Where(b => !b.IsInteractable()))
        {
            Animator animador = bloqueado.animator;
            int disabled = Animator.StringToHash("Base Layer.Disabled");
            if (animador == null || animador.runtimeAnimatorController == null || !animador.HasState(0, disabled)) continue;
            animador.enabled = true;
            animador.updateMode = AnimatorUpdateMode.UnscaledTime;
            animador.Play(disabled, 0, 0f);
            animador.Update(0f);
        }
        Button[] botones = GetComponentsInChildren<Button>(false).Where(b => b.IsInteractable()).ToArray();
        for (int i = 0; i < botones.Length; i++)
        {
            Navigation nav = new Navigation { mode = Navigation.Mode.Explicit };
            nav.selectOnUp = nav.selectOnLeft = botones[(i + botones.Length - 1) % botones.Length];
            nav.selectOnDown = nav.selectOnRight = botones[(i + 1) % botones.Length];
            botones[i].navigation = nav;
            if (botones[i].GetComponent<ResaltadoMenu>() == null)
                botones[i].gameObject.AddComponent<ResaltadoMenu>();
            if (botones[i].animator != null) botones[i].animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        }
        if (botones.Length > 0 && EventSystem.current != null)
        {
            EventSystem.current.sendNavigationEvents = true;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(botones[0].gameObject);
        }
    }
}

public class ResaltadoMenu : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
{
    public void OnPointerEnter(PointerEventData evento)
    {
        if (GetComponent<Button>().IsInteractable() && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(gameObject);
    }
    public void OnSelect(BaseEventData evento) => CambiarEstado("Selected");
    public void OnDeselect(BaseEventData evento) => CambiarEstado("Normal");

    private void CambiarEstado(string nombre)
    {
        var boton = GetComponent<Button>();
        Animator animador = boton.animator;
        if (animador == null || !animador.isActiveAndEnabled || animador.runtimeAnimatorController == null) return;
        var t = boton.animationTriggers;
        foreach (string trigger in new[] { t.normalTrigger, t.highlightedTrigger, t.selectedTrigger, t.pressedTrigger, t.disabledTrigger })
            if (!string.IsNullOrEmpty(trigger)) animador.ResetTrigger(trigger);
        int estado = Animator.StringToHash("Base Layer." + nombre);
        if (animador.HasState(0, estado)) { animador.Play(estado, 0, nombre == "Normal" ? 1f : 0f); animador.Update(0f); }
    }
}
