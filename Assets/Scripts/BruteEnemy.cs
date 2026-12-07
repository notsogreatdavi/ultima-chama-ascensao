using UnityEngine;

// Brutamontes: tanque lento que desce perseguindo Pavio na horizontal.
public class BruteEnemy : Enemy
{
    protected override string Variant => "brutamontes";
    protected override float BodyRadius => 0.85f;
    protected override Vector2 BodyOffset => new Vector2(0f, -0.2f);

    protected override void Start()
    {
        base.Start();
        scoreValue = 20;
    }

    protected override Vector2 Desired()
    {
        return new Vector2(player.Body.x, Body.y - 4f);
    }
}
