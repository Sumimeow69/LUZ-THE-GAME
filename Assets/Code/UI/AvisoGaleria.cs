using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(UnityEngine.UI.Button))]
public class AvisoGaleria : MonoBehaviour
{
    [Tooltip("Hijo con el sprite de exclamacion. Permanece visible con novedades, incluso en Selected.")]
    [SerializeField] private GameObject indicadorNovedades;

    private void OnEnable()
    {
        ProgresoGaleria.NovedadesCambiadas += Actualizar;
        Actualizar();
    }

    private void Actualizar()
    {
        if (indicadorNovedades != null)
            indicadorNovedades.SetActive(ProgresoGaleria.HayNovedades && isActiveAndEnabled);
    }

    private void OnDisable()
    {
        ProgresoGaleria.NovedadesCambiadas -= Actualizar;
        if (indicadorNovedades != null) indicadorNovedades.SetActive(false);
    }
}
