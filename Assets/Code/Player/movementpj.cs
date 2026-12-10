using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class movementpj : MonoBehaviour
{
    [Header("Velocidades de Jesus")]
    [SerializeField, Min(0f)] private float velocidadNormal = 6.2f;
    [SerializeField, Min(0f)] private float velocidadEnPersecucion = 6.75f;
    [SerializeField, Min(0f)] private float duracionAcelerar = 0.35f;
    [SerializeField, Min(0f)] private float duracionVolverNormal = 0.6f;

    // Preserve old prefab/scene serialization; this is now the current runtime speed.
    [SerializeField, HideInInspector] private float movspeed = 5f;
    [SerializeField] private Rigidbody2D rb;
    private Animator animator;
    private Vector2 movement;
    private readonly HashSet<IAZone> perseguidores = new();

    public float VelocidadActual => movspeed;
    public bool EnPersecucion
    {
        get
        {
            perseguidores.RemoveWhere(origen => origen == null || !origen.isActiveAndEnabled);
            return perseguidores.Count > 0;
        }
    }

    private void Awake()
    {
        animator = GetComponent<Animator>();
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();
        movspeed = velocidadNormal;
    }

    private void OnEnable()
    {
        movement = Vector2.zero;
        movspeed = EnPersecucion ? velocidadEnPersecucion : velocidadNormal;
    }

    private void OnValidate()
    {
        velocidadNormal = Mathf.Max(0f, velocidadNormal);
        velocidadEnPersecucion = Mathf.Max(velocidadNormal, velocidadEnPersecucion);
        duracionAcelerar = Mathf.Max(0f, duracionAcelerar);
        duracionVolverNormal = Mathf.Max(0f, duracionVolverNormal);
    }

    public void EstablecerPersecucion(IAZone origen, bool activa)
    {
        if (activa && origen != null)
            perseguidores.Add(origen);
        else
            perseguidores.Remove(origen);
    }

    private void ActualizarVelocidad(float deltaTime)
    {
        bool huyendo = EnPersecucion;
        float objetivo = huyendo ? velocidadEnPersecucion : velocidadNormal;
        float duracion = huyendo ? duracionAcelerar : duracionVolverNormal;
        float diferencia = Mathf.Abs(velocidadEnPersecucion - velocidadNormal);
        movspeed = duracion <= 0f || diferencia <= Mathf.Epsilon
            ? objetivo
            : Mathf.MoveTowards(movspeed, objetivo, diferencia / duracion * deltaTime);
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
            return;

        movement = Vector2.zero;
        Keyboard teclado = Keyboard.current;
        if (teclado != null)
        {
            if (teclado.aKey.isPressed) movement.x = -1f;
            if (teclado.dKey.isPressed) movement.x = 1f;
            if (teclado.sKey.isPressed) movement.y = -1f;
            if (teclado.wKey.isPressed) movement.y = 1f;
        }

        if (animator != null && animator.runtimeAnimatorController != null)
        {
            if (movement != Vector2.zero)
            {
                animator.SetFloat("VelocidadX", movement.x);
                animator.SetFloat("VelocidadY", movement.y);
            }
            animator.SetBool("Caminando", movement != Vector2.zero);
        }
    }

    private Vector2 CalcularDesplazamiento(float deltaTime)
    {
        return Vector2.ClampMagnitude(movement, 1f) * movspeed * deltaTime;
    }

    private void FixedUpdate()
    {
        if (Time.timeScale == 0f)
            return;
        ActualizarVelocidad(Time.fixedDeltaTime);
        if (rb != null)
            rb.MovePosition(rb.position + CalcularDesplazamiento(Time.fixedDeltaTime));
    }

    private void OnDisable()
    {
        movement = Vector2.zero;
        if (rb != null)
            rb.linearVelocity = Vector2.zero;
        if (animator != null && animator.runtimeAnimatorController != null)
            animator.SetBool("Caminando", false);
    }
}
