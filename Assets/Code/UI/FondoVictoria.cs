using UnityEngine;
using UnityEngine.UI;


public class FondoVictoria : MonoBehaviour
{
    [SerializeField] private Image fondo;

    [Header("Victoria del atico")]
    [SerializeField] private int indiceAtico = 3;
    [SerializeField] private Sprite fondoAtico;

    [Header("Victoria de la casa")]
    [SerializeField] private int indiceCasa = 4;
    [SerializeField] private Sprite fondoCasa;

    private void Awake()
    {
        if (fondo == null)
            return;

        int nivel = scenemanagerboton.nivelParaReplay;
        Sprite elegido = null;

        if (nivel == indiceAtico)
            elegido = fondoAtico;
        else if (nivel == indiceCasa)
            elegido = fondoCasa;

        if (elegido != null)
            fondo.sprite = elegido;
    }
}
