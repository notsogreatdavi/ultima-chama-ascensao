using UnityEngine;

// Câmera de rolagem automática: sobe sozinha, sem seguir o player, e acelera com a altitude.
// A posição lógica (scrollY) anda no passo fixo, junto com a física; o LateUpdate só
// interpola entre os dois últimos passos, como o Rigidbody2D com Interpolate. Assim a câmera
// e os corpos usam o mesmo relógio e não tremem um em relação ao outro.
[DefaultExecutionOrder(-100)]
public class ScrollCamera : MonoBehaviour
{
    public static ScrollCamera Instance { get; private set; }

    // Metade da vista em unidades (tela nativa 240x320 a 16 px por unidade).
    public const float HalfWidth = Bootstrap.ScreenW / 32f;
    public const float HalfHeight = Bootstrap.ScreenH / 32f;
    public const float MetersPerUnit = 2f;
    public const float TopAltitude = 1000f;

    public float startSpeed = 1.5f;
    public float maxSpeed = 2.5f;

    // Velocidade atual da rolagem em unidades por segundo (0 fora do jogo).
    public float Speed { get; private set; }
    public float Altitude => (scrollY - startY) * MetersPerUnit;

    public float Bottom => scrollY - HalfHeight;
    public float Top => scrollY + HalfHeight;
    public float Left => centerX - HalfWidth;
    public float Right => centerX + HalfWidth;

    float centerX, startY, scrollY, prevY;
    float shake;

    void Awake()
    {
        Instance = this;
    }

    // Chamado a cada (re)construção do mundo: a câmera fica fora do Root e sobrevive ao Rebuild.
    public void Begin(Vector2 center)
    {
        centerX = center.x;
        startY = scrollY = prevY = center.y;
        Speed = 0f;
        shake = 0f;
        transform.position = new Vector3(centerX, scrollY, -10f);
    }

    public void Shake(float amount)
    {
        shake = Mathf.Max(shake, amount);
    }

    public bool InView(Vector3 p, float margin)
    {
        return p.x > Left - margin && p.x < Right + margin && p.y > Bottom - margin && p.y < Top + margin;
    }

    // Prende um ponto dentro da vista, com margens laterais e vertical.
    public Vector2 Clamp(Vector2 p, float marginX, float marginBottom, float marginTop)
    {
        p.x = Mathf.Clamp(p.x, Left + marginX, Right - marginX);
        p.y = Mathf.Clamp(p.y, Bottom + marginBottom, Top - marginTop);
        return p;
    }

    void FixedUpdate()
    {
        prevY = scrollY;
        var gm = GameManager.Instance;
        bool playing = gm != null && gm.State == GameState.Playing;
        Speed = playing ? Mathf.Lerp(startSpeed, maxSpeed, Mathf.Clamp01(Altitude / TopAltitude)) * Approach : 0f;
        scrollY += Speed * Time.fixedDeltaTime;

        // Corte duro no topo: uma desaceleração proporcional à distância restante
        // nunca alcançaria o valor exato (a soma para de andar em float quando o
        // passo fica menor que a precisão de 510). Fixa e a vitória dispara.
        float topo = startY + TopAltitude / MetersPerUnit;
        if (scrollY >= topo) scrollY = topo;
    }

    // Últimos 40 m: amacia a rolagem para a chegada ao farol, sem parar antes da hora.
    float Approach => Mathf.Lerp(1f, 0.3f, Mathf.Clamp01((Altitude - (TopAltitude - 40f)) / 40f));

    void LateUpdate()
    {
        float t = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
        float y = Mathf.Lerp(prevY, scrollY, t);

        Vector3 offset = Vector3.zero;
        if (shake > 0f && Time.timeScale > 0f)
        {
            offset = (Vector3)(Random.insideUnitCircle * shake);
            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 2.5f);
        }
        transform.position = new Vector3(centerX, y, -10f) + offset;
    }
}
