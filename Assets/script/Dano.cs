using Fusion;
using UnityEngine;

public class Dano : enemy
{
    int dano = 1;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player")) return;

        Player player = collision.GetComponent<Player>();
        if (player == null) return;

        // O dano só é aplicado pela autoridade de estado e se o jogador não estiver invulnerável.
        // Se não foi aplicado, o objeto atravessa o jogador sem ser destruído.
        if (!player.ReceberDano(dano)) return;

        // Se este objeto for de rede, só a autoridade o remove; senão, destrói normalmente
        NetworkObject netObj = GetComponent<NetworkObject>();
        if (netObj != null && netObj.Runner != null)
        {
            if (netObj.HasStateAuthority)
            {
                netObj.Runner.Despawn(netObj);
            }
        }
        else
        {
            Destroy(gameObject);
        }

        Debug.Log("Jogador atingido! Dano aplicado.");
    }
}