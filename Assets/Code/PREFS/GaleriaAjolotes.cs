using TMPro;
using UnityEngine;

public class GaleriaAjolotes : MonoBehaviour
{
    [Header("PUESTOS (ascendente)")]
    [SerializeField] private GameObject[] puestos;

    [Header("Contador opcional")]
    [SerializeField] private TMP_Text contador;

    private void OnEnable()
    {
        Actualizar();
        // Entrar en la galeria acusa recibo de todas las novedades del menu.
        ProgresoGaleria.RevisarGaleria();
    }

    public void Actualizar()
    {
        int cantidad = Mathf.Clamp(
            ProgresoGaleria.TotalAjolotes,
            0,
            puestos.Length
        );

        for (int i = 0; i < puestos.Length; i++)
        {
            if (puestos[i] != null)
                puestos[i].SetActive(i < cantidad);
        }

        if (contador != null)
            contador.text = $"{cantidad}/{puestos.Length}";
    }
}
