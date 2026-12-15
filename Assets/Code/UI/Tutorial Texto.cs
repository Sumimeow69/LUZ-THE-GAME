using TMPro;
using UnityEngine;

public class TutorialTexto : MonoBehaviour
{
    public static TutorialTexto Instancia { get; private set; }

    [Header("Unico texto del tutorial")]
    [SerializeField] private TMP_Text textoUnico;

    private void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        Instancia = this;

        LimpiarTexto();
    }

    public void Mostrar(string mensaje)
    {
        if (textoUnico == null) return;

        textoUnico.gameObject.SetActive(true);
        textoUnico.text = mensaje;
    }

    public void LimpiarTexto()
    {
        if (textoUnico != null)
            textoUnico.text = string.Empty;
    }
}