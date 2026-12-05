using UnityEngine;
using UnityEngine.Rendering.Universal;

// Monta o jogo inteiro por código ao carregar a cena. A cena pode estar vazia.
public static class Bootstrap
{
    // true: luz 2D do URP (funciona no editor, mas o build WebGL perde a iluminação).
    // false: escuridão em faixas desenhada por cima do jogo, igual em qualquer plataforma.
    public const bool UseLights = false;

    // Ordem de desenho da escuridão; o que brilha fica acima dela.
    public const int DarknessOrder = 2990;
    public const int GlowOrder = 2995;

    public static Transform Root { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void OnGameStart()
    {
        Build(true);
    }

    // Reinicia destruindo o mundo atual e criando outro (sem recarregar cena).
    public static void Rebuild(bool startInMenu)
    {
        if (Root != null) Object.Destroy(Root.gameObject);
        Build(startInMenu);
    }

    public static GameObject NewObject(string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(Root, false);
        return go;
    }

    static void Build(bool startInMenu)
    {
        Time.timeScale = 1f;
        Physics2D.gravity = Vector2.zero;
        Physics2D.queriesStartInColliders = false;
        Enemy.All.Clear();

        Root = new GameObject("World").transform;

        Camera cam = Camera.main;
        if (cam == null)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            cam = camGo.AddComponent<Camera>();
        }
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.055f, 0.043f, 0.086f);
        SetupPixelPerfect(cam);

        var arena = ArenaBuilder.Build();
        var player = PlayerController.Create(arena.PlayerSpawn);

        cam.transform.position = new Vector3(player.transform.position.x, player.transform.position.y, -10f);
        var follow = cam.GetComponent<CameraFollow>();
        if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
        follow.target = player;

        if (UseLights)
        {
            LightRig.SetupGlobal(Root);
            LightRig.Create(player);
        }
        else
        {
            Darkness.Create(player);
        }

        var gmGo = NewObject("GameManager");
        var spawner = gmGo.AddComponent<WaveSpawner>();
        spawner.arena = arena;
        spawner.player = player;
        var gm = gmGo.AddComponent<GameManager>();
        gm.Setup(player, spawner, startInMenu);
    }

    // Tela nativa 240x320 em retrato (15x20 unidades), 16 px por unidade, ampliada em múltiplos inteiros.
    public const int ScreenW = 240;
    public const int ScreenH = 320;

    static void SetupPixelPerfect(Camera cam)
    {
        var ppc = cam.GetComponent<PixelPerfectCamera>();
        if (ppc == null) ppc = cam.gameObject.AddComponent<PixelPerfectCamera>();
        ppc.assetsPPU = 16;
        ppc.refResolutionX = ScreenW;
        ppc.refResolutionY = ScreenH;
        ppc.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
        ppc.cropFrame = PixelPerfectCamera.CropFrame.None;
    }
}
