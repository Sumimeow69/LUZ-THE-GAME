using UnityEngine;

public class ButtonScript : MonoBehaviour
{
    [Header("Config del botón")]

    [SerializeField] private cuadroscript cuadroDestino;

    [SerializeField, Range(0, 3)] private int indiceTecla; // [0] = W ; [1] = A ; [2] = S ; [3] = D !!!!!!!!!!!!!

    private bool disponible = false;


    // El jugador lee WASD incluso mientras este boton esta oculto.
    public cuadroscript GetDestinoParaTecla(int tecla)
    {
        return disponible && isActiveAndEnabled && indiceTecla == tecla
            ? cuadroDestino
            : null;
    }

    public void Teletransportar()
    {
        if (!disponible)
        {
            return;
        }

        Playerinteract player = FindFirstObjectByType<Playerinteract>();

        if (player != null && cuadroDestino != null)
        {
            player.TeletransportarACuadro(cuadroDestino);
        }
    }



    public void SetDisponible(bool valor)
    {
        disponible = valor;
    }
}
