using System.Collections;
using Fusion;
using UnityEngine;

public class InimigoGalo : enemy
{
    public float walkdistace;
    public LayerMask playerLayer;

    private bool walk = false, attack = false;
    private bool iniciarPulo = false; // pedido de "pulo do ataque", executado no tick de rede
    private Vector2 direcao;

    // Decisões da IA: só o host
    protected override void Update()
    {
        base.Update();

        if (Object == null || !Object.IsValid || !Object.HasStateAuthority) return;

        anim.SetBool("IsWalkGalo", walk);
        anim.SetBool("IsAttackGalo", attack);

        // Sem jogador vivo: não faz nada
        if (target == null) return;

        if (Mathf.Abs(targetdistace) < walkdistace)
        {
            walk = true;
        }

        direcao = target.position.x > transform.position.x ? Vector2.right : Vector2.left;

        RaycastHit2D hit = Runner.GetPhysicsScene2D().Raycast(transform.position, direcao, attackdistace, playerLayer);

        Debug.DrawRay(transform.position, direcao * attackdistace, Color.red);

        if (hit.collider != null && !attack && hit.collider.CompareTag("Player"))
        {
            Debug.Log(hit.collider.name);
            StartCoroutine(Atacar());
        }
        Debug.DrawLine(transform.position, (Vector2)transform.position + direcao * attackdistace, Color.blue);
    }

    // Toda a física (andar e o pulo do ataque) roda no tick de rede
    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority) return;

        if (iniciarPulo)
        {
            iniciarPulo = false;
            rb2d.linearVelocity = Vector2.zero;
            rb2d.AddForce(Vector2.up * 7f, ForceMode2D.Impulse);
            return;
        }

        if (target == null || !walk || attack) return;

        if (targetdistace < 0)
        {
            rb2d.linearVelocity = new Vector2(speed, rb2d.linearVelocityY);
            if (!facerigth)
            {
                Flip();
            }
        }
        else
        {
            rb2d.linearVelocity = new Vector2(-speed, rb2d.linearVelocityY);
            if (facerigth)
            {
                Flip();
            }
        }
    }

    IEnumerator Atacar()
    {
        Debug.Log("Começou a coroutine");

        attack = true;
        walk = false;
        iniciarPulo = true; // o FixedUpdateNetwork zera a velocidade e aplica o impulso

        anim.SetBool("IsAttackGalo", attack);

        yield return new WaitForSeconds(2f); // duração do ataque

        attack = false;
    }
}