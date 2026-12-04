using System.Collections;
using Fusion;
using UnityEngine;

public class Boss : enemy
{
    ////////////////////
    /// Prefabs (todos precisam de NetworkObject)
    ////////////////////
    public NetworkPrefabRef BolaPrefab;
    public NetworkPrefabRef dinheiroPrefab;
    public NetworkPrefabRef bombaPrefab;

    ////////////////////
    /// Referências
    ////////////////////
    public Transform pontoArremesso;

    ////////////////////
    /// Ataque Bola
    ////////////////////
    private float velocidadeBola = 5f;
    private float intervaloBola = 3.5f;
    private float distanciaDireita = 11f;
    private float alturaAtaque;

    ////////////////////
    /// Ataque Dinheiro
    ////////////////////
    private float intervaloDinheiro = 0.75f;
    private float alturaDinheiro = 10f;
    private float velocidadeDinheiro = 8f;

    ////////////////////
    /// Ataque Bomba
    ////////////////////
    private float intervaloBomba = 1.5f;
    private float forcaHorizontalBomba = 0.4f;
    private float forcaVerticalBomba = 7.5f;

    ////////////////////
    /// Explosão
    ////////////////////
    private float tempoExplosao = 2f;
    private float raioExplosao = 3f;
    private int danoExplosao = 1;

    ////////////////////
    /// Timers
    ////////////////////
    private float timerBola;
    private float timerDinheiro;
    private float timerBomba;

    ////////////////////
    /// Variáveis
    ////////////////////
    private NetworkObject bolaAtual;
    private bool encerrado;

    // Os ataques rodam só no host, e só enquanto houver algum jogador vivo
    protected override void Update()
    {
        base.Update();

        if (!CanRunAI || encerrado) return;

        // Fase 1
        Ataque1();

        // Fase 2
        if (health <= 75)
        {
            Ataque2();
        }

        // Fase 3
        if (health <= 50)
        {
            Ataque3();
        }

        if (health <= 1)
        {
            Derrotado();
        }
    }

    // O "respirar" do boss é só visual, então roda em todos os clientes
    public override void Render()
    {
        base.Render();
        IdleBoss();
    }

    void Derrotado()
    {
        encerrado = true;

        // Só o host troca de cena; os clientes acompanham.
        // Requer um NetworkSceneManager (ex.: NetworkSceneManagerDefault) no Runner.
        Runner.LoadScene(SceneRef.FromIndex(0));
    }

    ////////////////////
    // ATAQUE 1 - BOLA
    ///////////////////
    void Ataque1()
    {
        timerBola += Time.deltaTime;

        if (timerBola >= intervaloBola && bolaAtual == null)
        {
            timerBola = 0;

            alturaAtaque = target.position.y;
            Vector3 posicaoSpawn = new Vector3(distanciaDireita, alturaAtaque, 0f);

            bolaAtual = Runner.Spawn(BolaPrefab, posicaoSpawn, Quaternion.identity);
        }

        if (bolaAtual != null)
        {
            bolaAtual.transform.position += Vector3.left * velocidadeBola * Time.deltaTime;

            if (bolaAtual.transform.position.x < -20f)
            {
                Runner.Despawn(bolaAtual);
                bolaAtual = null;
            }
        }
    }

    /////////////////////// /
    // ATAQUE 2 - DINHEIRO
    ///////////////////////
    void Ataque2()
    {
        timerDinheiro += Time.deltaTime;

        if (timerDinheiro >= intervaloDinheiro)
        {
            timerDinheiro = 0;

            Vector3 spawnPos = new Vector3(target.position.x, target.position.y + alturaDinheiro, 0f);
            NetworkObject dinheiro = Runner.Spawn(dinheiroPrefab, spawnPos, Quaternion.identity);

            Rigidbody2D rb = dinheiro.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.linearVelocity = Vector2.down * velocidadeDinheiro;
            }

            StartCoroutine(DespawnDepois(dinheiro, 5f));
        }
    }

    IEnumerator DespawnDepois(NetworkObject obj, float segundos)
    {
        yield return new WaitForSeconds(segundos);

        if (obj != null && Runner != null)
        {
            Runner.Despawn(obj);
        }
    }

    ///////////////////////////
    // ATAQUE 3 - BOMBA
    //////////////////////////
    void Ataque3()
    {
        timerBomba += Time.deltaTime;

        if (timerBomba >= intervaloBomba)
        {
            timerBomba = 0;

            NetworkObject bomba = Runner.Spawn(bombaPrefab, pontoArremesso.position, Quaternion.identity);

            Rigidbody2D rb = bomba.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                float distanciaX = target.position.x - pontoArremesso.position.x;
                rb.linearVelocity = new Vector2(distanciaX * forcaHorizontalBomba, forcaVerticalBomba);
            }

            StartCoroutine(ExplodirBomba(bomba));
        }
    }

    ///////////////////////
    // EXPLOSÃO DA BOMBA (roda só no host)
    ///////////////////////
    IEnumerator ExplodirBomba(NetworkObject bomba)
    {
        if (bomba == null)
            yield break;

        Rigidbody2D rb = bomba.GetComponent<Rigidbody2D>();

        // Espera a bomba pousar no chão
        while (bomba != null)
        {
            if (rb != null &&
                Mathf.Abs(rb.linearVelocity.y) < 0.1f &&
                bomba.transform.position.y <= -0.5f)
            {
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
                rb.bodyType = RigidbodyType2D.Kinematic;
                break;
            }

            yield return null;
        }

        if (bomba == null)
            yield break;

        // Todos os jogadores veem a bomba piscar
        RPC_PiscarBomba(bomba, tempoExplosao);

        yield return new WaitForSeconds(tempoExplosao);

        if (bomba == null)
            yield break;

        // Dano em área: cada jogador atingido perde a própria vida
        // Cada peer tem a sua própria cena de física: a consulta usa a do Runner
        Collider2D[] objetosAtingidos = new Collider2D[32];
        ContactFilter2D filtro = new ContactFilter2D();
        filtro.useTriggers = true;
        int total = Runner.GetPhysicsScene2D().OverlapCircle(bomba.transform.position, raioExplosao, filtro, objetosAtingidos);

        for (int i = 0; i < total; i++)
        {
            Collider2D alvo = objetosAtingidos[i];

            if (alvo.CompareTag("Player"))
            {
                Player p = alvo.GetComponentInParent<Player>();

                if (p != null && p.ReceberDano(danoExplosao))
                {
                    Debug.Log("Jogador tomou " + danoExplosao + " de dano!");
                }
            }
        }

        Runner.Despawn(bomba);
    }

    // Host avisa todos os clientes (incluindo ele mesmo) para piscarem a bomba
    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    void RPC_PiscarBomba(NetworkObject bomba, float duracao)
    {
        if (bomba == null) return;

        SpriteRenderer sr = bomba.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            StartCoroutine(PiscarBomba(sr, duracao));
        }
    }

    IEnumerator PiscarBomba(SpriteRenderer sr, float duracao)
    {
        float tempo = 0f;

        while (tempo < duracao && sr != null)
        {
            tempo += Time.deltaTime;

            // Aumenta a velocidade da piscada conforme o tempo passa
            float progresso = tempo / duracao;
            float velocidadePisca = Mathf.Lerp(2f, 15f, progresso);

            float t = Mathf.PingPong(Time.time * velocidadePisca, 1f);

            sr.color = Color.Lerp(Color.white, Color.red, t);

            yield return null;
        }

        // Fica totalmente vermelha antes da explosão
        if (sr != null)
            sr.color = Color.red;
    }

    //////////////
    // IDLE
    //////////////
    void IdleBoss()
    {
        float escala = 1f + Mathf.Sin(Time.time * 2f) * 0.05f;
        transform.localScale = new Vector3(escala, 2f - escala, 1f);
    }
}