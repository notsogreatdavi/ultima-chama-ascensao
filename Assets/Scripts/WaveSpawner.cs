using System.Collections;
using UnityEngine;

// Ondas de Breus com dificuldade crescente: mais Breus, mais rápidos, intervalo menor
// e mais Atiradores. Os Breus nascem logo acima da tela e descem pela chaminé.
// Provisório: o FormationSpawner (formações, pool, dificuldade por altitude) o substitui.
public class WaveSpawner : MonoBehaviour
{
    public PlayerController player;

    public int Wave { get; private set; }

    int pending;

    public void Begin()
    {
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        while (true)
        {
            Wave++;
            GameManager.Instance.Banner("ONDA " + Wave);
            yield return new WaitForSeconds(1.5f);

            int count = 4 + Wave * 2;
            float interval = Mathf.Max(0.35f, 1.1f - Wave * 0.09f);
            for (int i = 0; i < count; i++)
            {
                StartCoroutine(SpawnOne());
                yield return new WaitForSeconds(interval);
            }

            while (Enemy.All.Count > 0 || pending > 0) yield return null;
            if (!player.Alive) yield break;

            int bonus = 50 * Wave;
            GameManager.Instance.AddScore(bonus);
            GameManager.Instance.Banner("ONDA LIMPA  +" + bonus);
            yield return new WaitForSeconds(2.5f);
        }
    }

    // Aviso na borda superior antes de nascer: o Breu vem do escuro, e o jogador precisa de tempo para reagir.
    IEnumerator SpawnOne()
    {
        pending++;
        var cam = ScrollCamera.Instance;
        float x = Random.Range(cam.Left + 2f, cam.Right - 2f);
        Fx.Play("itens/surgimento", new Vector3(x, cam.Top - 0.6f, 0f), 1f, true, Bootstrap.GlowOrder);
        yield return new WaitForSeconds(SpriteFactory.Duration("itens/surgimento"));
        pending--;
        if (!player.Alive) yield break;

        var pos = new Vector3(x, cam.Top + 0.8f, 0f);
        float speed = Mathf.Min(2.2f + Wave * 0.22f, 5f);
        float shooterChance = Mathf.Min(0.45f, 0.15f + Wave * 0.08f);

        if (Random.value < shooterChance)
            Enemy.Create<ShooterEnemy>(pos, player, speed, 2);
        else
            Enemy.Create<ChaserEnemy>(pos, player, speed, 1);
    }
}
