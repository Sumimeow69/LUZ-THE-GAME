using UnityEngine;
using UnityEngine.SceneManagement;
public class MenuSelec : MonoBehaviour
{

    [SerializeField] private int indiceMenu = 0;
    [SerializeField] private int indiceSelector = 2;

    private static MenuSelec instancia;

    private void Awake()
    {
        if (instancia != null && instancia != this)
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
            return;
        }

        instancia = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += AlCargarEscena;
    }

    private void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (escena.buildIndex != indiceMenu &&
            escena.buildIndex != indiceSelector)
        {
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;

        if (instancia == this)
            instancia = null;
    }

    public static void DetenerMusica()
    {
        if (instancia == null)
            return;

        foreach (AudioSource fuente in
                 instancia.GetComponentsInChildren<AudioSource>(true))
        {
            fuente.Stop();
        }
    }

}
