using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Desvaneceritems : MonoBehaviour
{
    [Header("Items que se van a desvanecer")]
    [SerializeField] private List<GameObject> items = new List<GameObject>();

    [Header("Configuracion del fade")]
    [Tooltip("Duracion en segundos para que el alpha llegue a 0.")]
    [SerializeField, Min(0.01f)] private float duracionFade = 1.0f;

    private bool ejecutando;

    public void IniciarDesvanecimiento()
    {
        if (ejecutando) return;
        ejecutando = true;
        StartCoroutine(RutinaDesvanecer());
    }

    private IEnumerator RutinaDesvanecer()
    {
        List<SpriteRenderer> sprites = new List<SpriteRenderer>();
        List<Collider2D> colliders = new List<Collider2D>();

        foreach (GameObject item in items)
        {
            if (item == null) continue;

            sprites.AddRange(item.GetComponentsInChildren<SpriteRenderer>(true));
            colliders.AddRange(item.GetComponentsInChildren<Collider2D>(true));
        }

        if (sprites.Count > 0)
        {
            float[] alphaInicial = new float[sprites.Count];
            for (int i = 0; i < sprites.Count; i++)
            {
                alphaInicial[i] = sprites[i].color.a;
            }

            float tiempo = 0f;
            while (tiempo < duracionFade)
            {
                tiempo += Time.deltaTime;
                float progreso = Mathf.Clamp01(tiempo / duracionFade);

                for (int i = 0; i < sprites.Count; i++)
                {
                    SpriteRenderer sr = sprites[i];
                    if (sr == null) continue;

                    Color c = sr.color;
                    c.a = Mathf.Lerp(alphaInicial[i], 0f, progreso);
                    sr.color = c;
                }

                yield return null;
            }

            for (int i = 0; i < sprites.Count; i++)
            {
                SpriteRenderer sr = sprites[i];
                if (sr == null) continue;

                Color c = sr.color;
                c.a = 0f;
                sr.color = c;
            }
        }

        foreach (Collider2D col in colliders)
        {
            if (col != null)
            {
                col.enabled = false;
            }
        }

        foreach (GameObject item in items)
        {
            if (item != null)
            {
                item.SetActive(false);
            }
        }
    }
}