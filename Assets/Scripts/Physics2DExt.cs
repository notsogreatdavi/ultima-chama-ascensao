using UnityEngine;
using UnityEngine.Tilemaps;

// Compatibilidade: Unity 6 renomeou velocity para linearVelocity.
public static class Physics2DExt
{
    // Parede do cenário. Pelo componente, e não pelo tipo do colisor: com um CompositeCollider2D
    // juntando o Tilemap, quem aparece no contato é o Composite, no mesmo objeto do TilemapCollider2D.
    public static bool IsWall(this Collider2D c)
    {
        return c != null && c.GetComponent<TilemapCollider2D>() != null;
    }

    public static void SetVelocity(this Rigidbody2D rb, Vector2 v)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }

    public static Vector2 GetVelocity(this Rigidbody2D rb)
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity;
#else
        return rb.velocity;
#endif
    }
}
