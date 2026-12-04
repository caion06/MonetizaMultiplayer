using Fusion;
using UnityEngine;

public class Bulet : NetworkBehaviour
{
    public float speed = 10f, destroyBullet = 1.5f;
    public int dano = 1;

    // Tempo de vida da bala (substitui o Destroy(gameObject, destroyBullet))
    [Networked] private TickTimer tempoDeVida { get; set; }

    private bool usada;

    public override void Spawned()
    {
        if (Object.HasStateAuthority)
        {
            tempoDeVida = TickTimer.CreateFromSeconds(Runner, destroyBullet);
        }
    }

    // Só o host move a bala; o NetworkTransform replica a posição para os clientes
    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority || usada) return;

        if (tempoDeVida.Expired(Runner))
        {
            Despawnar();
            return;
        }

        transform.Translate(Vector3.right * speed * Runner.DeltaTime);
    }

    // Dano e destruição só no host
    private void OnTriggerEnter2D(Collider2D col)
    {
        if (Object == null || !Object.HasStateAuthority || usada) return;

        enemy otherEnemy = col.GetComponent<enemy>();
        if (otherEnemy != null)
        {
            otherEnemy.TookDamange(dano);
        }

        Despawnar();
    }

    private void Despawnar()
    {
        usada = true; // evita despawn duplo se dois gatilhos dispararem no mesmo tick
        Runner.Despawn(Object);
    }
}