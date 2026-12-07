using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Formações de Breus por altitude: mais Breus, mais rápidos, intervalo menor e
// mistura de tipos (Caçadora, Atirador, Brutamontes). Os Breus vêm de um pool
// do próprio mundo: morrer ou escapar devolve ao pool em vez de destruir, e o
// pool morre junto com o mundo no Rebuild.
public class FormationSpawner : MonoBehaviour
{
    public PlayerController player;

    public int Wave { get; private set; }

    readonly Dictionary<System.Type, Queue<Enemy>> pools = new Dictionary<System.Type, Queue<Enemy>>();

    public void Begin()
    {
        StartCoroutine(Run());
    }

    // Dificuldade 0..1 ao longo da subida: 600 m já é o pico.
    static float Difficulty => Mathf.Clamp01(ScrollCamera.Instance.Altitude / 600f);

    IEnumerator Run()
    {
        yield return new WaitForSeconds(1.2f);
        while (player.Alive)
        {
            yield return SpawnFormation();
            yield return new WaitForSeconds(Mathf.Lerp(4.4f, 2.2f, Difficulty));
        }
    }

    IEnumerator SpawnFormation()
    {
        Wave++;
        float t = Difficulty;
        var cam = ScrollCamera.Instance;
        if (cam == null) yield break;

        int size = Mathf.RoundToInt(Mathf.Lerp(3f, 7f, t));
        float fall = Mathf.Lerp(1.6f, 2.6f, t);
        float amp = Mathf.Lerp(0.8f, 1.4f, t);
        float freq = Mathf.Lerp(1.2f, 1.9f, t);
        float phase = Random.value * Mathf.PI * 2f;

        // Padrões: linha, V (ponta na frente) e coluna dupla.
        var slots = new List<Vector2>();
        int pattern = Random.Range(0, 3);
        for (int i = 0; i < size; i++)
        {
            float k = i - (size - 1) / 2f;
            if (pattern == 0) slots.Add(new Vector2(k * 1.6f, 0f));
            else if (pattern == 1) slots.Add(new Vector2(k * 1.5f, -Mathf.Abs(k) * 0.9f));
            else slots.Add(new Vector2((i % 2 == 0 ? -1f : 1f) * 2.2f, -(i / 2) * 0.9f));
        }

        // Aviso na borda superior antes de nascer: o Breu vem do escuro e o
        // jogador precisa de tempo para reagir.
        float minY = 0f;
        foreach (var s in slots) minY = Mathf.Min(minY, s.y);
        float baseY = cam.Top + 0.8f - minY;
        foreach (var s in slots) Warn(cam, SlotX(cam, s, baseY));

        yield return new WaitForSeconds(SpriteFactory.Duration("itens/surgimento"));
        if (!player.Alive) yield break;

        foreach (var s in slots)
        {
            float x = SlotX(cam, s, baseY);
            var breu = Get<ChaserEnemy>(new Vector3(x, baseY + s.y, 0f), fall, 1);
            breu.fallSpeed = fall;
            breu.swayAmp = amp;
            breu.swayFreq = freq;
            breu.swayPhase = phase;
            breu.xOffset = s.x;
        }

        // Mistura de tipos conforme a altitude (cada um com seu aviso).
        if (cam.Altitude > 80f && Random.value < Mathf.Lerp(0.15f, 0.45f, t))
        {
            int hunters = t > 0.6f && Random.value < 0.4f ? 2 : 1;
            for (int i = 0; i < hunters; i++)
                yield return WarnedSpawn<FlankerEnemy>(Random.Range(cam.Left + 2.5f, cam.Right - 2.5f), cam.Top + 0.8f, fall, 1);
        }

        if (cam.Altitude > 120f && Random.value < Mathf.Lerp(0.12f, 0.35f, t))
        {
            yield return WarnedSpawn<ShooterEnemy>(Random.Range(cam.Left + 2.5f, cam.Right - 2.5f), cam.Top + 0.8f, fall, 2,
                e => e.fireInterval = Mathf.Lerp(1.6f, 0.9f, t));
        }

        if (cam.Altitude > 250f && Random.value < Mathf.Lerp(0.1f, 0.25f, t))
        {
            yield return WarnedSpawn<BruteEnemy>(Random.Range(cam.Left + 3f, cam.Right - 3f), cam.Top + 1.2f,
                Mathf.Lerp(0.9f, 1.3f, t), 4);
        }
    }

    void Warn(ScrollCamera cam, float x)
    {
        Fx.Play("itens/surgimento", new Vector3(x, cam.Top - 0.6f, 0f), 1f, true, Bootstrap.GlowOrder);
    }

    // Posição x de um slot da formação, presa ao corredor da linha em que nasce.
    float SlotX(ScrollCamera cam, Vector2 s, float baseY)
    {
        var corridor = TowerBuilder.CorridorAt(baseY + s.y, 0.6f);
        return Mathf.Clamp(TowerBuilder.CenterX + s.x, corridor.x, corridor.y);
    }

    // Nasce um aviso na borda superior e depois cria o Breu na posição marcada.
    IEnumerator WarnedSpawn<T>(float x, float y, float speed, int hp, System.Action<T> setup = null) where T : Enemy
    {
        var cam = ScrollCamera.Instance;
        Warn(cam, x);
        yield return new WaitForSeconds(SpriteFactory.Duration("itens/surgimento"));
        if (!player.Alive) yield break;
        var e = Get<T>(new Vector3(x, y, 0f), speed, hp);
        setup?.Invoke(e);
    }

    // Empresta um Breu do pool (fila por tipo exato, o colisor já tem o raio
    // certo) ou cria um novo quando a fila está vazia.
    public T Get<T>(Vector3 pos, float speed, int hp) where T : Enemy
    {
        var type = typeof(T);
        if (!pools.TryGetValue(type, out var queue))
            pools[type] = queue = new Queue<Enemy>();

        while (queue.Count > 0)
        {
            var e = queue.Dequeue();
            if (e == null) continue;
            e.Revive(pos, player, speed, hp);
            return (T)e;
        }

        var fresh = Enemy.Create<T>(pos, player, speed, hp);
        fresh.owner = this;
        return fresh;
    }

    // Recebe um Breu de volta (morreu depois de dissolver ou escapou) e guarda
    // para o próximo uso. Desativar já tira o Breu da lista All.
    internal void Return(Enemy e)
    {
        var type = e.GetType();
        if (!pools.TryGetValue(type, out var queue))
            pools[type] = queue = new Queue<Enemy>();
        e.gameObject.SetActive(false);
        queue.Enqueue(e);
    }
}
