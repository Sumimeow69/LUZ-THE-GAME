using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider2D))]
public class CargarEscenaFinal : MonoBehaviour
{
    [SerializeField, Min(0)] private int indiceEscena;

    private bool cargando;

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (cargando || gameObject.tag != "FINALFINAL")
            return;

        if (!otro.CompareTag("Player") &&
            (otro.attachedRigidbody == null || !otro.attachedRigidbody.CompareTag("Player")))
            return;

        if (indiceEscena < 0 || indiceEscena >= SceneManager.sceneCountInBuildSettings)
        {
            Debug.LogError($"El índice {indiceEscena} no existe en la Scene List del build.", this);
            return;
        }

        cargando = true;
        SceneManager.LoadScene(indiceEscena);
    }
}
