using System.Collections.Generic;
using TMPro;
using System.IO;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine;
using System;
using System.Runtime.InteropServices;
using Unity.Mathematics;
using Unity.VisualScripting;
// for ANYONE that may be reading my code
// sorry that its messy lmao, im new to cs and working on my organization TvT
public enum ElementType
{
    Empty,
    Powder,
    Wall,
    Structure,
    Liquid,
    Gas
}

[System.Serializable]
public struct ElementRegistryIndex
{
    public string key; // Element Index Key (lowercase)
    public ElementType type; // Element Type
    public float density; // Element Density
    public Color32[] colorPalette; // Element Color Palette
    public float hardness; // Element Hardness
    public float blastResistance; // Element's Blast Resistance
    public float conductivity; // Elements Conductivity
    public float stateFreezingPoint; // Element Freezing Point (Ignored if freezeTo is nil/null or empty)
    public float stateMeltingPoint; // Element Melting Point (Ignored if meltTo is nil/null or empty)
    public string meltTo; // Material to become when melting point reached (nil/null or empty for no melting)
    public string freezeTo; // Material to become when freezing point reached (nil/null or empty for no melting)
}
[System.Serializable]
public struct GridElement
{
    public string id; // Identifier
    public float lifetime; // Lifetime (in ticks)
    public int elementX; // X Position
    public int elementY; // Y Position
    public float tempurature; // Tempurature
    public Color32 color;
}

[System.Serializable]
public struct Sttngs
{
    public int startingBrushSize;
    public string startingEquippedID;
    public int startingFPS;
    public bool loadModsOnStartup;
}

[System.Serializable]
public class ElementRegistryWrapper
{
    public List<ElementRegistryIndex> elements;
}

[System.Serializable]
public class SettingsWrapper
{
    public List<Sttngs> settings;
}

public class GridSystem : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    public float gridTileSizeX;
    public float gridTileSizeY; 

    public string equippedID;

    public bool gridInit = false;

    public int width; // changed these to public so other scripts can access
    public int height;

    public List<ElementRegistryIndex> ElementRegistry = new List<ElementRegistryIndex>();

    private Dictionary<string, ElementRegistryIndex> elementLookup = new Dictionary<string, ElementRegistryIndex>();

    private List<Vector2Int> toAdd = new List<Vector2Int>();
    private List<Vector2Int> toRemove = new List<Vector2Int>();

    [System.NonSerialized]
    public GridElement[,] ElementGrid;

    private Texture2D texture;
    private Color32[] pixelBuffer;

    public LayerMask gridLayer;

    public string JSONRelativePath; // path of the json path file 
    public string modFolderRelativePath;

// "oh wow haha, its the funny number !!" INDEED, ITS THE FUNNY NUMBER. HA! HA! HA! *rips out skull from idiot*
// yes, i dedicate two whole lines for this comment and the one above. no, im not crazy... wait i am, i forgot, dangit.
    private HashSet<Vector2Int> liveElements = new HashSet<Vector2Int>(); // live elements in the game
    List<Vector2Int> sortedElements = new List<Vector2Int>();

    public bool canUpdateGrid = true;

    private bool textureDirty = true; // make it true first time to init graphics

    public TextMeshProUGUI ID_Indicator;
    public TMP_InputField ID_Input;


    public int BrushSize = 1;

    public Image Brush;

    public Canvas mainCanvas;

    public float tileUISize; // so other scripts can see if they need

    public Vector2 cellSize;

    public string settingsFilePath;

    public Sttngs DefaultSettings;
    private Sttngs currentSettings;

    public float tickTimer; // public so other scripts can access if needed

    public int targetFPS;
    public float tickInterval;

    public int currentTick;

    public Button pauseButton;
    public GameObject SettingsPanel;

    public Sprite pauseButtonFalseSprite;
    public Sprite pauseButtonTrueSprite;

    public TMP_InputField STFPSSettingsField; // Sim Target FPS Settings Button
    public TMP_InputField DSEIDSettingsField; // Default Selected Element ID Settings Button
    public TMP_InputField DBSSettingsField; // Default Brush Size Settings Button
    public Button LMOGSSettingsButton; // Load Mods on Game Startup Settings Button

    public Sprite ButtonFalseImage;
    public Sprite ButtonTrueImage;

    public TextMeshProUGUI tickCountIndicator;
    public TextMeshProUGUI elementAmountIndicator;

    private Vector2Int? lastMouseGridPos;

    void Start()
    {
        print("initializing grid");

        LoadElementsFromJSON("baseElements", null);

        string settingsRelativeFilePath = Path.Combine(Application.streamingAssetsPath, settingsFilePath);
        string settingsPersistantRelativeFilePath = Path.Combine(Application.persistentDataPath, settingsFilePath);
        if (File.Exists(settingsPersistantRelativeFilePath))
        {
            string jsonString = File.ReadAllText(settingsPersistantRelativeFilePath);
            SettingsWrapper loadedDat = JsonUtility.FromJson<SettingsWrapper>(jsonString);

            if (loadedDat != null && loadedDat.settings != null)
            {
                currentSettings = loadedDat.settings[0];
                if (loadedDat.settings[0].startingFPS <= 0)
                {
                    if (DefaultSettings.startingFPS <= 0)
                    {
                        currentSettings.startingFPS = 40;
                    }
                    else
                    {
                        currentSettings.startingFPS = DefaultSettings.startingFPS;
                    }
                }
            }
            else
            {
                Debug.LogError("OHHH MY GOD THIS TIME THE GODDAMN SETTINGS HOLDER IS NULL AAAAAAAAAAAAAAAAAAA");
                currentSettings = DefaultSettings;
            }
        }
        else if (File.Exists(settingsRelativeFilePath))
        {
            string jsonString = File.ReadAllText(settingsRelativeFilePath);
            SettingsWrapper loadedDat = JsonUtility.FromJson<SettingsWrapper>(jsonString);

            if (loadedDat != null && loadedDat.settings != null)
            {
                currentSettings = loadedDat.settings[0];
                if (loadedDat.settings[0].startingFPS <= 0)
                {
                    if (DefaultSettings.startingFPS <= 0)
                    {
                        currentSettings.startingFPS = 40;
                    }
                    else
                    {
                        currentSettings.startingFPS = DefaultSettings.startingFPS;
                    }
                }
            }
            else
            {
                Debug.LogError("OHHH MY GOD THIS TIME THE GODDAMN SETTINGS HOLDER IS NULL AAAAAAAAAAAAAAAAAAA");
                currentSettings = DefaultSettings;
            }
        }
        else
        {
            Debug.LogError("IM THROWING AN ERROR AT YOU AND ITS THAT I CANT FIND NO GODDAMN BASE SETTINGS FILE AAAAAAAAAAA");
            currentSettings = DefaultSettings;
        }

        if (Directory.Exists(Path.Combine(Application.streamingAssetsPath, modFolderRelativePath)) && currentSettings.loadModsOnStartup == true)
        {
            foreach (var modFile in Directory.GetFiles(Path.Combine(Application.streamingAssetsPath, modFolderRelativePath), "*.json"))
            {
                LoadElementsFromJSON("loadModdedElementFile", modFile); // i cannot believe that i added modding support before brush resizing lmao
            }
        }

        foreach (var element in ElementRegistry)
        {
           elementLookup[element.key] = element;
        }

        targetFPS = currentSettings.startingFPS;
        tickInterval = 1.0f / targetFPS;
        currentTick = 0;

        STFPSSettingsField.text = currentSettings.startingFPS.ToString();
        DSEIDSettingsField.text = currentSettings.startingEquippedID;
        DBSSettingsField.text = currentSettings.startingBrushSize.ToString();

        if (currentSettings.loadModsOnStartup == true)
            LMOGSSettingsButton.image.sprite = ButtonTrueImage;
        else
            LMOGSSettingsButton.image.sprite = ButtonFalseImage;

        BrushSize = currentSettings.startingBrushSize;
        equippedID = currentSettings.startingEquippedID;

        width = Mathf.RoundToInt(transform.lossyScale.x / gridTileSizeX);
        height = Mathf.RoundToInt(transform.lossyScale.y / gridTileSizeY);

        cellSize = new Vector2(gridTileSizeX, gridTileSizeY);

        Vector3 originScreen = Camera.main.WorldToScreenPoint(transform.position);
        Vector3 oneTileRight = Camera.main.WorldToScreenPoint(transform.position + new Vector3(gridTileSizeX, 0f, 0f));

        tileUISize = (oneTileRight.x - originScreen.x) / mainCanvas.scaleFactor;

        texture = new Texture2D(width, height, TextureFormat.RGBA32, false);

        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;

        
        pixelBuffer = new Color32[width * height];
        for (int i = 0; i < pixelBuffer.Length; i++)
        {
                pixelBuffer[i] = new Color32(0, 0, 0, 0);
        }
        texture.SetPixels32(pixelBuffer);
        texture.Apply();
        
        GetComponent<Renderer>().material.mainTexture = texture;

        ElementGrid = new GridElement[width, height];
        sortedElements = new List<Vector2Int>(liveElements);

        for (int i = 0; i < width; i++) // lmao i placed this before width and height were set (but while fixing that i put it before ElementGrid was initialized), i make the dumbest mistakes XD
        {
            for (int j = 0; j < height; j++)
            {
                ElementGrid[i, j].id = "empty";
                ElementGrid[i, j].elementX = i;
                ElementGrid[i, j].elementY = j;
                ElementGrid[i, j].tempurature = 20f;
                ElementGrid[i, j].lifetime = 0f;
            }
        }

        ID_Indicator.text = "Currently Selected Element:\n" + equippedID;
        ID_Input.onSubmit.AddListener(HandleSubmit);

        gridInit = true;
        print("Grid initialized");

        SettingsPanel.SetActive(false);
    }

    // Update is called once per frame
    void Update()
    {
        MouseButtonHandler();

        ScrollWheelHandler();

        SpaceBarHandler();

        GridIndicatorHandler();

        if (canUpdateGrid == true)
        {
            tickTimer += Time.deltaTime;
            if (tickTimer >= tickInterval)
            {
                tickTimer -= tickInterval;
                currentTick += 1;

                UpdateGrid();
            }
        }

        if (textureDirty == true)
        {
            texture.SetPixels32(pixelBuffer);
            texture.Apply();
            textureDirty = false;
        }
    }

    void UpdateGrid()
    {
        toAdd.Clear();
        toRemove.Clear();

        // mousebutton handling, now GONE! (dun dun duuuuun)

        sortedElements.Clear();
        sortedElements.AddRange(liveElements);
        sortedElements.Sort((a, b) => a.y.CompareTo(b.y));

        // rendering and physics handler
        foreach (Vector2Int pos in sortedElements)
        {
            ElementRegistryIndex currentdata = default;
            ElementRegistryIndex bottomData = default;
            ElementRegistryIndex blData = default;
            ElementRegistryIndex brData = default;
            ElementRegistryIndex rData = default;
            ElementRegistryIndex lData = default;

            int x = pos.x;
            int y = pos.y;

            //print("Particle " + ElementGrid[x, y].id + " at x = " + x.ToString() + ", y = " + y.ToString());

            ElementGrid[x, y].lifetime += 1.0f;

            if (elementLookup.TryGetValue(ElementGrid[x, y].id, out ElementRegistryIndex eqData) && elementLookup.TryGetValue("empty",  out ElementRegistryIndex emptyData))
            {
                if (eqData.type == ElementType.Powder)
                {
                    if (y > 0 && (x > 0 || x < width - 1))
                    {
                        if (ElementGrid[x, y - 1].id == "empty")
                        {
                            MoveElement(x, y, 0, -1);
                            continue;
                        }
                        else if (x > 0 && x < width - 1 && ElementGrid[x - 1, y - 1].id == "empty" && ElementGrid[x + 1, y - 1].id == "empty")
                        {
                            if (UnityEngine.Random.Range(0, 2) == 0) // make mountains more natural ig
                            {
                                MoveElement(x, y, -1, -1);
                                continue;
                            }
                            else
                            {
                                MoveElement(x, y, 1, -1);
                                continue;
                            }
                        }
                        else if (x > 0 && ElementGrid[x - 1, y - 1].id == "empty")
                        {
                            MoveElement(x, y, -1, -1);
                            continue;
                        }
                        else if (x < width - 1 && ElementGrid[x + 1, y - 1].id == "empty")
                        {
                            MoveElement(x, y, 1, -1);
                            continue;
                        }
                        else if (y > 0 && elementLookup.TryGetValue(ElementGrid[x, y - 1].id, out bottomData) && elementLookup.TryGetValue(ElementGrid[x, y].id, out ElementRegistryIndex currentData)
                            && bottomData.type == ElementType.Liquid && bottomData.density <= currentData.density)
                        {
                            SwapElementAWithB(new Vector2Int(x, y), new Vector2Int(x, y - 1));
                            continue;
                        }
                        else if (y > 0 && x > 0 && x < width - 1 &&
                            elementLookup.TryGetValue(ElementGrid[x, y].id, out currentData)
                            && elementLookup.TryGetValue(ElementGrid[x - 1, y - 1].id, out blData)
                            && blData.type == ElementType.Liquid
                            && blData.density <= currentData.density
                            && elementLookup.TryGetValue(ElementGrid[x + 1, y - 1].id, out brData)
                            && brData.type == ElementType.Liquid
                            && brData.density <= currentData.density)
                        {
                            if (UnityEngine.Random.Range(0, 2) == 0)
                            {
                                SwapElementAWithB(new Vector2Int(x, y), new Vector2Int(x - 1, y - 1));
                                continue;
                            }
                            else
                            {
                                SwapElementAWithB(new Vector2Int(x, y), new Vector2Int(x + 1, y - 1));
                                continue;
                            }
                        }
                        else if (y > 0 && x > 0
                            && elementLookup.TryGetValue(ElementGrid[x, y].id, out currentData)
                            && elementLookup.TryGetValue(ElementGrid[x - 1, y - 1].id, out blData)
                            && blData.type == ElementType.Liquid
                            && blData.density <= currentData.density)
                        {
                            SwapElementAWithB(new Vector2Int(x, y), new Vector2Int(x - 1, y - 1));
                            continue;
                        }
                        else if (y > 0 && x < width - 1
                            && elementLookup.TryGetValue(ElementGrid[x, y].id, out currentData)
                            && elementLookup.TryGetValue(ElementGrid[x + 1, y - 1].id, out brData)
                            && brData.type == ElementType.Liquid
                            && brData.density <= currentData.density)
                        {
                            SwapElementAWithB(new Vector2Int(x, y), new Vector2Int(x + 1, y - 1));
                            continue;
                        }
                    }
                }
                else if (eqData.type == ElementType.Liquid)
                {
                    if (y > 0 && (ElementGrid[x, y - 1].id == "empty" || (x > 0 && ElementGrid[x - 1, y - 1].id == "empty") || (x < width - 1 && ElementGrid[x + 1, y - 1].id == "empty")))
                    {
                        if (y > 0 && ElementGrid[x, y - 1].id == "empty"
                                || (elementLookup.TryGetValue(ElementGrid[x, y].id, out currentdata) && elementLookup.TryGetValue(ElementGrid[x, y - 1].id, out bottomData)
                                && bottomData.type == ElementType.Liquid
                                && bottomData.density < currentdata.density))
                        {
                            if (ElementGrid[x, y - 1].id == "empty")
                            {
                                MoveElement(x, y, 0, -1);
                                continue;
                            }
                            else
                            {
                                SwapElementAWithB(new Vector2Int(x, y), new Vector2Int(x, y - 1));
                                continue;
                            }
                        }
                        else if (x > 0 && ElementGrid[x - 1, y - 1].id == "empty")
                        {
                            MoveElement(x, y, -1, -1);
                            continue;
                        }
                        else if (x < width - 1 && ElementGrid[x + 1, y - 1].id == "empty")
                        {
                            MoveElement(x, y, 1, -1);
                            continue;
                        }
                    }
                    else if ((x > 0 && x < width - 1 && ElementGrid[x + 1, y].id == "empty" && ElementGrid[x - 1, y].id == "empty")
                        || (x > 0 && ElementGrid[x - 1, y].id == "empty")
                        || (x < width - 1 && ElementGrid[x + 1, y].id == "empty"))
                    {
                        if (x > 0 && x < width - 1 && ElementGrid[x + 1, y].id == "empty" && ElementGrid[x - 1, y].id == "empty")
                        {
                            if (UnityEngine.Random.Range(0,2) == 0) // random.range's problems strike again! TvT
                            {
                                MoveElement(x, y, 1, 0);
                                continue;
                            }
                            else
                            {
                                MoveElement(x, y, -1, 0);
                                continue;
                            }
                        }
                        else if (x > 0 && ElementGrid[x - 1, y].id == "empty")
                        {
                            MoveElement(x, y, -1, 0);
                            continue;
                        }
                        else if (x < width - 1 && ElementGrid[x + 1, y].id == "empty")
                        {
                            MoveElement(x, y, 1, 0);
                            continue;
                        }
                    }
                    else if (elementLookup.TryGetValue(ElementGrid[x, y].id, out currentdata)
                        && y > 0
                        && elementLookup.TryGetValue(ElementGrid[x, y - 1].id, out bottomData)
                        && bottomData.type == ElementType.Liquid
                        && bottomData.density < currentdata.density)
                    {
                        SwapElementAWithB(new Vector2Int(x, y), new Vector2Int(x, y - 1));
                        continue;
                    }
                    else if (y > 0
                        && ((x > 0 && elementLookup.TryGetValue(ElementGrid[x - 1, y - 1].id, out blData) && ElementGrid[x - 1, y - 1].id != ElementGrid[x, y].id)
                        || (x < width - 1 && elementLookup.TryGetValue(ElementGrid[x + 1, y - 1].id, out brData) && ElementGrid[x + 1, y - 1].id != ElementGrid[x, y].id)))
                    {
                        if (x > 0 && blData.density < currentdata.density && blData.type == ElementType.Liquid)
                        {
                            SwapElementAWithB(new Vector2Int(x, y), new Vector2Int(x - 1, y - 1));
                            continue;
                        }
                        else if (x < width - 1 && brData.density < currentdata.density && brData.type == ElementType.Liquid)
                        {
                            SwapElementAWithB(new Vector2Int(x, y), new Vector2Int(x + 1, y - 1));
                            continue; // im actually an idiot i keep forgetting these lmao
                        }
                    }
                    else if (x > 0 && elementLookup.TryGetValue(ElementGrid[x - 1, y].id, out lData) && ElementGrid[x - 1, y].id != ElementGrid[x, y].id
                        && lData.type == ElementType.Liquid
                        && x < width - 1 && elementLookup.TryGetValue(ElementGrid[x + 1, y].id, out rData) && ElementGrid[x + 1, y].id != ElementGrid[x, y].id
                        && rData.type == ElementType.Liquid)
                    {
                        if (UnityEngine.Random.Range(0, 2) == 0)
                        {
                            SwapElementAWithB(new Vector2Int(x, y), new Vector2Int(x - 1, y));
                            continue;
                        }
                        else
                        {
                            SwapElementAWithB(new Vector2Int(x, y), new Vector2Int(x + 1, y));
                            continue;
                        }
                    }
                    else if (x > 0 && blData.density < currentdata.density && x < width - 1 && brData.density < currentdata.density
                        && blData.type == ElementType.Liquid && brData.type == ElementType.Liquid)
                    {
                        if (UnityEngine.Random.Range(0, 2) == 0)
                        {
                            SwapElementAWithB(new Vector2Int(x, y), new Vector2Int(x - 1, y - 1));
                            continue;
                        }
                        else
                        {
                            SwapElementAWithB(new Vector2Int(x, y), new Vector2Int(x + 1, y - 1));
                            continue;
                        }
                    }
                    else if ((x > 0 && elementLookup.TryGetValue(ElementGrid[x - 1, y].id, out lData) && ElementGrid[x - 1, y].id != ElementGrid[x, y].id
                        && lData.type == ElementType.Liquid)
                        || (x < width - 1 && elementLookup.TryGetValue(ElementGrid[x + 1, y].id, out rData) && ElementGrid[x + 1, y].id != ElementGrid[x, y].id
                        && rData.type == ElementType.Liquid))
                    {
                        if (x > 0 && lData.density < currentdata.density && lData.type == ElementType.Liquid)
                        {
                            SwapElementAWithB(new Vector2Int(x, y), new Vector2Int(x - 1, y));
                            continue;
                        }
                        else if (x < width - 1 && rData.density < currentdata.density && rData.type == ElementType.Liquid)
                        {
                            SwapElementAWithB(new Vector2Int(x, y), new Vector2Int(x + 1, y));
                            continue;
                        }
                    }
                }
                //else if (eqData.type == ElementType.Gas) // yeaaa i aint starting on that yet
                //{
                    
                //}
            }

            //texture.SetPixel(x, y, ElementGrid[x, y].color);
            pixelBuffer[y * width + x] = ElementGrid[x, y].color;
        }

        foreach (var p in toRemove) liveElements.Remove(p);
        foreach (var p in toAdd) liveElements.Add(p);
    }

    void MouseButtonHandler()
    {
        if (Mouse.current != null && Mouse.current.leftButton.isPressed)
        {
            HandleStroke(equippedID);
        }
        else if (Mouse.current != null && Mouse.current.rightButton.isPressed)
        {
            HandleStroke("empty");
        }
        else
        {
            lastMouseGridPos = null;
        }
    }

    void HandleStroke(string ElmID)
    {
        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, gridLayer))
        {
            int xx = (int)(hit.textureCoord.x * width);
            int yy = (int)(hit.textureCoord.y * height);
            if (elementLookup.TryGetValue(ElmID, out ElementRegistryIndex eqData) && elementLookup.TryGetValue("empty",  out ElementRegistryIndex emptyData))
            {
                if (lastMouseGridPos == null || (lastMouseGridPos.Value.x == xx && lastMouseGridPos.Value.y == yy))
                {
                    int radius = BrushSize / 2;
                    DrawBrushAt(new Vector2Int(xx, yy), ElmID, radius);
                }
                else if (lastMouseGridPos != null && lastMouseGridPos.Value.x < width && lastMouseGridPos.Value.x >= 0 && lastMouseGridPos.Value.y < height && lastMouseGridPos.Value.y >= 0)
                {
                    int dx = xx - lastMouseGridPos.Value.x;
                    int dy = yy - lastMouseGridPos.Value.y;

                    int steps = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));

                    for (int dd = 0; dd <= steps; dd++)
                    {
                        float t = (float)dd / steps;

                        if (t > 0)
                        {
                            Vector2 lerped = Vector2.Lerp(new Vector2(xx, yy), (Vector2)lastMouseGridPos.Value, t);

                            int rx = Mathf.RoundToInt(lerped.x); // i was mistaking Vector2 for lerped
                            int ry = Mathf.RoundToInt(lerped.y);

                            DrawBrushAt(new Vector2Int(rx, ry), ElmID, BrushSize / 2);
                        }
                    }
                }
            }

            lastMouseGridPos = new Vector2Int(xx, yy);
        }
        else
        {
            lastMouseGridPos = null;
        }
    }

    void ScrollWheelHandler()
    {
        if (Mouse.current != null)
        {
            float scrollY = Mouse.current.scroll.ReadValue().y;

            if (scrollY > 0)
            {
                BrushSize += 2;
                //if (BrushSize > 1)
                Brush.rectTransform.sizeDelta = new Vector2(BrushSize * tileUISize, BrushSize * tileUISize);
                //else
                    //Brush.rectTransform.sizeDelta = new Vector2(10f, 10f);
            }
            else if (scrollY < 0 && BrushSize >= 3)
            {
                BrushSize -= 2;
                Brush.rectTransform.sizeDelta = new Vector2(BrushSize * tileUISize, BrushSize * tileUISize);
                //else
                    //Brush.rectTransform.sizeDelta = new Vector2(10f, 10f);
            }
            else if (scrollY < 0 && BrushSize <= 0)
            {
                BrushSize = 1;
                Brush.rectTransform.sizeDelta = new Vector2(BrushSize * tileUISize, BrushSize * tileUISize);
                //Brush.rectTransform.sizeDelta = new Vector2(10f, 10f);
            }
            if (BrushSize == 1 && Brush.rectTransform.sizeDelta != new Vector2(7f, 7f))
            {
                Brush.rectTransform.sizeDelta = new Vector2(7f, 7f);
            }
        }
    }

    void SpaceBarHandler()
    {
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            if (canUpdateGrid == true)
            {
                canUpdateGrid = false; // note to self: you can flip bools by calling !bool... huh

                pauseButton.image.sprite = pauseButtonFalseSprite;
            }
            else
            {
                canUpdateGrid = true;

                pauseButton.image.sprite = pauseButtonTrueSprite;
            }
        }
    }

    void GridIndicatorHandler()
    {
        tickCountIndicator.text = "tick:\n" + currentTick.ToString();
        elementAmountIndicator.text = liveElements.Count.ToString() + "\nlive elements";
    }

    public void DrawBrushAt(Vector2Int Position, string ElemID, int radius)
    {
        int xxx = Position.x;
        int yyy = Position.y;
        for (int x = -radius; x <= radius; x++)
        {
            for (int y = -radius; y <= radius; y++)
            {
                if ((xxx + x) >= 0 && (xxx + x) < width && (yyy + y) >= 0 && (yyy + y) < height && (ElementGrid[x + xxx, y + yyy].id == "empty" || ElemID == "empty"))
                {
                    textureDirty = true;
                    SetElement(x + xxx, y + yyy, ElemID);
                }
            }
        }
    }

    public void SetElement(int x, int y, string id)
    {
        if (x > -1 && y > -1 && x < width && y < height && elementLookup.TryGetValue("empty", out ElementRegistryIndex emptyData) && elementLookup.TryGetValue(id, out ElementRegistryIndex eqData))
        {
            textureDirty = true;
            ElementGrid[x, y].id = eqData.key;
            ElementGrid[x, y].elementX = x;
            ElementGrid[x, y].elementY = y;
            ElementGrid[x, y].color = eqData.colorPalette[UnityEngine.Random.Range(0, eqData.colorPalette.Length)];
            ElementGrid[x, y].tempurature = 20f;
            ElementGrid[x, y].lifetime = 0f;

            if (id != "empty")
            {
                liveElements.Add(new Vector2Int(x, y));
                pixelBuffer[y * width + x] = ElementGrid[x, y].color;
            }
            else
            {
                liveElements.Remove(new Vector2Int(x, y));
                pixelBuffer[y * width + x] = ElementGrid[x, y].color;
            }
        }
    }

    public void MoveElement(int x, int y, int xDiff, int yDiff) // IM NOT AFRAID ANYMORE! DID YOU HEAR ME? I SAID, IM NOT AFRAID ANYMORE !! >:(
    {
        if (elementLookup.TryGetValue("empty", out ElementRegistryIndex emptyData)) // AAAAAAAAAAAAAA ,O^C,
        {
            textureDirty = true;
            ElementGrid[x + xDiff, y + yDiff] = ElementGrid[x, y];
            ElementGrid[x + xDiff, y + yDiff].elementX = x + xDiff;
            ElementGrid[x + xDiff, y + yDiff].elementY = y + yDiff;
            ElementGrid[x, y].id = "empty";
            ElementGrid[x, y].tempurature = 20f;
			ElementGrid[x, y].lifetime = 0f;

            pixelBuffer[y * width + x] = ElementGrid[x, y].color;
            pixelBuffer[y * width + x] = emptyData.colorPalette[UnityEngine.Random.Range(0, emptyData.colorPalette.Length)];
            pixelBuffer[(y + yDiff) * width + (x + xDiff)] = ElementGrid[x + xDiff, y + yDiff].color;
                        
            toRemove.Add(new Vector2Int(x, y));
            toAdd.Add(new Vector2Int(x + xDiff, y + yDiff));
        }
    }

    public void SwapElementAWithB(Vector2Int APos, Vector2Int BPos)
    {
        GridElement ADat = ElementGrid[APos.x, APos.y];
        GridElement BDat = ElementGrid[BPos.x, BPos.y];
        if (elementLookup.TryGetValue("empty", out ElementRegistryIndex emptyData) // doing multiple lines for if statements that are very long is actually pretty neat looking ^-^
         && elementLookup.TryGetValue(ADat.id, out ElementRegistryIndex AElementData)
         && elementLookup.TryGetValue(BDat.id, out ElementRegistryIndex BElementData))
        {
            textureDirty = true;

            ElementGrid[APos.x, APos.y].id = BDat.id;
            ElementGrid[APos.x, APos.y].lifetime = BDat.lifetime;
            ElementGrid[APos.x, APos.y].tempurature = BDat.tempurature;
            ElementGrid[APos.x, APos.y].color = BDat.color;
            ElementGrid[APos.x, APos.y].elementX = BPos.x;
            ElementGrid[APos.x, APos.y].elementY = BPos.y;

            ElementGrid[BPos.x, BPos.y].id = ADat.id;
            ElementGrid[BPos.x, BPos.y].lifetime = ADat.lifetime;
            ElementGrid[BPos.x, BPos.y].tempurature = ADat.tempurature;
            ElementGrid[BPos.x, BPos.y].color = ADat.color;
            ElementGrid[BPos.x, BPos.y].elementX = APos.x;
            ElementGrid[BPos.x, BPos.y].elementY = APos.y;

            pixelBuffer[APos.y * width + APos.x] = ElementGrid[APos.x, APos.y].color;
            pixelBuffer[BPos.y * width + BPos.x] = ElementGrid[BPos.x, BPos.y].color;
        }
    }

    public void Toggle_Pause()
    {
        if (canUpdateGrid == true)
        {
            canUpdateGrid = false; 

            pauseButton.image.sprite = pauseButtonFalseSprite;
        }
        else
        {
            canUpdateGrid = true;

            pauseButton.image.sprite = pauseButtonTrueSprite;
        }
    }

    public void Clear_All()
    {
        if (elementLookup.TryGetValue("empty", out ElementRegistryIndex emptyData))
        {
            textureDirty = true;
            for (int i = 0; i < width; i++)
            {
                if (i > -1 && i < width)
                {
                    {
                        for (int j = 0; j < height; j++)
                        {
                            if (j > -1 && j < height)
                            {
                                ElementGrid[i, j].id = "empty";
                                ElementGrid[i, j].elementX = i;
                                ElementGrid[i, j].elementY = j;
                                ElementGrid[i, j].tempurature = 20f;
                                ElementGrid[i, j].lifetime = 0f;
                                ElementGrid[i, j].color = emptyData.colorPalette[UnityEngine.Random.Range(0, emptyData.colorPalette.Length)];
                
                                liveElements.Remove(new Vector2Int(i, j));
                                pixelBuffer[j * width + i] = ElementGrid[i, j].color;
                            }
                        }
                    }
                }
            }
        }
    }

    private void HandleSubmit(string txt)
    {
        if (elementLookup.TryGetValue(txt.ToLower(), out ElementRegistryIndex idreq)) // i dont get why ur forced to assign an outputted var
            equippedID = txt.ToLower(); // (was) pretty simple !
        else
        {
            equippedID = "sand";
            Debug.LogWarning("UH OH! " + txt.ToUpper() + " DOESNT EXIST, YOU SILLY GOOSE!");
        }
        
        ID_Indicator.text = "Currently Selected Element:\n" + equippedID;
    }

    public void ToggleSettings()
    {
        SettingsPanel.SetActive(!SettingsPanel.activeSelf); // well that was easy, a bit TOO easy...
    }

    public void ResetSettingsToDefaults()
    {
        currentSettings = DefaultSettings;

        if (currentSettings.loadModsOnStartup == true)
        {
            LMOGSSettingsButton.image.sprite = ButtonTrueImage;
        }
        else
        {
            LMOGSSettingsButton.image.sprite = ButtonFalseImage;
        }

        STFPSSettingsField.text = currentSettings.startingFPS.ToString();
        DSEIDSettingsField.text = currentSettings.startingEquippedID;
        DBSSettingsField.text = currentSettings.startingBrushSize.ToString();
    }

    public void ToggleModLoadingSetting()
    {
        if (LMOGSSettingsButton.image.sprite == ButtonTrueImage)
        {
            LMOGSSettingsButton.image.sprite = ButtonFalseImage;
        }
        else
        {
            LMOGSSettingsButton.image.sprite = ButtonTrueImage;
        }
    }

    public void SaveEnteredSettings()
    {
        if (int.TryParse(STFPSSettingsField.text, out int trgfps) && trgfps > 0)
        {
            currentSettings.startingFPS = trgfps;
            tickTimer = 0f;
            targetFPS = currentSettings.startingFPS;
            tickInterval = 1.0f / targetFPS;
        }
        else
        {
            currentSettings.startingFPS = DefaultSettings.startingFPS;
            tickTimer = 0f;
            targetFPS = currentSettings.startingFPS;
            tickInterval = 1.0f / targetFPS;
        }

        if (elementLookup.TryGetValue(DSEIDSettingsField.text.ToLower(), out ElementRegistryIndex DSEIDElement))
        {
            currentSettings.startingEquippedID = DSEIDElement.key.ToLower();
        }
        else
        {
            currentSettings.startingEquippedID = DefaultSettings.startingEquippedID;
        }

        if (int.TryParse(DBSSettingsField.text, out int trgbs)) // trust me bro trgbs means target brush size and  n o t h i n g  else
        {
            currentSettings.startingBrushSize = trgbs;
        }
        else
        {
            currentSettings.startingBrushSize = DefaultSettings.startingBrushSize;
        }

        if (LMOGSSettingsButton.image.sprite == ButtonTrueImage)
        {
            currentSettings.loadModsOnStartup = true;
        }
        else
        {
            currentSettings.loadModsOnStartup = false;
        }


        SettingsWrapper wannasave = new SettingsWrapper();
        wannasave.settings = new List<Sttngs>();
        wannasave.settings.Add(currentSettings);

        string JSONText = JsonUtility.ToJson(wannasave, true);
        string savePath = Path.Combine(Application.persistentDataPath, settingsFilePath);
        Directory.CreateDirectory(Path.GetDirectoryName(savePath));

        File.WriteAllText(savePath, JSONText);
    }

    public void StepSimulation()
    {
        currentTick += 1;
        tickTimer = 0f;

        UpdateGrid();
    }

#pragma warning disable CS8632 // The annotation for nullable reference types should only be used in code within a '#nullable' annotations context.
    public void LoadElementsFromJSON(string Type, string? additionalarg)
#pragma warning restore CS8632 // The annotation for nullable reference types should only be used in code within a '#nullable' annotations context. (what the heck is this? didnt know vscode could do this for u without an llm...)
    {
        if (Type == "baseElements")
        {
            string filePath = Path.Combine(Application.streamingAssetsPath, JSONRelativePath);

            if (File.Exists(filePath))
            {
                string jsonText = File.ReadAllText(filePath);
                ElementRegistryWrapper loadedData = JsonUtility.FromJson<ElementRegistryWrapper>(jsonText);

                if (loadedData != null && loadedData.elements != null)
                {
                    ElementRegistry.AddRange(loadedData.elements);
                }
            }
            else
            {
                Debug.LogError("UH OH! NO PATH AAAAAAAA");
            }
        }
        else if (Type == "loadModdedElementFile")
        {
            string filePath = additionalarg; // waaay too lazy to change the existing filePath uses... TvT

            if (File.Exists(filePath))
            {
                string jsonText = File.ReadAllText(filePath);
                ElementRegistryWrapper loadedData = JsonUtility.FromJson<ElementRegistryWrapper>(jsonText);

                if (loadedData != null && loadedData.elements != null)
                {
                    ElementRegistry.AddRange(loadedData.elements);
                    print("loaded mod " + Path.GetFileName(filePath));
                }
            }
        }
    }
}
// omg theres waaaaay too much code here lmaoo
// but yk what? i ant going to do  a n y t h i n g  about it now, thats future me's job :P