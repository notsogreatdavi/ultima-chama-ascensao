using System.Collections.Generic;
using UnityEngine;

// Projétil dos Breus. Brilha acima da escuridão para o jogador ver de longe.
// Some ao acertar Pavio, ao bater em parede ou ao sair da tela.
public class EnemyProjectile : MonoBehaviour
{
    public const float Speed = 5f;
    static readonly Color Tint = new Color(0.75f, 0.45f, 1f);

    // Todos os projéteis vivos: a Labareda e o reacender de Pavio limpam a tela.
    public static readonly List<EnemyProjectile> All = new List<EnemyProjectile>();

    bool done;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    // Explode todos os projéteis da tela (Labareda e reacender de Pavio).
    public static void ClearAll()
    {
        for (int i = All.Count - 1; i >= 0; i--)
        {
            var p = All[i];
            if (p != null && !p.done) p.Explode();
        }
    }

    public static void Spawn(Vector3 pos, Vector2 dir)
    {
        var go = Bootstrap.NewObject("Projetil Breu");
        go.transform.position = pos;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = Bootstrap.GlowOrder + 1;
        sr.color = Tint;
        SpriteFactory.UseUnlit(sr);
        go.AddComponent<SpriteAnimator>().Play("itens/faisca");

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.SetVelocity(dir.normalized * Speed);

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.15f;

        go.AddComponent<EnemyProjectile>();
    }

    void Update()
    {
        var cam = ScrollCamera.Instance;
        if (cam != null && !cam.InView(transform.position, 1f)) Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (done) return;
        var player = other.GetComponent<PlayerController>();
        if (player != null)
        {
            // Invulnerável (Sopro ou recém-atingido): o tiro atravessa.
            if (player.TakeHit()) Explode();
        }
        else if (other.IsWall())
        {
            Explode();
        }
    }

    void Explode()
    {
        done = true;
        Fx.Play("itens/impacto", transform.position, 0.7f);
        Destroy(gameObject);
    }
}
