using UnityEngine;

// Atirador: desce até perto do topo, paira acompanhando a rolagem e atira em Pavio
// mirando onde ele vai estar. Depois de algumas rajadas, desce e sai da tela.
public class ShooterEnemy : Enemy
{
    const float HoverFromTop = 4.5f;
    // Cadência de tiro: o FormationSpawner aperta com a altitude.
    public float fireInterval = 1.4f;
    const int Shots = 3;
    // Fração da previsão usada na mira (1 = mira perfeita no ponto previsto).
    const float Prediction = 0.7f;
    const float SideSpeed = 1.2f;

    enum Stage { Enter, Hover, Leave }

    Stage stage;
    Rigidbody2D playerRb;
    float fireTimer = 0.8f;
    int shots;

    // Arte própria vem na fase de arte; por ora usa o Breu comum com outra cor.
    protected override string Variant => "comum";

    protected override void Start()
    {
        base.Start();
        playerRb = player.GetComponent<Rigidbody2D>();
        sr.color = new Color(1f, 0.7f, 0.95f);
        scoreValue = 10;
    }

    protected override void ResetState()
    {
        stage = Stage.Enter;
        shots = 0;
        fireTimer = 0.8f;
        sr.color = new Color(1f, 0.7f, 0.95f);
        scoreValue = 10;
        playerRb = player.GetComponent<Rigidbody2D>();
    }

    protected override void Update()
    {
        base.Update();
        if (Dead || !Playing || player == null || !player.Alive) return;

        var cam = ScrollCamera.Instance;
        if (stage == Stage.Enter && cam != null && Body.y <= cam.Top - HoverFromTop) stage = Stage.Hover;
        if (stage != Stage.Hover) return;

        fireTimer -= Time.deltaTime;
        if (fireTimer > 0f) return;

        Fire();
        fireTimer = fireInterval;
        if (++shots >= Shots) stage = Stage.Leave;
    }

    // Mira com previsão: estima o tempo de voo e adianta a posição de Pavio pela velocidade dele.
    // A velocidade já inclui a rolagem, porque o tiro voa no mundo e não na tela.
    void Fire()
    {
        Vector2 from = Body;
        Vector2 target = player.Body;
        float flight = Vector2.Distance(from, target) / EnemyProjectile.Speed;
        target += playerRb.GetVelocity() * flight * Prediction;

        Vector2 dir = target - from;
        if (dir.sqrMagnitude < 0.01f) dir = Vector2.down;
        EnemyProjectile.Spawn(from + dir.normalized * 0.5f, dir);
    }

    protected override Vector2 Desired()
    {
        return (Vector2)Body + Vector2.down * 4f;
    }

    protected override Vector2 Velocity(Vector2 pos)
    {
        if (stage != Stage.Hover) return base.Velocity(pos);

        // Paira: sobe junto com a câmera e se alinha devagar com Pavio na horizontal.
        var cam = ScrollCamera.Instance;
        float up = cam != null ? cam.Speed : 0f;
        float dx = Mathf.Clamp(player.Body.x - pos.x, -1f, 1f) * SideSpeed;
        return new Vector2(dx, up);
    }
}
