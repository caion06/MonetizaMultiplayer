using Fusion;
using UnityEngine;

public class InimigoCobras : enemy
{
    public float jumpdistace;
    private bool jump = false;

    // Decisão da IA: só o host
    protected override void Update()
    {
        base.Update();

        if (Object == null || !Object.IsValid || !Object.HasStateAuthority) return;

        // Sem jogador vivo por perto: a cobra para
        if (target == null)
        {
            jump = false;
            anim.SetBool("IsJumpCojbras", false);
            return;
        }

        jump = Mathf.Abs(targetdistace) < jumpdistace;
        anim.SetBool("IsJumpCojbras", jump);
    }

    // Movimento: dentro do tick de rede (substitui o FixedUpdate)
    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority || !jump || target == null) return;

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
}