using UnityEngine;
using UnityEngine.Playables;

public class cinematicaunity : MonoBehaviour
{
    [SerializeField] private PlayableDirector director;
    [SerializeField] private movementpj jugador;
    [SerializeField] private Transform puntoJesus;

    [Tooltip("movementpj, Playerinteract y PausaScript.")]
    [SerializeField] private Behaviour[] bloquear;

    [Header("Inicio de la cinematica")]
    [SerializeField] private AudioSource musicaFondo;
    [SerializeField] private AudioSource puertaCerrandose;
    [Tooltip("El contenedor LISTA AJOLOTES CINE. Solo se congelan sus animadores hijos con Controller.")]
    [SerializeField] private Transform ajolotesCine;

    private Rigidbody2D cuerpo;
    private bool[] estadosAnteriores;
    private Animator[] animadoresAjolotes;
    private bool[] estadosAnterioresAjolotes;
    private bool simulacionAnterior;
    private bool ejecutada;
    private bool reproduciendo;

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (ejecutada || director == null || jugador == null)
            return;

        cuerpo = jugador.GetComponent<Rigidbody2D>();

        if (cuerpo == null || otro.attachedRigidbody != cuerpo)
            return;

        ejecutada = true;
        reproduciendo = true;

        bloquear = new Behaviour[]
        {
            jugador,
            jugador.GetComponent<Playerinteract>(),
            FindFirstObjectByType<PausaScript>()
        };

        estadosAnteriores = new bool[bloquear.Length];

        for (int i = 0; i < bloquear.Length; i++)
        {
            if (bloquear[i] == null)
                continue;

            estadosAnteriores[i] = bloquear[i].enabled;
            bloquear[i].enabled = false;
        }

        simulacionAnterior = cuerpo.simulated;
        cuerpo.linearVelocity = Vector2.zero;
        cuerpo.angularVelocity = 0f;
        cuerpo.simulated = false;

        if (puntoJesus != null)
        {
            cuerpo.position = puntoJesus.position;
            cuerpo.transform.position = new Vector3(
                puntoJesus.position.x,
                puntoJesus.position.y,
                cuerpo.transform.position.z
            );
        }

        Animator animador = jugador.GetComponent<Animator>();
        if (animador != null)
            animador.SetBool("Caminando", false);

        CongelarAjolotes();

        if (musicaFondo != null)
            musicaFondo.Stop();

        if (puertaCerrandose != null && puertaCerrandose.clip != null)
            puertaCerrandose.Play();

        director.stopped += Terminar;
        director.time = 0;
        director.Play();
    }

    private void CongelarAjolotes()
    {
        if (ajolotesCine == null)
            return;

        animadoresAjolotes = ajolotesCine.GetComponentsInChildren<Animator>(true);
        estadosAnterioresAjolotes = new bool[animadoresAjolotes.Length];

        for (int i = 0; i < animadoresAjolotes.Length; i++)
        {
            Animator animador = animadoresAjolotes[i];
            estadosAnterioresAjolotes[i] = animador.enabled;

            // La pista de movimiento del contenedor sigue disponible para Timeline.
            if (animador.transform != ajolotesCine && animador.runtimeAnimatorController != null)
                animador.enabled = false;
        }
    }

    public void ReactivarIdleAjolote(Animator ajolote)
    {
        if (reproduciendo && ajolote != null && ajolotesCine != null &&
            ajolote.transform != ajolotesCine && ajolote.transform.IsChildOf(ajolotesCine))
            ajolote.enabled = true;
    }

    private void Terminar(PlayableDirector origen)
    {
        Restaurar();
    }

    private void OnDisable()
    {
        Restaurar();
    }

    private void Restaurar()
    {
        if (!reproduciendo)
            return;

        reproduciendo = false;

        if (director != null)
            director.stopped -= Terminar;

        if (cuerpo != null)
            cuerpo.simulated = simulacionAnterior;

        if (animadoresAjolotes != null)
        {
            for (int i = 0; i < animadoresAjolotes.Length; i++)
            {
                if (animadoresAjolotes[i] != null)
                    animadoresAjolotes[i].enabled = estadosAnterioresAjolotes[i];
            }
        }

        for (int i = 0; i < bloquear.Length; i++)
        {
            if (bloquear[i] != null)
                bloquear[i].enabled = estadosAnteriores[i];
        }
    }
}
