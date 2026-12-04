using Fusion;
using UnityEngine;

public class InimigoCoco : NetworkBehaviour
{
    public float velocidade = 5f;
    public float tempoAtordoado = 2f;

    private Rigidbody2D rb;
    private Animator anim;

    // Direção sincronizada: todos os jogadores veem o coco virado para o mesmo lado
    [Networked] private NetworkBool olhandoDireita { get; set; }

    // Estado que só o host precisa conhecer
    private bool atordoado;
    private float tempo;
    private float escalaInicialX;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        escalaInicialX = transform.localScale.x;
    }

    public override void Spawned()
    {
        if (Object.HasStateAuthority)
        {
            olhandoDireita = true;
        }
    }

    // Toda a lógica e a física rodam só no host (substitui o FixedUpdate)
    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority) return;

        if (atordoado)
        {
            rb.linearVelocity = Vector2.zero;

            tempo += Runner.DeltaTime;

            if (tempo >= tempoAtordoado)
            {
                tempo = 0;
                atordoado = false;

                Virar();

                anim.SetBool("IsStunned", false);
                anim.SetBool("IsRolling", true);
            }

            return;
        }

        if (olhandoDireita)
            rb.linearVelocity = Vector2.right * velocidade;
        else
            rb.linearVelocity = Vector2.left * velocidade;
    }

    // Visual em todos os clientes
    public override void Render()
    {
        Vector3 s = transform.localScale;
        s.x = escalaInicialX * (olhandoDireita ? 1f : -1f);
        transform.localScale = s;
    }

    void Virar()
    {
        olhandoDireita = !olhandoDireita;
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (Object == null || !Object.HasStateAuthority) return;

        if (atordoado)
            return;

        if (collision.collider.CompareTag("Player") || collision.collider.CompareTag("chao"))
            return;

        atordoado = true;

        anim.SetBool("IsRolling", false);
        anim.SetBool("IsStunned", true);
    }
}