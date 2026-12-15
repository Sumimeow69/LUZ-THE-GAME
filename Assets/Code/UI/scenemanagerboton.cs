using UnityEngine;
using UnityEngine.SceneManagement;

public class scenemanagerboton : MonoBehaviour
{
    [SerializeField] private int indice;

    public static int nivelParaReplay = -1;

    public void GoToScene()
    {
        if (!ProgresoGaleria.NivelDisponible(indice)) return;

        UnityEngine.SceneManagement.SceneManager.LoadScene(indice);
    }

    public void REPLAY()
    {
        if (nivelParaReplay >= 0)
        {
            SceneManager.LoadScene(nivelParaReplay);
        }
    }

    public void ResetPrefs()
    {

            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            ProgresoGaleria.NotificarReinicio();

    }

}
