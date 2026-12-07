using UnityEngine;

// Itens coletáveis. Lumens somem rápido: o jogador arrisca se aproximar dos Breus para pegá-los.
public class Pickup : MonoBehaviour
{
    public enum Kind { Lumen, Vela, Brasa }

    const float LumenLifetime = 6f;
    const float VelaLifetime = 9f;
    const float BrasaLifetime = 10f;

    Kind kind;
    float life, maxLife;
    SpriteRenderer sr;
    Vector3 basePos;

    public static void Spawn(Kind kind, Vector3 pos)
    {
        var go = Bootstrap.NewObject(kind.ToString());
        go.transform.position = pos;

        var sr = go.AddComponent<SpriteRenderer>();
        SpriteFactory.UseUnlit(sr);
        // Acima da escuridão e dos efeitos: o item brilha no escuro.
        sr.sortingOrder = Fx.Order + 10;
        string clip = kind == Kind.Lumen ? "itens/lumen" : kind == Kind.Vela ? "itens/vela" : "itens/brasa";
        go.AddComponent<SpriteAnimator>().Play(clip);

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.45f;

        if (kind == Kind.Lumen)
            LightRig.AddGlow(go.transform, new Color(0.25f, 0.9f, 1f), 1.4f, 0.6f);
        else if (kind == Kind.Vela)
            LightRig.AddGlow(go.transform, new Color(1f, 0.7f, 0.35f), 2f, 0.8f);
        else
            LightRig.AddGlow(go.transform, new Color(1f, 0.5f, 0.2f), 1.8f, 0.7f);

        var p = go.AddComponent<Pickup>();
        p.kind = kind;
        p.sr = sr;
        p.basePos = pos;
        p.maxLife = kind == Kind.Lumen ? LumenLifetime : kind == Kind.Vela ? VelaLifetime : BrasaLifetime;
    }

    void Update()
    {
        life += Time.deltaTime;
        transform.position = basePos + Vector3.up * (Mathf.Round(Mathf.Sin(life * 5f) * 1.5f) / 16f);

        // Pisca nos últimos 2 segundos avisando que vai sumir.
        float left = maxLife - life;
        sr.enabled = left > 2f || Mathf.Repeat(life * 8f, 1f) > 0.5f;
        // Fica parado no mundo; com a rolagem, desce na tela e some ao sair por baixo.
        var cam = ScrollCamera.Instance;
        if (left <= 0f || (cam != null && transform.position.y < cam.Bottom - 1f)) Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        var player = other.GetComponent<PlayerController>();
        if (player == null || !player.Alive) return;

        if (kind == Kind.Lumen)
        {
            GameManager.Instance.OnGemCollected(transform.position);
            player.Happy();
            Fx.Play("itens/impacto", transform.position);
        }
        else if (kind == Kind.Vela)
        {
            player.Heal();
            GameManager.Instance.Banner("+1 CHAMA");
        }
        else
        {
            player.GrantTripleShot(8f);
            GameManager.Instance.Banner("BRASA! TIRO TRIPLO");
        }
        Destroy(gameObject);
    }
}
