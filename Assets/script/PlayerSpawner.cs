using System.Collections;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

public class PlayerSpawner : NetworkBehaviour, IPlayerJoined, IPlayerLeft
{
    public NetworkPrefabRef[] playerPrefabs;
    public Transform[] spawnPoints;

    [Header("Reiniciar fase")]
    public int indiceDaFase = -1;

    private readonly Dictionary<PlayerRef, NetworkObject> jogadores =
        new Dictionary<PlayerRef, NetworkObject>();

    private readonly Dictionary<PlayerRef, int> vagas =
        new Dictionary<PlayerRef, int>();

    public override void Spawned()
    {
        int conectados = 0;
        foreach (PlayerRef _ in Runner.ActivePlayers) conectados++;
        Debug.Log($"[PlayerSpawner] ativo na cena '{gameObject.scene.name}' (host={Runner.IsServer}, jogadores conectados={conectados})");

        if (!Runner.IsServer) return;

        // Tenta spawnar os jogadores já presentes
        foreach (PlayerRef p in Runner.ActivePlayers)
        {
            SpawnJogador(p);
        }
    }

    // Rede de segurança robusta: verifica constantemente se o jogador tem um objeto válido na cena
    public override void FixedUpdateNetwork()
    {
        if (!Runner.IsServer) return;
        if (Runner.Tick.Raw % 15 != 0) return; // Checa a cada ~0.25s para ser mais ágil na entrada direta

        foreach (PlayerRef p in Runner.ActivePlayers)
        {
            // Se não tem entrada no dicionário, ou se o objeto é nulo/inválido na rede, recria!
            if (!jogadores.TryGetValue(p, out NetworkObject obj) || obj == null || !obj.IsValid)
            {
                Debug.Log($"[PlayerSpawner] Jogador {p} sem personagem válido na Fase 2. Forçando spawn imediato...");
                SpawnJogador(p);
            }
        }
    }

    public void PlayerJoined(PlayerRef player)
    {
        if (!Runner.IsServer) return;
        SpawnJogador(player);
    }

    public void PlayerLeft(PlayerRef player)
    {
        if (!Runner.IsServer) return;

        if (jogadores.TryGetValue(player, out NetworkObject obj))
        {
            if (obj != null && obj.IsValid)
            {
                Runner.Despawn(obj);
            }
        }

        jogadores.Remove(player);
        vagas.Remove(player);
    }

    public void ReiniciarFase()
    {
        if (!Runner.IsSceneAuthority) return;
        StartCoroutine(ReiniciarRotina());
    }

    public void ReiniciarFase_()
    {
        ReiniciarFase();
    }

    private IEnumerator ReiniciarRotina()
    {
        if (Object != null && !Object.HasStateAuthority) yield break;

        yield return null;

        int indice = indiceDaFase >= 0 ? indiceDaFase : gameObject.scene.buildIndex;
        Debug.Log($"[PlayerSpawner] Reiniciando a fase de índice {indice} (cena '{gameObject.scene.name}')");

        if (indice < 0) yield break;

        SceneRef cena = SceneRef.FromIndex(indice);

        foreach (Player p in FindObjectsByType<Player>(FindObjectsSortMode.None))
        {
            if (p.Runner == Runner && p.Object != null && p.Object.IsValid)
            {
                Runner.Despawn(p.Object);
            }
        }

        Runner.LoadScene(cena);
    }

    private void SpawnJogador(PlayerRef player)
    {
        // Se já existe um objeto válido associado a este jogador, não duplica
        if (jogadores.TryGetValue(player, out NetworkObject existingObj) && existingObj != null && existingObj.IsValid)
        {
            return;
        }

        if (playerPrefabs.Length == 0 || spawnPoints.Length == 0)
        {
            Debug.LogError("PlayerSpawner: preencha 'Player Prefabs' e 'Spawn Points'.");
            return;
        }

        int vaga = PrimeiraVagaLivreParaJogador(player);
        NetworkPrefabRef prefab = playerPrefabs[vaga % playerPrefabs.Length];
        Transform ponto = spawnPoints[vaga % spawnPoints.Length];

        NetworkObject obj = Runner.Spawn(prefab, ponto.position, Quaternion.identity, player);

        if (obj == null)
        {
            Debug.LogError($"[PlayerSpawner] Runner.Spawn devolveu nulo para {player}!");
            return;
        }

        Player novo = obj.GetComponent<Player>();
        if (novo != null) novo.vaga = vaga;

        Debug.Log($"[PlayerSpawner] Sucesso! Jogador {player} criado na vaga {vaga}, ponto '{ponto.name}' em {ponto.position}");

        jogadores[player] = obj;
        vagas[player] = vaga;
    }

    private int PrimeiraVagaLivreParaJogador(PlayerRef player)
    {
        // Se o jogador já tinha uma vaga antes, tenta manter a mesma
        if (vagas.TryGetValue(player, out int vagaAntiga))
        {
            return vagaAntiga;
        }

        int i = 0;
        while (vagas.ContainsValue(i)) i++;
        return i;
    }
}