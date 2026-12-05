using UnityEngine;

// Breu comum: desce reto pela chaminé. Se não for apagado, escapa por baixo da tela.
public class ChaserEnemy : Enemy
{
    protected override string Variant => "comum";

    protected override Vector2 Desired()
    {
        return (Vector2)Body + Vector2.down * 4f;
    }
}
