using UnityEngine;

public class SandSim : MonoBehaviour
{
    public int width = 100;
    public int height = 100;
    private Texture2D texture;
    private bool[,] grid; // true = sand, false = empty

    void Start()
    {
        grid = new bool[width, height];
        texture = new Texture2D(width, height);
        texture.filterMode = FilterMode.Point; // Keeps pixels sharp, not blurry
        GetComponent<Renderer>().material.mainTexture = texture;
    }

    void Update()
    {
        // Spawn sand where you hold left-click
        if (Input.GetMouseButton(0))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                int x = (int)(hit.textureCoord.x * width);
                int y = (int)(hit.textureCoord.y * height);
                if (x >= 0 && x < width && y >= 0 && y < height)
                    grid[x, y] = true;
            }
        }

        StepSimulation();
        DrawGrid();
    }

    void StepSimulation()
    {
        // Loop from bottom to top so sand doesn't teleport to the bottom in 1 frame
        for (int y = 1; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (grid[x, y])
                {
                    if (!grid[x, y - 1]) // Fall straight down
                    {
                        grid[x, y] = false;
                        grid[x, y - 1] = true;
                    }
                    else if (x > 0 && !grid[x - 1, y - 1]) // Slide down-left
                    {
                        grid[x, y] = false;
                        grid[x - 1, y - 1] = true;
                    }
                    else if (x < width - 1 && !grid[x + 1, y - 1]) // Slide down-right
                    {
                        grid[x, y] = false;
                        grid[x + 1, y - 1] = true;
                    }
                }
            }
        }
    }

    void DrawGrid()
    {
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                texture.SetPixel(x, y, grid[x, y] ? Color.yellow : Color.black);
            }
        }
        texture.Apply();
    }
}
