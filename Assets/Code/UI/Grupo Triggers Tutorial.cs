using System.Collections;
using UnityEngine;

public class GrupoTriggersTutorial : MonoBehaviour
{
    [Header("Cantidad de triggers que deben completarse")]
    [SerializeField, Min(1)] private int cantidadRequerida = 3;

    [Header("Al completarse todos, qué pasa")]
    [SerializeField] private bool mostrarTextoAlCompletar = true;
    [SerializeField] private PasoTutorial pasoSiguiente;
    [SerializeField, Min(0f)] private float delaySiguienteTexto = 0.5f;
    [SerializeField] private GameObject siguienteZona;

    private int completados;
    private bool grupoCompletado;

    public void RegistrarTriggerCompletado()
    {
        if (grupoCompletado) return;

        completados++;

        if (completados >= cantidadRequerida)
        {
            grupoCompletado = true;
            StartCoroutine(ProcesarCompletado());
        }
    }

    private IEnumerator ProcesarCompletado()
    {
        if (delaySiguienteTexto > 0f)
        {
            yield return new WaitForSeconds(delaySiguienteTexto);
        }

        if (mostrarTextoAlCompletar)
        {
            TutorialTexto.Instancia?.Mostrar(TextosCase.ObtenerTexto(pasoSiguiente));
        }

        if (siguienteZona != null)
        {
            siguienteZona.SetActive(true);
        }
    }
}