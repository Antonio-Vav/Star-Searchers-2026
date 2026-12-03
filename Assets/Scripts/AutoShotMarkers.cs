using UnityEngine;

public class AutoShotMarkers : MonoBehaviour
{
    private GridManager playerGrid;
    private GridManager enemyGrid;

    private static Sprite circleSprite;

    // Automatically set everything up.
    // No Inspector work required.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Setup()
    {
        if (FindFirstObjectByType<AutoShotMarkers>() != null)
            return;

        GameObject obj = new GameObject("Auto Shot Markers");
        obj.AddComponent<AutoShotMarkers>();
    }

    private void Start()
    {
        // Find the player's visible grid.
        PlayerBoardSetup boardSetup =
            FindFirstObjectByType<PlayerBoardSetup>();

        if (boardSetup == null || boardSetup.PlayerGrid == null)
        {
            Debug.LogError("Player grid not found!");
            return;
        }

        playerGrid = boardSetup.PlayerGrid;

        // Find the enemy grid (the other GridManager).
        GridManager[] grids =
            FindObjectsByType<GridManager>(
                FindObjectsSortMode.None);

        foreach (GridManager grid in grids)
        {
            if (grid != playerGrid)
            {
                enemyGrid = grid;
                break;
            }
        }

        if (enemyGrid == null)
        {
            Debug.LogError("Enemy grid not found!");
            return;
        }

        // Only listen to the PLAYER'S attacks.
        enemyGrid.OnCellAttacked += CreateMarker;
    }

    private void OnDestroy()
    {
        if (enemyGrid != null)
            enemyGrid.OnCellAttacked -= CreateMarker;
    }

    private void CreateMarker(GridCell attackedCell, AttackResult result)
    {
        if (attackedCell == null)
            return;

        bool hit = result == AttackResult.Hit ||
                   result == AttackResult.Sunk;

        if (!hit && result != AttackResult.Miss)
            return;

        // Get matching coordinates on the visible board.
        GridCell displayCell = playerGrid.GetCell(
            attackedCell.x,
            attackedCell.y);

        if (displayCell == null)
            return;

        // Prevent duplicate markers.
        if (displayCell.transform.Find("ShotMarker") != null)
            return;

        if (circleSprite == null)
            circleSprite = GenerateCircle();

        GameObject marker = new GameObject("ShotMarker");

        marker.transform.SetParent(displayCell.transform, false);
        marker.transform.localPosition = Vector3.zero;

        // Size marker based on grid spacing.
        GridCell neighbor = playerGrid.GetCell(
            displayCell.x + 1, displayCell.y);

        if (neighbor == null)
            neighbor = playerGrid.GetCell(
                displayCell.x - 1, displayCell.y);

        if (neighbor == null)
            neighbor = playerGrid.GetCell(
                displayCell.x, displayCell.y + 1);

        float diameter = neighbor != null
            ? Vector2.Distance(
                displayCell.transform.position,
                neighbor.transform.position) * 0.35f
            : 0.35f;

        Vector3 parentScale = displayCell.transform.lossyScale;

        marker.transform.localScale = new Vector3(
            diameter / Mathf.Max(Mathf.Abs(parentScale.x), 0.001f),
            diameter / Mathf.Max(Mathf.Abs(parentScale.y), 0.001f),
            1f);

        SpriteRenderer renderer =
            marker.AddComponent<SpriteRenderer>();

        renderer.sprite = circleSprite;
        renderer.color = hit ? Color.red : Color.yellow;

        SpriteRenderer cellRenderer =
            displayCell.GetComponent<SpriteRenderer>();

        if (cellRenderer != null)
            renderer.sortingLayerID = cellRenderer.sortingLayerID;

        renderer.sortingOrder = 30000;

        Debug.Log(
            $"Player shot marker at ({attackedCell.x}, " +
            $"{attackedCell.y}): {result}");
    }

    // Generate a circle without needing a prefab.
    private static Sprite GenerateCircle()
    {
        const int size = 64;

        Texture2D texture = new Texture2D(
            size, size, TextureFormat.RGBA32, false);

        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - 31.5f;
                float dy = y - 31.5f;

                pixels[y * size + x] =
                    dx * dx + dy * dy <= 900f
                    ? Color.white
                    : Color.clear;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        texture.filterMode = FilterMode.Bilinear;

        return Sprite.Create(
            texture,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            size);
    }
}


