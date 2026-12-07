using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Base dos Breus. Subclasses definem para onde querem ir (Desired) e sua aparência;
// a base cuida de desviar de paredes, dano, dissolver ao morrer, drops e de sumir
// quando sai por baixo da tela. Morrer ou escapar devolve o Breu ao pool do
// FormationSpawner (owner) em vez de destruí-lo.
public abstract class Enemy : MonoBehaviour
{
    public static readonly List<Enemy> All = new List<Enemy>();

    public const int SortingOrder = 1000;
    // Distância abaixo da borda inferior em que o Breu é dado como escapado.
    const float EscapeMargin = 1.5f;

    public float speed = 2.5f;
    public int hp = 1;
    public int scoreValue = 5;

    protected PlayerController player;
    protected Rigidbody2D rb;
    protected SpriteAnimator anim;
    SpriteAnimator eyes;
    SpriteRenderer eyesSr;
    protected float boost = 1f;
    protected SpriteRenderer sr;
    Vector2 knockback;
    float hurtTimer;
    bool dead;

    // Dono do pool: quem empresta este Breu e o recebe de volta.
    internal FormationSpawner owner;
    // Formação principal a que este Breu pertence (para o bônus de formação completa).
    internal FormationSpawner.FormationGroup group;

    static readonly RaycastHit2D[] hits = new RaycastHit2D[8];
    static readonly float[] steerAngles = { 0f, 35f, -35f, 70f, -70f, 110f, -110f };

    // Prefixo dos clipes em Resources/Sprites/breus (comum, cacadora, brutamontes).
    protected abstract string Variant { get; }
    protected virtual float BodyRadius => 0.5f;
    protected virtual Vector2 BodyOffset => new Vector2(0f, -0.15f);
    // Enquanto true, a base não volta para a animação de flutuar.
    protected virtual bool Busy => false;

    // Para onde o Breu quer ir (posição no mundo).
    protected abstract Vector2 Desired();

    public Vector3 Body => transform.position + (Vector3)BodyOffset;

    public static T Create<T>(Vector3 pos, PlayerController target, float speed, int hp) where T : Enemy
    {
        var go = Bootstrap.NewObject(typeof(T).Name);
        go.transform.position = pos;

        // Pavio e Breu se atravessam (camadas ignoradas no Bootstrap): o contato
        // dá dano por distância no Update, e um Breu descendo não espreme Pavio
        // contra a borda de baixo da tela.
        int layer = LayerMask.NameToLayer("Breu");
        if (layer >= 0) go.layer = layer;

        go.AddComponent<SpriteRenderer>().sortingOrder = SortingOrder;
        go.AddComponent<SpriteAnimator>();

        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.mass = 0.5f;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        var col = go.AddComponent<CircleCollider2D>();
        var e = go.AddComponent<T>();
        col.radius = e.BodyRadius;
        col.offset = e.BodyOffset;
        e.player = target;
        e.speed = speed;
        e.hp = hp;
        return e;
    }

    // Reacende um Breu do pool: mesmo papel do Create, sem criar objeto novo.
    // (O pool guarda fila por tipo exato, então o colisor já tem o raio certo.)
    public void Revive(Vector3 pos, PlayerController target, float speed, int hp)
    {
        gameObject.SetActive(true);
        dead = false;
        hurtTimer = 0f;
        knockback = Vector2.zero;
        boost = 1f;
        player = target;
        this.speed = speed;
        this.hp = hp;
        group = null;

        // Teleporte sem deixar rastro da interpolação da posição antiga.
        rb.simulated = true;
        rb.interpolation = RigidbodyInterpolation2D.None;
        rb.position = pos;
        transform.position = pos;
        rb.SetVelocity(Vector2.zero);
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        GetComponent<Collider2D>().enabled = true;
        sr.enabled = true;
        ResetState();
        PlayAnim("_float", true, true);
    }

    // Estado das subclasses ao sair do pool (estágios, timers, cor).
    protected virtual void ResetState() { }

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<SpriteAnimator>();

        // Olhos em uma camada própria, acima da escuridão: brilham no escuro.
        var eyesGo = new GameObject("Olhos");
        eyesGo.transform.SetParent(transform, false);
        eyesSr = eyesGo.AddComponent<SpriteRenderer>();
        eyesSr.sortingOrder = Bootstrap.GlowOrder;
        SpriteFactory.UseUnlit(eyesSr);
        eyes = eyesGo.AddComponent<SpriteAnimator>();
    }

    protected virtual void Start()
    {
        PlayAnim("_float", true, false);
    }

    // Toca o clipe do corpo e o dos olhos juntos (ex.: "_float", "_hurt").
    protected void PlayAnim(string suffix, bool loop, bool restart)
    {
        string key = "breus/" + Variant + suffix;
        if (!restart && anim.Current == key) return;
        anim.Play(key, loop, restart);
        eyes.Play(key + "_olhos", loop, true);
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    protected bool Dead => dead;
    protected static bool Playing => GameManager.Instance != null && GameManager.Instance.State == GameState.Playing;

    protected virtual void Update()
    {
        if (dead) return;
        hurtTimer -= Time.deltaTime;
        if (hurtTimer <= 0f && !Busy) PlayAnim("_float", true, false);
        if (player != null) sr.flipX = player.transform.position.x < transform.position.x;
        eyesSr.flipX = sr.flipX;

        var cam = ScrollCamera.Instance;
        if (cam != null && Body.y < cam.Bottom - EscapeMargin)
        {
            Escape();
            return;
        }

        // Contato com Pavio, pelas posições desenhadas (o que se vê é o que acerta).
        if (player != null && player.Alive && !player.Down && Playing)
        {
            float r = BodyRadius * 0.8f + PlayerController.HitRadius * 0.8f;
            if (((Vector2)(player.Body - Body)).sqrMagnitude < r * r) player.TakeHit();
        }
    }

    void FixedUpdate()
    {
        if (dead || player == null || !Playing || !player.Alive)
        {
            rb.SetVelocity(Vector2.zero);
            return;
        }

        rb.SetVelocity(Velocity(rb.position + BodyOffset) + knockback);
        knockback = Vector2.MoveTowards(knockback, Vector2.zero, 30f * Time.fixedDeltaTime);
    }

    // Velocidade de cada passo. Padrão: ir até Desired() desviando de paredes.
    // Subclasses podem trocar (ex.: pairar acompanhando a rolagem da câmera).
    protected virtual Vector2 Velocity(Vector2 pos)
    {
        Vector2 dir = Desired() - pos;
        if (dir.sqrMagnitude > 0.0001f) dir = Steer(pos, dir.normalized);
        return dir * speed * boost;
    }

    // Volta ao pool sem morrer (vitória: o farol afugenta os Breus restantes).
    public void Despawn()
    {
        if (!dead) Escape();
    }

    // Saiu por baixo da tela sem morrer: volta ao pool sem recompensa e o
    // jogador perde o Calor. (O OnDisable tira o Breu de All quando o objeto desativa.)
    void Escape()
    {
        dead = true;
        group?.OnEscape();
        group = null;
        GameManager.Instance.OnEnemyEscaped();
        if (owner != null) owner.Return(this);
        else Destroy(gameObject);
    }

    // Desvio de obstáculos: testa ângulos ao redor da direção desejada até achar caminho livre.
    Vector2 Steer(Vector2 pos, Vector2 dir)
    {
        var filter = ContactFilter2D.noFilter;
        foreach (float angle in steerAngles)
        {
            Vector2 d = Quaternion.Euler(0f, 0f, angle) * dir;
            if (!WallAhead(pos, d, filter)) return d;
        }
        return dir;
    }

    bool WallAhead(Vector2 pos, Vector2 dir, ContactFilter2D filter)
    {
        int count = Physics2D.CircleCast(pos, BodyRadius * 0.8f, dir, filter, hits, 1.2f);
        for (int i = 0; i < count; i++)
        {
            if (hits[i].collider.IsWall()) return true;
        }
        return false;
    }

    public void Knockback(Vector2 force)
    {
        knockback = force;
    }

    public void Hit(int damage)
    {
        if (dead) return;
        hp -= damage;
        hurtTimer = 0.17f;
        PlayAnim("_hurt", false, true);
        if (player != null) Knockback(((Vector2)(Body - player.Body)).normalized * 5f);
        if (hp <= 0) Die();
    }

    public void Die()
    {
        if (dead) return;
        dead = true;
        All.Remove(this);
        group?.OnDeath(this);
        group = null;

        GetComponent<Collider2D>().enabled = false;
        rb.SetVelocity(Vector2.zero);
        rb.simulated = false;

        string key = "breus/" + Variant + "_dissolve";
        PlayAnim("_dissolve", false, true);
        ScrollCamera.Instance?.Shake(0.08f);
        GameManager.Instance.OnEnemyKilled(scoreValue);

        // Recompensa: Lumen sempre, Vela às vezes, Brasa raramente.
        Pickup.Spawn(Pickup.Kind.Lumen, Body);
        if (Random.value < 0.07f) Pickup.Spawn(Pickup.Kind.Vela, Body + new Vector3(0.6f, 0.3f, 0f));
        else if (Random.value < 0.04f) Pickup.Spawn(Pickup.Kind.Brasa, Body + new Vector3(-0.6f, 0.3f, 0f));

        StartCoroutine(Dissolve(key));
    }

    // Dissolve e devolve ao pool quando o corpo termina de apagar.
    IEnumerator Dissolve(string key)
    {
        yield return new WaitForSeconds(SpriteFactory.Duration(key) + 0.05f);
        if (owner != null) owner.Return(this);
        else Destroy(gameObject);
    }
}
