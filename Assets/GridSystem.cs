using System.Collections.Generic;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine;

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
    public float stateFreezingPoint; // Element Freezing Point (Ignored if freezeTo is nil/null)
    public float stateMeltingPoint; // Element Melting Point (Ignored if meltTo is nil/null)
    public string meltTo; // Material to become when melting point reached (nil/null for no melting)
    public string freezeTo; // Material to become when freezing point reached (nil/null for no melting)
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

// "oh wow haha, its the funny number !!" INDEED, ITS THE FUNNY NUMBER. HA! HA! HA! *rips out skull from idiot*
// yes, i dedicate two whole lines for this comment and the one above. no, im not crazy... wait i am, i forgot, dangit.
    private HashSet<Vector2Int> liveElements = new HashSet<Vector2Int>(); // live elements in the game
    List<Vector2Int> sortedElements = new List<Vector2Int>();

    public bool canUpdateGrid = true;

    private bool textureDirty = true; // make it true first time to init graphics

    public TextMeshProUGUI ID_Indicator;
    public TMP_InputField ID_Input;

    public TextMeshProUGUI Pause_Indicator;

    void Start()
    {
        print("initializing grid");

        foreach (var element in ElementRegistry)
        {
           elementLookup[element.key] = element;
        }

        width = Mathf.RoundToInt(transform.lossyScale.x / gridTileSizeX);
        height = Mathf.RoundToInt(transform.lossyScale.y / gridTileSizeY);

        texture = new Texture2D(width, height, TextureFormat.RGBA32, false);

        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;

        
        pixelBuffer = new Color32[width * height];
        for (int i = 0; i < pixelBuffer.Length; i++)
        {
                pixelBuffer[i] = new Color32(0, 0, 0, 255);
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

        gridInit = true;

        ID_Indicator.text = "Currently Selected Element:\n" + equippedID;

        print("Grid initialized");
    }

    // Update is called once per frame
    void Update()
    {
        mouseButtonHandler();

        if (canUpdateGrid == true)
        {
            updateGrid();
        }


        if (textureDirty == true)
        {
            texture.SetPixels32(pixelBuffer);
            texture.Apply();
            textureDirty = false;
        }
    }

    void updateGrid()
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
                            textureDirty = true;
                            ElementGrid[x, y - 1] = ElementGrid[x, y];
                            ElementGrid[x, y - 1].elementY = y - 1;
                            ElementGrid[x, y].id = "empty";
                            ElementGrid[x, y].tempurature = 20f;
                            ElementGrid[x, y].lifetime = 0f;
                            //texture.SetPixel(x, y, ElementGrid[x, y].color);
                            //texture.SetPixel(x, y, emptyData.colorPalette[Random.Range(0, emptyData.colorPalette.Length)]);
                            //texture.SetPixel(x, y - 1, ElementGrid[x, y - 1].color);
                            pixelBuffer[y * width + x] = ElementGrid[x, y].color;
                            pixelBuffer[y * width + x] = emptyData.colorPalette[Random.Range(0, emptyData.colorPalette.Length)];
                            pixelBuffer[(y - 1) * width + x] = ElementGrid[x, y - 1].color;
                        
                            toRemove.Add(pos);
                            toAdd.Add(new Vector2Int(x, y - 1));
                            continue;
                        }
                        else if (x > 0 && x < width - 1 && ElementGrid[x - 1, y - 1].id == "empty" && ElementGrid[x + 1, y - 1].id == "empty")
                        {
                            if (Random.Range(0, 2) == 0) // make mountains more natural ig
                            {
                                textureDirty = true;
                                ElementGrid[x - 1, y - 1] = ElementGrid[x, y];
                                ElementGrid[x - 1, y - 1].elementX = x - 1;
                                ElementGrid[x - 1, y - 1].elementY = y - 1;
                                ElementGrid[x, y].id = "empty";
                                ElementGrid[x, y].tempurature = 20f;
                                ElementGrid[x, y].lifetime = 0f;

                                pixelBuffer[y * width + x] = ElementGrid[x, y].color;
                                pixelBuffer[y * width + x] = emptyData.colorPalette[Random.Range(0, emptyData.colorPalette.Length)];
                                pixelBuffer[(y - 1) * width + (x - 1)] = ElementGrid[x - 1, y - 1].color;
                        
                                toRemove.Add(pos);
                                toAdd.Add(new Vector2Int(x - 1, y - 1));
                                continue;
                            }
                            else
                            {
                                textureDirty = true;
                                ElementGrid[x + 1, y - 1] = ElementGrid[x, y];
                                ElementGrid[x + 1, y - 1].elementX = x + 1;
                                ElementGrid[x + 1, y - 1].elementY = y - 1;
                                ElementGrid[x, y].id = "empty";
                                ElementGrid[x, y].tempurature = 20f;
                                ElementGrid[x, y].lifetime = 0f;

                                pixelBuffer[y * width + x] = ElementGrid[x, y].color;
                                pixelBuffer[y * width + x] = emptyData.colorPalette[Random.Range(0, emptyData.colorPalette.Length)];
                                pixelBuffer[(y - 1) * width + (x + 1)] = ElementGrid[x + 1, y - 1].color;
                        
                                toRemove.Add(pos);
                                toAdd.Add(new Vector2Int(x + 1, y - 1));
                                continue;
                            }
                        }
                        else if (x > 0 && ElementGrid[x - 1, y - 1].id == "empty")
                        {
                            textureDirty = true;
                            ElementGrid[x - 1, y - 1] = ElementGrid[x, y];
                            ElementGrid[x - 1, y - 1].elementX = x - 1;
                            ElementGrid[x - 1, y - 1].elementY = y - 1;
                            ElementGrid[x, y].id = "empty";
                            ElementGrid[x, y].tempurature = 20f;
							ElementGrid[x, y].lifetime = 0f;

                            pixelBuffer[y * width + x] = ElementGrid[x, y].color;
                            pixelBuffer[y * width + x] = emptyData.colorPalette[Random.Range(0, emptyData.colorPalette.Length)];
                            pixelBuffer[(y - 1) * width + (x - 1)] = ElementGrid[x - 1, y - 1].color;
                        
                            toRemove.Add(pos);
                            toAdd.Add(new Vector2Int(x - 1, y - 1));
                            continue;
                        }
                        else if (x < width - 1 && ElementGrid[x + 1, y - 1].id == "empty")
                        {
                            textureDirty = true;
                            ElementGrid[x + 1, y - 1] = ElementGrid[x, y];
                            ElementGrid[x + 1, y - 1].elementX = x + 1;
                            ElementGrid[x + 1, y - 1].elementY = y - 1;
                            ElementGrid[x, y].id = "empty";
                            ElementGrid[x, y].tempurature = 20f;
							ElementGrid[x, y].lifetime = 0f;

                            pixelBuffer[y * width + x] = ElementGrid[x, y].color;
                            pixelBuffer[y * width + x] = emptyData.colorPalette[Random.Range(0, emptyData.colorPalette.Length)];
                            pixelBuffer[(y - 1) * width + (x + 1)] = ElementGrid[x + 1, y - 1].color;
                        
                            toRemove.Add(pos);
                            toAdd.Add(new Vector2Int(x + 1, y - 1));
                            continue;
                        }
                    }
                }
                else if (eqData.type == ElementType.Liquid)
                {
                    if (y > 0 && (ElementGrid[x, y - 1].id == "empty" || (x > 0 && ElementGrid[x - 1, y - 1].id == "empty") || (x < width - 1 && ElementGrid[x + 1, y - 1].id == "empty")))
                    {
                        if (y > 0 && ElementGrid[x, y - 1].id == "empty")
                        {
                            textureDirty = true;
                            ElementGrid[x, y - 1] = ElementGrid[x, y];
                            ElementGrid[x, y - 1].elementY = y - 1;
                            ElementGrid[x, y].id = "empty";
                            ElementGrid[x, y].tempurature = 20f;
							ElementGrid[x, y].lifetime = 0f;

                            pixelBuffer[y * width + x] = ElementGrid[x, y].color;
                            pixelBuffer[y * width + x] = emptyData.colorPalette[Random.Range(0, emptyData.colorPalette.Length)];
                            pixelBuffer[(y - 1) * width + x] = ElementGrid[x, y - 1].color;
                        
                            toRemove.Add(pos);
                            toAdd.Add(new Vector2Int(x, y - 1));
                            continue;
                        }
                        else if (x > 0 && ElementGrid[x - 1, y - 1].id == "empty")
                        {
                            textureDirty = true;
                            ElementGrid[x - 1, y - 1] = ElementGrid[x, y];
                            ElementGrid[x - 1, y - 1].elementX = x - 1;
                            ElementGrid[x - 1, y - 1].elementY = y - 1;
                            ElementGrid[x, y].id = "empty";
                            ElementGrid[x, y].tempurature = 20f;
							ElementGrid[x, y].lifetime = 0f;

                            pixelBuffer[y * width + x] = ElementGrid[x, y].color;
                            pixelBuffer[y * width + x] = emptyData.colorPalette[Random.Range(0, emptyData.colorPalette.Length)];
                            pixelBuffer[(y - 1) * width + (x - 1)] = ElementGrid[x - 1, y - 1].color;
                        
                            toRemove.Add(pos);
                            toAdd.Add(new Vector2Int(x - 1, y - 1));
                            continue;
                        }
                        else if (x < width - 1 && ElementGrid[x + 1, y - 1].id == "empty")
                        {
                            textureDirty = true;
                            ElementGrid[x + 1, y - 1] = ElementGrid[x, y];
                            ElementGrid[x + 1, y - 1].elementX = x + 1;
                            ElementGrid[x + 1, y - 1].elementY = y - 1;
                            ElementGrid[x, y].id = "empty";
                            ElementGrid[x, y].tempurature = 20f;
							ElementGrid[x, y].lifetime = 0f;

                            pixelBuffer[y * width + x] = ElementGrid[x, y].color;
                            pixelBuffer[y * width + x] = emptyData.colorPalette[Random.Range(0, emptyData.colorPalette.Length)];
                            pixelBuffer[(y - 1) * width + (x + 1)] = ElementGrid[x + 1, y - 1].color;
                        
                            toRemove.Add(pos);
                            toAdd.Add(new Vector2Int(x + 1, y - 1));
                            continue;
                        }
                    }
                    else
                    {
                        if (x > 0 && x < width - 1 && ElementGrid[x + 1, y].id == "empty" && ElementGrid[x - 1, y].id == "empty")
                        {
                            if (Random.Range(0,2) == 0) // random.range's problems strike again! TvT
                            {
                                textureDirty = true;
                                ElementGrid[x + 1, y] = ElementGrid[x, y];
                                ElementGrid[x + 1, y].elementX = x + 1;
                                ElementGrid[x, y].id = "empty";
                                ElementGrid[x, y].tempurature = 20f;
							    ElementGrid[x, y].lifetime = 0f;

                                pixelBuffer[y * width + x] = ElementGrid[x, y].color;
                                pixelBuffer[y * width + x] = emptyData.colorPalette[Random.Range(0, emptyData.colorPalette.Length)];
                                pixelBuffer[y * width + (x + 1)] = ElementGrid[x + 1, y].color;
                        
                                toRemove.Add(pos);
                                toAdd.Add(new Vector2Int(x + 1, y));
                                continue;
                            }
                            else
                            {
                                textureDirty = true;
                                ElementGrid[x - 1, y] = ElementGrid[x, y];
                                ElementGrid[x - 1, y].elementX = x - 1;
                                ElementGrid[x, y].id = "empty";
                                ElementGrid[x, y].tempurature = 20f;
							    ElementGrid[x, y].lifetime = 0f;

                                pixelBuffer[y * width + x] = ElementGrid[x, y].color;
                                pixelBuffer[y * width + x] = emptyData.colorPalette[Random.Range(0, emptyData.colorPalette.Length)];
                                pixelBuffer[y * width + (x - 1)] = ElementGrid[x - 1, y].color;
                        
                                toRemove.Add(pos);
                                toAdd.Add(new Vector2Int(x - 1, y));
                                continue;
                            }
                        }
                        else if (x > 0 && ElementGrid[x - 1, y].id == "empty")
                        {
                            textureDirty = true;
                            ElementGrid[x - 1, y] = ElementGrid[x, y];
                            ElementGrid[x - 1, y].elementX = x - 1;
                            ElementGrid[x, y].id = "empty";
                            ElementGrid[x, y].tempurature = 20f;
							ElementGrid[x, y].lifetime = 0f;

                            pixelBuffer[y * width + x] = ElementGrid[x, y].color;
                            pixelBuffer[y * width + x] = emptyData.colorPalette[Random.Range(0, emptyData.colorPalette.Length)];
                            pixelBuffer[y * width + (x - 1)] = ElementGrid[x - 1, y].color;
                        
                            toRemove.Add(pos);
                            toAdd.Add(new Vector2Int(x - 1, y));
                            continue;
                        }
                        else if (x < width - 1 && ElementGrid[x + 1, y].id == "empty")
                        {
                            textureDirty = true;
                            ElementGrid[x + 1, y] = ElementGrid[x, y];
                            ElementGrid[x + 1, y].elementX = x + 1;
                            ElementGrid[x, y].id = "empty";
                            ElementGrid[x, y].tempurature = 20f;
							ElementGrid[x, y].lifetime = 0f;

                            pixelBuffer[y * width + x] = ElementGrid[x, y].color;
                            pixelBuffer[y * width + x] = emptyData.colorPalette[Random.Range(0, emptyData.colorPalette.Length)];
                            pixelBuffer[y * width + (x + 1)] = ElementGrid[x + 1, y].color;
                        
                            toRemove.Add(pos);
                            toAdd.Add(new Vector2Int(x + 1, y));
                            continue;
                        }
                    }
                }
            }

            //texture.SetPixel(x, y, ElementGrid[x, y].color);
            pixelBuffer[y * width + x] = ElementGrid[x, y].color;
        }

        foreach (var p in toRemove) liveElements.Remove(p);
        foreach (var p in toAdd) liveElements.Add(p);
    }

    void mouseButtonHandler()
    {
        if (Mouse.current != null && Mouse.current.leftButton.isPressed)
        {
            Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                int x = (int)(hit.textureCoord.x * width);
                int y = (int)(hit.textureCoord.y * height);
                if ((x >= 0 && x < width && y >= 0 && y < height) && elementLookup.TryGetValue(equippedID, out ElementRegistryIndex eqData) && elementLookup.TryGetValue("empty",  out ElementRegistryIndex emptyData) && (ElementGrid[x, y].id == "empty" || equippedID == "empty"))
                {
                    textureDirty = true;
                    ElementGrid[x, y].id = eqData.key;
                    ElementGrid[x, y].elementX = x;
                    ElementGrid[x, y].elementY = y;
                    ElementGrid[x, y].color = eqData.colorPalette[Random.Range(0, eqData.colorPalette.Length)];
                    ElementGrid[x, y].tempurature = 20f;
					ElementGrid[x, y].lifetime = 0f;

                    if (equippedID != "empty")
                    {
                        liveElements.Add(new Vector2Int(x, y));
                        pixelBuffer[y * width + x] = ElementGrid[x, y].color;
                        //if (canUpdateGrid == false) // soo annoying how i keep forgetting to put the brackets and only remember after typing the statement so i have to go back and awkardly add it back
                        //{
                        //    pixelBuffer[y * width + x] = ElementGrid[x, y].color;
                        //} // yes i comment out some old code, im an archiver! *gets beaten up by the people at internet archive*
                    }
                    else
                    {
                        liveElements.Remove(new Vector2Int(x, y));
                        pixelBuffer[y * width + x] = ElementGrid[x, y].color;
                        //texture.SetPixel(x, y, ElementGrid[x, y].color);
                    }
                }
            }
        }
    }

    public void Accept_ID_from_input() // used underscores for a different naming style to easily find the function in dropdown menu :P
    {
        equippedID = ID_Input.text;
        ID_Indicator.text = "Currently Selected Element:\n" + equippedID;
    }

    public void Toggle_Pause()
    {
        if (canUpdateGrid == true)
        {
            canUpdateGrid = false;
            Pause_Indicator.text = "PAUSE: TRUE";
        }
        else
        {
            canUpdateGrid = true;
            Pause_Indicator.text = "PAUSE: FALSE";
        }
    }
}
