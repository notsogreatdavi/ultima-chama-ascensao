using UnityEngine;

// Caçadora: entra, para acima de Pavio, mira prevendo para onde ele vai e
// mergulha. Erra o bote e sai por baixo da tela.
public class FlankerEnemy : Enemy
{
    enum Stage { Enter, Aim, Dive }

    const float HoverAbove = 4.2f;
    const float Windup = 0.75f;
    const float DiveSpeed = 8f;
    // Fração da previsão usada na mira (1 = mira perfeita no ponto previsto).
    const float Prediction = 0.6f;
    const float SideSpeed = 3f;

    Stage stage;
    Rigidbody2D playerRb;
    float windup;
    Vector2 diveDir = Vector2.down;

    protected override string Variant => "cacadora";
    protected override bool Busy => stage == Stage.Dive;

    protected override void Start()
    {
        base.Start();
        scoreValue = 10;
        playerRb = player.GetComponent<Rigidbody2D>();
    }

    protected override void ResetState()
    {
        stage = Stage.Enter;
        windup = 0f;
        diveDir = Vector2.down;
        scoreValue = 10;
        playerRb = player.GetComponent<Rigidbody2D>();
    }

    protected override void Update()
    {
        base.Update();
        if (Dead || !Playing || player == null || !player.Alive) return;
        if (stage != Stage.Aim) return;

        windup -= Time.deltaTime;
        if (windup > 0f) return;

        // Prevê o ponto de encontro e mergulha.
        Vector2 target = player.Body;
        float flight = Vector2.Distance(Body, target) / DiveSpeed;
        target += playerRb.GetVelocity() * flight * Prediction;

        Vector2 dir = target - (Vector2)Body;
        diveDir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector2.down;
        stage = Stage.Dive;
        PlayAnim("_lunge", false, true);
    }

    protected override Vector2 Desired()
    {
        if (stage == Stage.Dive) return (Vector2)Body + diveDir * 5f;

        // Alvo de entrada: logo acima de Pavio, sem passar do topo da tela.
        return new Vector2(player.Body.x, HoverPoint());
    }

    protected override Vector2 Velocity(Vector2 pos)
    {
        if (stage == Stage.Enter)
        {
            Vector2 v = base.Velocity(pos);
            if (pos.y <= HoverPoint() + 0.25f)
            {
                stage = Stage.Aim;
                windup = Windup;
            }
            return v;
        }
        if (stage == Stage.Aim)
        {
            // Paira: sobe junto com a câmera para ficar parada na tela,
            // acompanhando devagar a horizontal de Pavio.
            var cam = ScrollCamera.Instance;
            float up = cam != null ? cam.Speed : 0f;
            float dx = Mathf.Clamp(player.Body.x - pos.x, -1f, 1f) * SideSpeed;
            return new Vector2(dx, up);
        }
        return diveDir * DiveSpeed;
    }

    float HoverPoint()
    {
        var cam = ScrollCamera.Instance;
        float y = player.Body.y + HoverAbove;
        return cam != null ? Mathf.Min(y, cam.Top - 1.2f) : y;
    }
}
