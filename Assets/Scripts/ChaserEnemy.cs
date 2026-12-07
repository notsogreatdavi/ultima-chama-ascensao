using UnityEngine;

// Breu comum: desce em senoide. A formação define o deslocamento lateral
// (xOffset) e a fase; a fase igual mantém o grupo alinhado na descida.
public class ChaserEnemy : Enemy
{
    public float fallSpeed = 1.8f;
    public float swayAmp = 1f;
    public float swayFreq = 1.4f;
    public float swayPhase;
    public float xOffset;

    protected override string Variant => "comum";

    // A Velocity() sobrescrita cuida do caminho; o Desired() não é usado.
    protected override Vector2 Desired() => Body;

    protected override Vector2 Velocity(Vector2 pos)
    {
        float sway = swayAmp * Mathf.Sin(swayPhase + Time.time * swayFreq);
        float targetX = TowerBuilder.CenterX + xOffset + sway;

        // No estreitamento, a formação se comprime em vez de esbarrar na parede.
        var corridor = TowerBuilder.CorridorAt(pos.y, BodyRadius);
        targetX = Mathf.Clamp(targetX, corridor.x, corridor.y);

        // Segue o alvo (P) somando metade da derivada da senoide (D) para não oscilar.
        float vx = (targetX - pos.x) * 5f + swayAmp * swayFreq * Mathf.Cos(swayPhase + Time.time * swayFreq) * 0.5f;
        return new Vector2(vx, -fallSpeed);
    }
}
