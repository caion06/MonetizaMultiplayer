using Fusion;
using UnityEngine;

public enum PlayerButton
{
    Jump = 0,
    Fire = 1
}

// Dados que cada jogador envia a cada tick
public struct PlayerInputData : INetworkInput
{
    public float horizontal;
    public NetworkButtons buttons;
}

public class Player : NetworkBehaviour
{
    [Header("Movimento")]
    public float speed = 5f;
    public float jumpforce = 600f;

    [Header("Tiro")]
    public NetworkPrefabRef bulletPrefab;
    public Transform shootSpwner;
    public float firerate = 0.2f;

    [Header("Invulnerabilidade")]
    public float invulnerableTime = 3f;

    [Header("Empurrão ao levar dano")]
    // Tempo em que o teclado não controla o movimento horizontal, para o empurrão funcionar
    public float knockbackTime = 0.2f;

    // Estado sincronizado (cada instancia tem o seu proprio valor)
    [Networked] public int vida { get; set; }
    // Vaga do jogador (0 = Jogador 1, 1 = Jogador 2): define qual grupo de penas da tela é dele
    [Networked] public int vaga { get; set; }
    [Networked] public NetworkBool isdead { get; set; }
    [Networked] private NetworkBool facerigth { get; set; }
    [Networked] private NetworkButtons buttonsPrevious { get; set; }
    [Networked] private TickTimer fireCooldown { get; set; }
    [Networked] private TickTimer invulnerableTimer { get; set; }
    [Networked] private TickTimer knockbackTimer { get; set; }

    // Parâmetros da animação, sincronizados para TODOS os jogadores.
    // O host calcula; cada computador (inclusive o dono do personagem) aplica no próprio Animator.
    [Networked] private float animSpeed { get; set; }
    [Networked] private NetworkBool animJump { get; set; }
    [Networked] private NetworkBool animRunGun { get; set; }
    [Networked] private int shootCount { get; set; }
    private int lastShootCount;

    private Animator anim;
    private Rigidbody2D rb2d;
    private Transform groundcheck;
    private SpriteRenderer[] renderers;
    private SpriteRenderer sprite;
    private bool onground;
    private bool derrotaMostrada;
    private bool avisouVidaUI;
    private float proximoLog; // diagnóstico temporário

    void Awake()
    {
        rb2d = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        groundcheck = transform.Find("GroundCheck");
        renderers = GetComponentsInChildren<SpriteRenderer>(true);
        sprite = GetComponent<SpriteRenderer>();
    }

    public override void Spawned()
    {
        lastShootCount = shootCount;
        Debug.Log($"[Player] '{name}' apareceu em {transform.position} (dono local={Object.HasInputAuthority})");

        // Valores iniciais definidos apenas por quem tem autoridade
        if (Object.HasStateAuthority)
        {
            vida = 3;
            isdead = false;
            facerigth = true;
        }
    }
    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        Debug.Log($"[Player] despawned em {gameObject.scene.name}\n{System.Environment.StackTrace}");
    }

    // Substitui Update + FixedUpdate: roda a cada tick de rede
    public override void FixedUpdateNetwork()
    {
        // Só o host simula o personagem: ele recebe o input de todos os jogadores.
        // Os clientes apenas enviam o teclado e recebem posição/animação prontas.
        if (!Object.HasStateAuthority) return;

        if (isdead) return;
        if (!GetInput(out PlayerInputData input)) return;

        float h = input.horizontal;
        bool jumpReleased = input.buttons.WasReleased(buttonsPrevious, PlayerButton.Jump);
        bool jumpPressed = input.buttons.WasPressed(buttonsPrevious, PlayerButton.Jump);
        buttonsPrevious = input.buttons;

        // true enquanto o personagem está sendo empurrado por um dano
        bool emKnockback = !knockbackTimer.ExpiredOrNotRunning(Runner);

        // --- Chao / pulo (mantido como no original: pula ao soltar o botao) ---
        onground = Runner.GetPhysicsScene2D().Linecast(transform.position, groundcheck.position,
                                                       1 << LayerMask.NameToLayer("layerFloor")).collider != null;
        if (onground)
        {
            animJump = false;
        }

        if (jumpReleased && onground)
        {
            animJump = true;
            rb2d.AddForce(Vector2.up * jumpforce);
        }
        else if (jumpPressed && rb2d.linearVelocity.y > 0)
        {
            rb2d.linearVelocity = new Vector2(rb2d.linearVelocity.x, rb2d.linearVelocity.y * 0.5f);
        }

        // --- Movimento e direcao ---
        animSpeed = Mathf.Abs(h);

        // Durante o empurrão o teclado não sobrescreve a velocidade horizontal
        if (!emKnockback)
        {
            rb2d.linearVelocity = new Vector2(h * speed, rb2d.linearVelocity.y);
        }

        if (h > 0) facerigth = true;
        else if (h < 0) facerigth = false;
        ApplyFacing();

        // --- Tiro ---
        bool shot = false;
        if (input.buttons.IsSet(PlayerButton.Fire) && fireCooldown.ExpiredOrNotRunning(Runner))
        {
            fireCooldown = TickTimer.CreateFromSeconds(Runner, firerate);
            Quaternion rot = facerigth ? shootSpwner.rotation : Quaternion.Euler(0, 0, 180);
            Runner.Spawn(bulletPrefab, shootSpwner.position, rot);
            shot = true;
        }

        if (shot)
        {
            if (h != 0) animRunGun = true;
            else shootCount++; // dispara o gatilho "Shoot" em todos os jogadores
        }
        else
        {
            animRunGun = false;
        }
    }

    // Roda a cada frame em todos os clientes: so visual
    public override void Render()
    {
        ApplyFacing();

        // DIAGNÓSTICO TEMPORÁRIO (apague este bloco depois): a cada 2 s mostra onde o personagem está
        if (Object.HasInputAuthority && Time.time >= proximoLog)
        {
            proximoLog = Time.time + 2f;
            Camera cam = Camera.main;
            Debug.Log($"[DIAG] pos={transform.position} noChao={onground} " +
                      $"sprite={(sprite != null ? sprite.enabled + " ordem=" + sprite.sortingOrder + " camada=" + sprite.sortingLayerName : "sem SpriteRenderer na raiz")} " +
                      $"camera={(cam != null ? cam.transform.position.ToString() : "nenhuma")}");
        }

        // Animação: igual para todos, inclusive para o dono do personagem
        anim.SetFloat("speed", animSpeed);
        anim.SetBool("IsJump", animJump);
        anim.SetBool("IsRunGun", animRunGun);
        if (shootCount != lastShootCount)
        {
            lastShootCount = shootCount;
            anim.SetTrigger("Shoot");
        }

        // Penas de vida (UI da cena): cada personagem atualiza o grupo da sua vaga
        if (VidaUI.Instance != null)
        {
            VidaUI.Instance.Atualizar(vaga, vida);
        }
        else if (!avisouVidaUI)
        {
            avisouVidaUI = true;
            Debug.LogWarning("[Player] Não achei o VidaUI na cena: adicione o componente VidaUI ao Canvas desta fase.");
        }

        //foreach (var sr in renderers)
        //{
        //    sr.enabled = !isdead;
        //}

        // Transparência enquanto este jogador está invulnerável
        if (sprite != null)
        {
            Color c = sprite.color;
            c.a = IsInvulnerable ? 0.5f : 1f;
            sprite.color = c;
        }

        // Tela de derrota aparece so para o dono deste personagem
        if (isdead && !derrotaMostrada && Object.HasInputAuthority)
        {
            derrotaMostrada = true;
            if (DerrotaUI.Instance != null) DerrotaUI.Instance.Show();
        }
    }

    private void ApplyFacing()
    {
        Vector3 s = transform.localScale;
        s.x = Mathf.Abs(s.x) * (facerigth ? 1f : -1f);
        transform.localScale = s;
    }

    // --- Dano e moedas: somente a autoridade de estado decide ---
    void OnCollisionEnter2D(Collision2D col)
    {
        TakeHit(col.gameObject);
        CollectCoin(col.gameObject);
    }

    void OnTriggerEnter2D(Collider2D col)
    {
        TakeHit(col.gameObject);
        CollectCoin(col.gameObject);
    }

    private void TakeHit(GameObject other)
    {
        if (Object == null || !Object.HasStateAuthority) return;
        if (isdead || !other.CompareTag("inimigo")) return;

        if (ReceberDano(1) && !isdead)
        {
            knockbackTimer = TickTimer.CreateFromSeconds(Runner, knockbackTime);
            rb2d.linearVelocity = Vector2.zero;
            rb2d.AddForce(new Vector2(facerigth ? -14f : 14f, 12f), ForceMode2D.Impulse);
        }
    }

    private void CollectCoin(GameObject other)
    {
        if (Object == null || !Object.HasStateAuthority) return;
        if (!other.CompareTag("coin")) return;

        NetworkObject moeda = other.GetComponent<NetworkObject>();

        // Sem NetworkObject, ou já despawnada por outro jogador no mesmo tick
        if (moeda == null || !moeda.IsValid) return;

        Runner.Despawn(moeda);
    }

    // true enquanto este jogador (e só ele) está invulnerável
    private bool IsInvulnerable =>
        Runner != null && !invulnerableTimer.ExpiredOrNotRunning(Runner);

    // Chamado por outros scripts (ex.: Dano). Só a autoridade de estado aplica.
    // Retorna true se o dano foi realmente aplicado.
    public bool ReceberDano(int quantidade)
    {
        if (Object == null || !Object.HasStateAuthority) return false;
        if (isdead || IsInvulnerable) return false;

        vida -= quantidade;

        if (vida <= 0)
        {
            vida = 0;
            isdead = true;
            rb2d.linearVelocity = Vector2.zero;
        }
        else
        {
            invulnerableTimer = TickTimer.CreateFromSeconds(Runner, invulnerableTime);
        }

        return true;
    }

    // Reiniciar a fase: o jogador pede (inclusive o que morreu), mas só o host recarrega
    // a cena atual, e todos os jogadores acompanham.
    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    public void RPC_PedirReinicio()
    {
        // O PlayerSpawner da fase sabe qual cena recarregar
        foreach (PlayerSpawner s in FindObjectsByType<PlayerSpawner>(FindObjectsSortMode.None))
        {
            if (s.Runner == Runner)
            {
                s.ReiniciarFase();
                return;
            }
        }
    }

    public void ClickSairDoJogo()
    {
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}