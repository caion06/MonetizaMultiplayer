using System.Collections;
using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PoximaFase : NetworkBehaviour
{
    public GameObject vitoria;
    private bool iniciada;

    private void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log($"[PoximaFase] tocou em {other.name} (tag {other.tag})");
        if (Object == null || !Object.HasStateAuthority || iniciada) return;

        Player p = other.GetComponentInParent<Player>();
        if (p == null || p.isdead) return; // ignora corpo de jogador morto

        iniciada = true;
        StartCoroutine(Vitoria());
    }

    IEnumerator Vitoria()
    {
        RPC_MostrarVitoria(true);
        yield return new WaitForSeconds(4.5f);
        RPC_MostrarVitoria(false);

        yield return new WaitForSeconds(1f);
        NextScene();
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    void RPC_MostrarVitoria(bool mostrar)
    {
        if (vitoria != null) vitoria.SetActive(mostrar);
    }

    void NextScene()
    {
        int atual = 1;
        int proxima = atual + 1;

        if (proxima >= SceneManager.sceneCountInBuildSettings)
        {
            Debug.Log("Última fase: não há próxima cena.");
            return;
        }

        NetworkRunner runner = Runner;

        foreach (Player p in FindObjectsByType<Player>(FindObjectsSortMode.None))
        {
            if (p.Object != null && p.Object.IsValid) runner.Despawn(p.Object);
        }

        // TODO: despawne também as balas (objetos criados com Runner.Spawn)

        // Carrega a próxima por cima e só então descarrega a atual
        SceneRef cenaAtual = SceneRef.FromIndex(atual);
        runner.LoadScene(SceneRef.FromIndex(proxima), LoadSceneMode.Additive)
              .AddOnCompleted(_ => runner.UnloadScene(cenaAtual));
    }
}