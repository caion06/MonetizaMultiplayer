using System.Collections;
using Fusion;
using UnityEngine;
using UnityEngine.Serialization;

public class enemy : NetworkBehaviour
{
    // Vida inicial (mantém o valor que você já configurou nos prefabs)
    [FormerlySerializedAs("health")]
    public int maxHealth;

    public float speed, attackdistace;

    public GameObject dethanim;

    protected Animator anim;
    protected Transform target;
    protected float targetdistace;
    protected Rigidbody2D rb2d;
    protected SpriteRenderer sprite;

    // Estado sincronizado
    [Networked] public int health { get; set; }
    [Networked] protected NetworkBool facerigth { get; set; }

    private float initialScaleX;
    private int lastHealth;
    private float nextTargetSearch;
    private bool morrendo;

    // As classes filhas devem usar isto no começo do Update (depois de base.Update())
    protected bool CanRunAI =>
        Object != null && Object.IsValid && Object.HasStateAuthority && target != null;

    void Awake()
    {
        anim = GetComponent<Animator>();
        rb2d = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        initialScaleX = transform.localScale.x;
    }

    public override void Spawned()
    {
        if (Object.HasStateAuthority)
        {
            health = maxHealth;
        }
        lastHealth = health;
    }

    // Quando o inimigo some da rede, todos os jogadores veem a animação de morte
    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (hasState && dethanim != null)
        {
            Instantiate(dethanim, transform.position, transform.rotation);
        }
    }

    // A IA roda só no host; os clientes apenas recebem posição, vida e direção
    protected virtual void Update()
    {
        if (Object == null || !Object.IsValid || !Object.HasStateAuthority) return;

        if (Time.time >= nextTargetSearch)
        {
            nextTargetSearch = Time.time + 0.25f;
            FindTarget();
        }

        if (target != null)
        {
            targetdistace = transform.position.x - target.position.x;
        }
    }

    // Escolhe o jogador vivo mais próximo
    private void FindTarget()
    {
        target = null;
        float best = float.MaxValue;

        foreach (Player p in FindObjectsByType<Player>(FindObjectsSortMode.None))
        {
            if (p.isdead) continue;

            float d = ((Vector2)(p.transform.position - transform.position)).sqrMagnitude;
            if (d < best)
            {
                best = d;
                target = p.transform;
            }
        }
    }

    // Visual em todos os clientes
    public override void Render()
    {
        ApplyFacing();

        if (health < lastHealth && health > 0)
        {
            StartCoroutine(TookDamageCorotine());
        }
        lastHealth = health;
    }

    protected void Flip()
    {
        if (Object != null && Object.HasStateAuthority)
        {
            facerigth = !facerigth;
        }
        ApplyFacing();
    }

    private void ApplyFacing()
    {
        Vector3 scale = transform.localScale;
        scale.x = initialScaleX * (facerigth ? -1f : 1f);
        transform.localScale = scale;
    }

    // Chamado pelo projétil do jogador; só o host aplica o dano
    public void TookDamange(int damage)
    {
        if (Object == null || !Object.HasStateAuthority || morrendo) return;

        health -= damage;

        if (health <= 0)
        {
            morrendo = true;
            Runner.Despawn(Object);
        }
    }

    IEnumerator TookDamageCorotine()
    {
        sprite.color = Color.red;
        yield return new WaitForSeconds(0.1f);
        sprite.color = Color.white;
    }
}