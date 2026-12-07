using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// A chaminé: um Tilemap só (piso e paredes) colidindo por TilemapCollider2D +
// CompositeCollider2D. As linhas são criadas à frente da câmera e apagadas atrás
// com SetTile(null): o collider composto se ajusta sozinho e nunca é destruído.
// Cada banda de 24 linhas sorteia seus estreitamentos com semente fixa: o layout
// é igual entre as partidas e aperta mais quanto mais alto.
public class TowerBuilder : MonoBehaviour
{
    public const int Width = 15;
    const int BandRows = 24;
    // Linhas mantidas à frente da vista e atrás dela.
    const float AheadRows = 10f;
    const float BehindRows = 6f;

    public static TowerBuilder Instance { get; private set; }
    // Centro do corredor (estreitamentos são sempre simétricos).
    public const float CenterX = Width / 2f;

    public Vector3 PlayerSpawn { get; private set; }
    // Centro da vista no início: base da torre na borda de baixo da tela.
    public Vector2 ViewStart => new Vector2(Width / 2f, ScrollCamera.HalfHeight);
    // O farol no topo, criado quando a câmera se aproxima do fim.
    public GameObject Farol { get; private set; }
    // Linha do mundo onde a base do farol fica (o topo da chaminé).
    const float FarolBaseY = 516f;

    Tilemap map;
    Tile[] pisos = new Tile[4];
    Tile face, topo;

    int nextRow;   // primeira linha ainda não criada
    int firstRow;  // primeira linha ainda viva
    readonly Dictionary<int, Band> bands = new Dictionary<int, Band>();
    readonly Dictionary<int, List<GameObject>> decor = new Dictionary<int, List<GameObject>>();

    class Band
    {
        public int[] left = new int[BandRows];
        public int[] right = new int[BandRows];
    }

    void Awake()
    {
        Instance = this;
    }

    public static TowerBuilder Build()
    {
        var gridGo = Bootstrap.NewObject("Grid");
        gridGo.AddComponent<Grid>();
        var tower = gridGo.AddComponent<TowerBuilder>();

        var go = new GameObject("Torre");
        go.transform.SetParent(gridGo.transform, false);
        tower.map = go.AddComponent<Tilemap>();
        var renderer = go.AddComponent<TilemapRenderer>();
        renderer.sortingOrder = -90;

        var body = go.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Static;
        var collider = go.AddComponent<TilemapCollider2D>();
        collider.compositeOperation = CompositeCollider2D.CompositeOperation.Merge;
        var composite = go.AddComponent<CompositeCollider2D>();
        composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
        composite.offsetDistance = 0.02f;

        for (int i = 0; i < 4; i++) tower.pisos[i] = MakeTile(SpriteFactory.Tile("piso" + i), false);
        tower.face = MakeTile(SpriteFactory.Tile("parede_face"), true);
        tower.topo = MakeTile(SpriteFactory.Tile("parede_topo"), true);

        tower.PlayerSpawn = new Vector3(Width / 2f + 0.5f, 3.5f, 0f);
        return tower;
    }

    static Tile MakeTile(Sprite sprite, bool solid)
    {
        var tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = sprite;
        tile.colliderType = solid ? Tile.ColliderType.Grid : Tile.ColliderType.None;
        return tile;
    }

    void Update()
    {
        var cam = ScrollCamera.Instance;
        if (cam == null) return;
        while (nextRow < cam.Top + AheadRows) BuildRow(nextRow++);
        while (firstRow < cam.Bottom - BehindRows) EraseRow(firstRow++);
        if (Farol == null && cam.Top > FarolBaseY - 2f) CreateFarol();
    }

    // O farol reacendido é o objetivo da subida: nasce acima da escuridão, brilhando.
    void CreateFarol()
    {
        Farol = Bootstrap.NewObject("Farol");
        Farol.transform.position = new Vector3(CenterX + 0.5f, FarolBaseY + 1.5f, 0f);
        var sr = Farol.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteFactory.Tile("farol");
        sr.sortingOrder = Bootstrap.GlowOrder;
        SpriteFactory.UseUnlit(sr);
        LightRig.AddGlow(Farol.transform, new Color(1f, 0.75f, 0.4f), 5f, 0.5f);
    }

    // Limites livres do corredor numa altura do mundo (x mínimo e máximo para um
    // corpo de raio "radius" caber sem encostar na parede).
    public static Vector2 CorridorAt(float y, float radius)
    {
        var t = Instance;
        if (t == null) return new Vector2(2f + radius, Width - 2f - radius);
        t.PairAt(Mathf.Max(0, Mathf.FloorToInt(y)), out int l, out int r);
        return new Vector2(l + radius, Width - r - radius);
    }

    void PairAt(int row, out int left, out int right)
    {
        var band = BandAt(row / BandRows);
        int i = row % BandRows;
        left = band.left[i];
        right = band.right[i];
    }

    bool SolidAt(int x, int row)
    {
        PairAt(row, out int l, out int r);
        return x < l || x >= Width - r;
    }

    Band BandAt(int index)
    {
        if (bands.TryGetValue(index, out var band)) return band;
        band = new Band();

        // Semente fixa por banda: a chaminé é igual entre as partidas.
        var rng = new System.Random(index * 9176 + 31);
        int baseRow = index * BandRows;
        // 480 linhas = 960 m: aperta até quase o topo.
        float tight = Mathf.Clamp01(baseRow / 480f);

        for (int i = 0; i < BandRows; i++) { band.left[i] = 2; band.right[i] = 2; }

        // A banda 0 nasce limpa: é a área de respawn de Pavio.
        if (index > 0)
        {
            int segments = rng.NextDouble() < 0.55 + 0.35 * tight ? 1 : 0;
            if (tight > 0.3f && rng.NextDouble() < 0.3 + 0.4 * tight) segments++;

            for (int s = 0; s < segments; s++)
            {
                int len = 4 + rng.Next(0, 5 + Mathf.RoundToInt(4f * tight));
                int start = rng.Next(0, BandRows - len + 1);
                // Paredes de 3 ou 4 tiles por lado: sobram sempre 7 tiles livres.
                int depth = 1 + (rng.NextDouble() < 0.3 + 0.5 * tight ? 1 : 0);
                for (int i = start; i < start + len; i++)
                {
                    band.left[i] = 2 + depth;
                    band.right[i] = 2 + depth;
                }
            }
        }

        bands[index] = band;
        return band;
    }

    void BuildRow(int y)
    {
        PairAt(y, out int l, out int r);
        for (int x = 0; x < Width; x++)
        {
            var cell = new Vector3Int(x, y, 0);
            if (x < l || x >= Width - r)
            {
                // Face de tijolos quando o vizinho de baixo é chão (falso 3D).
                bool exposed = y > 0 && !SolidAt(x, y - 1);
                map.SetTile(cell, exposed ? face : topo);
            }
            else
            {
                int v = Mathf.Abs((x * 73856093) ^ (y * 19349663)) % 7;
                map.SetTile(cell, pisos[v < 4 ? 0 : v - 3]);
            }
        }
        DecorateRow(y, l, r);
    }

    void EraseRow(int y)
    {
        for (int x = 0; x < Width; x++) map.SetTile(new Vector3Int(x, y, 0), null);
        if (decor.TryGetValue(y, out var list))
        {
            foreach (var go in list) if (go != null) Destroy(go);
            decor.Remove(y);
        }
    }

    // Crânios e velas de chão espalhados, fora do miolo do corredor.
    void DecorateRow(int y, int l, int r)
    {
        var rng = new System.Random(y * 7349 + 11);
        var list = new List<GameObject>();
        for (int x = l; x < Width - r; x++)
        {
            if (Mathf.Abs(x - Width / 2) <= 2) continue;
            double roll = rng.NextDouble();
            if (roll < 0.03)
            {
                list.Add(Decor("cranio", x, y, false));
            }
            else if (roll > 0.985)
            {
                var go = Decor("vela_chao", x, y, true);
                go.GetComponent<SpriteRenderer>().sortingOrder = Bootstrap.GlowOrder;
                LightRig.AddGlow(go.transform, new Color(1f, 0.65f, 0.3f), 2.2f, 0.7f);
                list.Add(go);
            }
        }
        if (list.Count > 0) decor[y] = list;
    }

    GameObject Decor(string tile, int x, int y, bool unlit)
    {
        var go = Bootstrap.NewObject("Decor " + tile);
        go.transform.position = new Vector3(x + 0.5f, y + 0.5f, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteFactory.Tile(tile);
        sr.sortingOrder = -80;
        if (unlit) SpriteFactory.UseUnlit(sr);
        return go;
    }
}
