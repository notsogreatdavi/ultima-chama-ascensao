using System.Collections;
using UnityEngine;

// Pavio, a chaminha: move, solta Faísca, dá Sopro (dash) e Labareda (custa vida).
// Escolhe a animação e a expressão do rosto conforme o que acontece.
public class PlayerController : MonoBehaviour
{
    public const int MaxHp = 5;

    public float speed = 6f;
    public float fireRate = 0.16f;
    public float dashSpeed = 18f;
    public float dashTime = 0.15f;
    public float dashCooldown = 0.8f;
    public float novaCooldown = 3f;
    // Invulnerabilidade piscando ao reacender: o jogador precisa de tempo para
    // se orientar com os Breus já em cima da base da tela.
    public float respawnInvulnTime = 2.5f;
    // Tempo apagado antes de reacender.
    public const float RespawnDelay = 1f;

    // Centro do corpo da chama em relação ao pivô do sprite.
    public static readonly Vector3 BodyOffset = new Vector3(0f, -0.3f, 0f);
    public const float HitRadius = 0.4f;
    public const int SortingOrder = 1100;

    // Margens da vista para o pivô (o sprite tem 2x2 unidades; o corpo fica abaixo do pivô).
    const float MarginX = 0.6f;
    const float MarginBottom = 0.8f;
    const float MarginTop = 1.2f;

    public int Hp { get; private set; } = MaxHp;
    public bool Alive => Hp > 0;
    // true entre o golpe e o reacender: apagado, sem controle e sem colisão.
    public bool Down { get; private set; }
    public float NovaCooldownLeft => novaTimer;
    public bool CanNova => Alive && Hp > 1 && novaTimer <= 0f;
    public float SoproPronto01 => 1f - Mathf.Clamp01(dashCdTimer / dashCooldown);
    public Vector3 Body => transform.position + BodyOffset;
    // Brasa coletada: Faísca sai em trio enquanto durar.
    public bool Triple => tripleTimer > 0f;
    public float TripleLeft => tripleTimer;

    Rigidbody2D rb;
    SpriteRenderer sr;
    SpriteAnimator anim;

    Vector2 moveInput;
    Vector2 dashDir;
    Vector2 facing = Vector2.right;
    float fireTimer, dashTimer, dashCdTimer, novaTimer, invulnTimer;
    float tripleTimer;
    float hurtFace, angryFace, happyFace, blinkTimer, shootAnim, squash;
    float nextBlink = 3f;

    public static PlayerController Create(Vector3 pos)
    {
        var go = Bootstrap.NewObject("Pavio");
        go.transform.position = pos;

        // Camada própria: o Bootstrap ignora a colisão entre Pavio e Breu.
        int layer = LayerMask.NameToLayer("Pavio");
        if (layer >= 0) go.layer = layer;

        var sr = go.AddComponent<SpriteRenderer>();
        SpriteFactory.UseUnlit(sr);
        sr.sortingOrder = SortingOrder;
        go.AddComponent<SpriteAnimator>();

        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var col = go.AddComponent<CircleCollider2D>();
        col.radius = HitRadius;
        col.offset = BodyOffset;
        // Sem atrito: encostado na parede, Pavio continua subindo junto com a rolagem.
        col.sharedMaterial = new PhysicsMaterial2D("Pavio") { friction = 0f, bounciness = 0f };
        return go.AddComponent<PlayerController>();
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<SpriteAnimator>();
        anim.Play("pavio/idle_normal");
    }

    void Update()
    {
        if (!Alive || Down) return;

        var gm = GameManager.Instance;
        bool playing = gm != null && gm.State == GameState.Playing;
        float dt = Time.deltaTime;

        fireTimer -= dt;
        dashTimer -= dt;
        dashCdTimer -= dt;
        novaTimer -= dt;
        invulnTimer -= dt;
        tripleTimer = Mathf.Max(0f, tripleTimer - dt);
        hurtFace -= dt;
        angryFace -= dt;
        happyFace -= dt;
        shootAnim -= dt;
        blinkTimer -= dt;
        nextBlink -= dt;
        if (nextBlink <= 0f)
        {
            blinkTimer = 0.15f;
            nextBlink = Random.Range(3f, 5f);
        }

        moveInput = playing ? Inp.Move() : Vector2.zero;

        if (playing)
        {
            // Faísca sempre para cima, como num shmup vertical. Com a Brasa, um trio.
            if (Inp.Fire() && fireTimer <= 0f)
            {
                fireTimer = fireRate;
                shootAnim = 0.12f;
                angryFace = 0.25f;
                squash = 0.18f;
                Vector3 at = Body + Vector3.up * 0.5f;
                if (Triple)
                {
                    Projectile.Spawn(at, Vector2.up);
                    Projectile.Spawn(at, Quaternion.Euler(0f, 0f, 12f) * Vector2.up);
                    Projectile.Spawn(at, Quaternion.Euler(0f, 0f, -12f) * Vector2.up);
                }
                else Projectile.Spawn(at, Vector2.up);
            }

            // Sopro na direção do movimento; parado, sopra para cima.
            if (Inp.Dash() && dashCdTimer <= 0f)
            {
                dashDir = moveInput.sqrMagnitude > 0.01f ? moveInput.normalized : Vector2.up;
                dashTimer = dashTime;
                dashCdTimer = dashCooldown;
                angryFace = 0.25f;
                Fx.Play("itens/fumaca", transform.position + new Vector3(0f, -0.6f, 0f), 1f, false, 500);
            }

            if (Inp.Nova()) TryNova();
        }

        if (moveInput.sqrMagnitude > 0.01f) facing = moveInput;
        if (dashTimer > 0f) facing = dashDir;

        UpdateVisual();
    }

    string Expression()
    {
        if (hurtFace > 0f) return "dano";
        if (angryFace > 0f) return "bravo";
        if (happyFace > 0f) return "feliz";
        if (Hp == 1) return "medo";
        if (blinkTimer > 0f) return "piscando";
        return "normal";
    }

    void UpdateVisual()
    {
        var gm = GameManager.Instance;
        string prefix = gm != null && gm.Multiplier >= 4 ? "azul_" : "";
        string key;
        if (hurtFace > 0.1f) key = "hurt";
        else if (dashTimer > 0f) key = "dash";
        else if (shootAnim > 0f) key = "shoot";
        else if (moveInput.sqrMagnitude > 0.01f) key = "run_" + Expression();
        else key = "idle_" + Expression();
        anim.Play("pavio/" + prefix + key, true, false, true);

        // Sprites desenhados virados para a direita.
        if (Mathf.Abs(facing.x) > 0.05f) sr.flipX = facing.x < 0f;

        // Achatar e voltar esticando (squash and stretch).
        squash = Mathf.MoveTowards(squash, 0f, Time.deltaTime * 1.2f);
        transform.localScale = new Vector3(1f + squash, 1f - squash, 1f);

        // Pisca durante a invulnerabilidade.
        sr.enabled = invulnTimer <= 0f || Mathf.Repeat(Time.time * 12f, 1f) > 0.4f;
    }

    void FixedUpdate()
    {
        if (!Alive || Down)
        {
            rb.SetVelocity(Vector2.zero);
            return;
        }

        Vector2 v = dashTimer > 0f ? dashDir * dashSpeed : moveInput * speed;

        // Acompanha a rolagem e só depois prende à vista. A câmera roda antes no passo fixo
        // (DefaultExecutionOrder), então os limites já são os do fim deste passo.
        var cam = ScrollCamera.Instance;
        if (cam != null)
        {
            v.y += cam.Speed;
            float dt = Time.fixedDeltaTime;
            Vector2 next = cam.Clamp(rb.position + v * dt, MarginX, MarginBottom, MarginTop);
            v = (next - rb.position) / dt;
        }
        rb.SetVelocity(v);
    }

    // Labareda: bomba de tela inteira, dissolve todos os Breus e projéteis à vista.
    // Consome 1 chama (e a luz diminui).
    void TryNova()
    {
        if (!CanNova) return;

        Hp--;
        novaTimer = novaCooldown;
        invulnTimer = 0.5f;
        angryFace = 0.5f;
        squash = -0.25f;

        int killed = 0;
        var cam = ScrollCamera.Instance;
        for (int i = Enemy.All.Count - 1; i >= 0; i--)
        {
            var e = Enemy.All[i];
            if (cam != null && cam.InView(e.transform.position, 0f))
            {
                e.Die();
                killed++;
            }
        }
        EnemyProjectile.ClearAll();

        // O anel do sprite chega a ~2,9 unidades de raio; escala para varrer a tela inteira.
        Fx.Play("itens/labareda", cam != null ? cam.transform.position : Body, 4f);
        cam?.Shake(0.45f);
        GameManager.Instance.OnNova(killed);
    }

    public void Heal()
    {
        Hp = Mathf.Min(MaxHp, Hp + 1);
        happyFace = 0.8f;
        Fx.Play("itens/impacto", Body, 1.5f);
    }

    public void Happy()
    {
        happyFace = 0.6f;
    }

    // Brasa: tiro triplo por alguns segundos.
    public void GrantTripleShot(float time)
    {
        tripleTimer = Mathf.Max(tripleTimer, time);
        happyFace = 0.6f;
    }

    // Golpe de Breu (contato) ou de projétil. O golpe apaga Pavio (a regra do 1942:
    // ao ser atingido, morre), limpa os projéteis inimigos e reacende na base da
    // tela. Devolve false se Pavio estava invulnerável.
    public bool TakeHit()
    {
        if (!Alive || Down || invulnTimer > 0f || dashTimer > 0f) return false;
        if (GameManager.Instance.State != GameState.Playing) return false;

        Hp--;
        hurtFace = 0.3f;
        ScrollCamera.Instance?.Shake(0.35f);
        Fx.Play("itens/impacto", Body, 2f);

        // Apaga: sem controle e sem colisão enquanto a animação de morte roda.
        Down = true;
        GetComponent<Collider2D>().enabled = false;
        sr.enabled = true;
        transform.localScale = Vector3.one;
        anim.Play("pavio/death", false, true);
        Fx.Play("itens/fumaca", Body + Vector3.up * 0.5f, 1.5f, false);

        // A tela limpa os tiros: Pavio volta com espaço para respirar.
        EnemyProjectile.ClearAll();

        GameManager.Instance.OnPlayerHit();

        if (Hp <= 0) GameManager.Instance.OnPlayerDied();
        else StartCoroutine(Respawn());
        return true;
    }

    // Reacender: Pavio volta como chama na base da tela, piscando invulnerável.
    IEnumerator Respawn()
    {
        yield return new WaitForSeconds(RespawnDelay);

        Down = false;
        var cam = ScrollCamera.Instance;
        Vector2 pos = transform.position;
        if (cam != null)
        {
            pos.y = cam.Bottom + MarginBottom;
            var corridor = TowerBuilder.CorridorAt(pos.y, MarginX);
            pos.x = Mathf.Clamp(pos.x, corridor.x, corridor.y);
        }

        // Teleporte sem rastro da interpolação (mesma técnica do Enemy.Revive).
        rb.interpolation = RigidbodyInterpolation2D.None;
        rb.position = pos;
        transform.position = pos;
        rb.SetVelocity(Vector2.zero);
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        GetComponent<Collider2D>().enabled = true;
        invulnTimer = respawnInvulnTime;
        happyFace = 0.4f;
        Fx.Play("itens/impacto", Body, 1.2f);
        GameManager.Instance.Banner("CHAMA REACENDIDA");
    }
}
