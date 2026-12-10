using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(UnityEngine.UI.Image))]
public sealed class EntradaDerrota : MonoBehaviour
{
    public enum ModoSacudida { SoloImagen, ImagenYBotones }

    [Header("Aparicion de la imagen")]
    [Tooltip("Segundos para pasar del alfa actual del Image al 100%. Cero es inmediato.")]
    [SerializeField, Min(0f)] private float duracionAparicion = 0.2f;

    [Header("Sacudida al iniciar")]
    [SerializeField] private ModoSacudida modoSacudida = ModoSacudida.SoloImagen;
    [SerializeField, Min(0f)] private float duracionSacudida = 0.45f;
    [Tooltip("Desplazamiento maximo en unidades del Canvas.")]
    [SerializeField, Min(0f)] private float intensidadSacudida = 14f;
    [SerializeField, Min(0f)] private float frecuenciaSacudida = 35f;
    [SerializeField, Min(0f)] private float rotacionSacudida = 0.8f;
    [Tooltip("Un poco de margen para que el shake no descubra los bordes de la imagen.")]
    [SerializeField, Min(1f)] private float escalaDuranteSacudida = 1.04f;

    private UnityEngine.UI.Image imagen;
    private RectTransform rect;
    private Vector3 posicionInicial;
    private Quaternion rotacionInicial;
    private Vector3 escalaInicial;
    private float alfaInicial;
    private float tiempo;
    private float semilla;
    private bool reproduciendo;
    private bool poseGuardada;

    private struct PoseUI
    {
        public RectTransform rect;
        public Vector3 posicion;
    }
    private PoseUI[] elementosAcompanantes;

    private void Start() => Reproducir();

    public void Reproducir()
    {
        if (!isActiveAndEnabled)
            return;
        RestaurarPose();
        imagen = GetComponent<UnityEngine.UI.Image>();
        rect = imagen.rectTransform;
        posicionInicial = rect.anchoredPosition3D;
        rotacionInicial = rect.localRotation;
        escalaInicial = rect.localScale;
        // Read the authored alpha, rather than forcing the image to start at zero.
        alfaInicial = imagen.color.a;
        tiempo = 0f;
        semilla = Random.Range(10f, 1000f);
        poseGuardada = true;
        GuardarAcompanantes();
        reproduciendo = true;
        Actualizar(0f);
    }

    private void GuardarAcompanantes()
    {
        elementosAcompanantes = null;
        if (modoSacudida != ModoSacudida.ImagenYBotones || rect.parent == null)
            return;
        // Shake siblings, not the root Canvas: a screen-space Canvas has its
        // own camera-driven transform, so moving that root can be overwritten.
        var poses = new System.Collections.Generic.List<PoseUI>();
        foreach (Transform hijo in rect.parent)
            if (hijo != rect && hijo is RectTransform otro)
                poses.Add(new PoseUI { rect = otro, posicion = otro.anchoredPosition3D });
        elementosAcompanantes = poses.ToArray();
    }

    private void Update()
    {
        if (reproduciendo)
            Actualizar(Time.unscaledDeltaTime);
    }

    private void Actualizar(float deltaTime)
    {
        tiempo += Mathf.Max(0f, deltaTime);
        float avance = duracionAparicion > 0f ? Mathf.Clamp01(tiempo / duracionAparicion) : 1f;
        Color color = imagen.color;
        color.a = Mathf.Lerp(alfaInicial, 1f, Mathf.SmoothStep(0f, 1f, avance));
        imagen.color = color;

        float progresoShake = duracionSacudida > 0f ? Mathf.Clamp01(tiempo / duracionSacudida) : 1f;
        float fuerza = Mathf.Pow(1f - progresoShake, 2f);
        float fase = tiempo * frecuenciaSacudida;
        Vector3 desplazamiento = new Vector3(
            Mathf.PerlinNoise(semilla, fase) * 2f - 1f,
            Mathf.PerlinNoise(semilla + 29f, fase) * 2f - 1f, 0f
        ) * (intensidadSacudida * fuerza);
        float giro = (Mathf.PerlinNoise(semilla + 73f, fase) * 2f - 1f)
            * rotacionSacudida * fuerza;
        rect.anchoredPosition3D = posicionInicial + desplazamiento;
        rect.localRotation = rotacionInicial * Quaternion.Euler(0f, 0f, giro);
        rect.localScale = escalaInicial * Mathf.Lerp(1f, escalaDuranteSacudida, fuerza);
        if (elementosAcompanantes != null)
            foreach (PoseUI pose in elementosAcompanantes)
                if (pose.rect != null)
                    pose.rect.anchoredPosition3D = pose.posicion + desplazamiento;

        if (avance >= 1f && progresoShake >= 1f)
        {
            reproduciendo = false;
            RestaurarPose();
        }
    }

    private void RestaurarPose()
    {
        if (!poseGuardada)
            return;
        if (rect != null)
        {
            rect.anchoredPosition3D = posicionInicial;
            rect.localRotation = rotacionInicial;
            rect.localScale = escalaInicial;
        }
        if (elementosAcompanantes != null)
            foreach (PoseUI pose in elementosAcompanantes)
                if (pose.rect != null)
                    pose.rect.anchoredPosition3D = pose.posicion;
        poseGuardada = false;
    }

    private void OnDisable()
    {
        reproduciendo = false;
        RestaurarPose();
    }
}
