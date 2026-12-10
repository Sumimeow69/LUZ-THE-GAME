using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

// Created only on capture. The overlay holds the exact contact poses, independent
// of scene lights, post-processing, animation updates and camera damping.
public sealed class TransicionDerrotaHikari : MonoBehaviour
{
    [System.Serializable]
    public class Ajustes
    {
        [Min(0)] public int indiceEscenaDerrota = 5;
        public AudioClip sonidoCaptura;
        [Range(0f, 1f)] public float volumen = 1f;
        [Tooltip("Solo se usa si no hay un sonido asignado.")]
        [Min(0f)] public float esperaSinSonido = 1f;
        public Color colorJesus = new Color32(0x22, 0x01, 0x00, 0xff);
    }

    private static TransicionDerrotaHikari actual;
    public static bool Activa => actual != null;

    private readonly List<AudioSource> audiosPausados = new();
    private readonly List<EventSystem> entradasPausadas = new();
    private float escalaTiempoAnterior;
    private bool preparado;
    private bool cambiandoEscena;
    private GameObject pantalla;
    private AudioSource sonido;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReiniciarEstado() => actual = null;

    public static bool Iniciar(Transform jesus, Transform hikari, Ajustes ajustes)
    {
        if (Activa || Time.timeScale == 0f || jesus == null || hikari == null)
            return false;

        ajustes ??= new Ajustes();
        if (!Application.CanStreamedLevelBeLoaded(ajustes.indiceEscenaDerrota))
            return false;

        var go = new GameObject("Instante de derrota");
        var secuencia = go.AddComponent<TransicionDerrotaHikari>();
        actual = secuencia;
        secuencia.Preparar(jesus, hikari, ajustes, Camera.main);
        scenemanagerboton.nivelParaReplay = SceneManager.GetActiveScene().buildIndex;
        secuencia.StartCoroutine(secuencia.Reproducir(ajustes));
        return true;
    }

    private void Preparar(Transform jesus, Transform hikari, Ajustes ajustes, Camera camara)
    {
        escalaTiempoAnterior = Time.timeScale;
        preparado = true;
        Time.timeScale = 0f;

        foreach (AudioSource audio in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
        {
            if (!audio.isPlaying)
                continue;
            audiosPausados.Add(audio);
            audio.Pause();
        }
        foreach (EventSystem entrada in FindObjectsByType<EventSystem>(FindObjectsSortMode.None))
        {
            if (!entrada.enabled)
                continue;
            entradasPausadas.Add(entrada);
            entrada.enabled = false;
        }

        pantalla = new GameObject("Fondo negro y poses", typeof(RectTransform),
            typeof(Canvas), typeof(UnityEngine.UI.GraphicRaycaster));
        pantalla.transform.SetParent(transform, false);
        Canvas canvas = pantalla.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.targetDisplay = camara != null ? camara.targetDisplay : 0;
        // Above the authored UI, including Canvases with their own sorting layer.
        SortingLayer[] capas = SortingLayer.layers;
        foreach (SortingLayer capa in capas)
            if (capa.value >= SortingLayer.GetLayerValueFromID(canvas.sortingLayerID))
                canvas.sortingLayerID = capa.id;
        canvas.sortingOrder = short.MaxValue;

        var fondo = NuevaImagen("Negro", pantalla.transform);
        fondo.color = Color.black;
        fondo.raycastTarget = true;
        fondo.rectTransform.anchorMin = Vector2.zero;
        fondo.rectTransform.anchorMax = Vector2.one;
        fondo.rectTransform.offsetMin = fondo.rectTransform.offsetMax = Vector2.zero;

        if (camara == null)
            return;

        Canvas.ForceUpdateCanvases();
        SpriteRenderer protagonista = BuscarSprite(jesus);
        SpriteRenderer enemiga = BuscarSprite(hikari);
        // Keep the same overlap order at the instant of contact.
        if (DibujarAntes(protagonista, enemiga))
        {
            CopiarPose(protagonista, ajustes.colorJesus, pantalla.transform, camara);
            CopiarPose(enemiga, Color.white, pantalla.transform, camara);
        }
        else
        {
            CopiarPose(enemiga, Color.white, pantalla.transform, camara);
            CopiarPose(protagonista, ajustes.colorJesus, pantalla.transform, camara);
        }
    }

    private static SpriteRenderer BuscarSprite(Transform personaje)
    {
        // Hikari also has a Circle renderer beside her animated Sprite. It must
        // not appear in the death pose, nor should the proximity cue/followers.
        Animator animador = personaje.GetComponentInChildren<Animator>();
        if (animador != null)
        {
            SpriteRenderer animado = animador.GetComponent<SpriteRenderer>();
            if (animado != null && animado.enabled && animado.sprite != null)
                return animado;
        }
        foreach (SpriteRenderer sprite in personaje.GetComponentsInChildren<SpriteRenderer>())
            if (sprite.enabled && sprite.sprite != null && sprite.color.a > 0f)
                return sprite;
        return null;
    }

    private static bool DibujarAntes(SpriteRenderer uno, SpriteRenderer dos)
    {
        if (uno == null || dos == null)
            return true;
        int capaUno = SortingLayer.GetLayerValueFromID(uno.sortingLayerID);
        int capaDos = SortingLayer.GetLayerValueFromID(dos.sortingLayerID);
        return capaUno != capaDos ? capaUno < capaDos : uno.sortingOrder <= dos.sortingOrder;
    }

    private static UnityEngine.UI.Image NuevaImagen(string nombre, Transform padre)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        go.transform.SetParent(padre, false);
        var imagen = go.GetComponent<UnityEngine.UI.Image>();
        imagen.raycastTarget = false;
        return imagen;
    }

    private static void CopiarPose(SpriteRenderer original, Color tinte, Transform padre, Camera camara)
    {
        if (original == null)
            return;
        var copia = NuevaImagen(original.name + " congelado", padre);
        copia.sprite = original.sprite;
        copia.useSpriteMesh = true;
        copia.color = tinte;
        Bounds limites = original.sprite.bounds;
        Vector3 centroLocal = limites.center;
        if (original.flipX) centroLocal.x = -centroLocal.x;
        if (original.flipY) centroLocal.y = -centroLocal.y;
        Transform origen = original.transform;
        Vector3 centro = camara.WorldToScreenPoint(origen.TransformPoint(centroLocal));
        Vector3 basePantalla = camara.WorldToScreenPoint(origen.position);
        Vector2 ejeX = camara.WorldToScreenPoint(origen.TransformPoint(Vector3.right * limites.size.x)) - basePantalla;
        Vector2 ejeY = camara.WorldToScreenPoint(origen.TransformPoint(Vector3.up * limites.size.y)) - basePantalla;
        RectTransform rect = copia.rectTransform;
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)padre,
            centro, null, out Vector2 posicion);
        rect.anchoredPosition = posicion;
        rect.sizeDelta = new Vector2(ejeX.magnitude, ejeY.magnitude);
        rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(ejeX.y, ejeX.x) * Mathf.Rad2Deg);
        float signoY = ejeX.x * ejeY.y - ejeX.y * ejeY.x < 0f ? -1f : 1f;
        rect.localScale = new Vector3(original.flipX ? -1f : 1f,
            signoY * (original.flipY ? -1f : 1f), 1f);
    }

    private IEnumerator Reproducir(Ajustes ajustes)
    {
        if (ajustes.sonidoCaptura != null)
        {
            sonido = gameObject.AddComponent<AudioSource>();
            sonido.playOnAwake = false;
            sonido.loop = false;
            sonido.spatialBlend = 0f;
            sonido.ignoreListenerPause = true;
            sonido.clip = ajustes.sonidoCaptura;
            sonido.volume = ajustes.volumen;
            sonido.Play();
            yield return null;
            while (sonido != null && sonido.isPlaying)
                yield return null;
        }
        else if (ajustes.esperaSinSonido > 0f)
            yield return new WaitForSecondsRealtime(ajustes.esperaSinSonido);

        // No fade. Loading starts only after the cue has finished. Keep the
        // snapshot until the new scene is ready, then restore normal time BEFORE
        // its Awake/OnEnable/Start methods run.
        AsyncOperation carga = SceneManager.LoadSceneAsync(ajustes.indiceEscenaDerrota);
        if (carga == null)
        {
            Destroy(gameObject);
            yield break;
        }
        carga.allowSceneActivation = false;
        while (carga.progress < 0.9f)
            yield return null;
        cambiandoEscena = true;
        foreach (AudioSource audio in audiosPausados)
            if (audio != null) audio.Stop();
        Time.timeScale = escalaTiempoAnterior;
        carga.allowSceneActivation = true;
    }

    private void OnDisable()
    {
        if (!preparado)
            return;
        StopAllCoroutines();
        if (sonido != null)
            sonido.Stop();
        if (pantalla != null)
            pantalla.SetActive(false);
        if (!cambiandoEscena)
        {
            Time.timeScale = escalaTiempoAnterior;
            foreach (AudioSource audio in audiosPausados)
                if (audio != null) audio.UnPause();
            foreach (EventSystem entrada in entradasPausadas)
                if (entrada != null) entrada.enabled = true;
        }
        preparado = false;
        if (actual == this)
            actual = null;
    }
}
