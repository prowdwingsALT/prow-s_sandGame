using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine;
// for ANYONE that may be reading my code
//s sorry that its messy lmao, im new to cs and working on my organization TvT

public class PointerHandler : MonoBehaviour
{

    public Image Pointer;
    public Image Dot;
    public GameObject Quad;

    private GridSystem gridSys;
    private int width;
    private int height;

    public Vector2 cellSize;
    public Vector2 gridOffest = Vector2.zero;

    private Vector3 originScreen;
    private Vector3 oneTileRight;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    async void Start()
    {
        gridSys = Quad.GetComponent<GridSystem>();
        width = 0;
        height = 0;
        
        while(!gridSys.gridInit)
        {
            await Awaitable.NextFrameAsync();
        }

        print("wait and ye shall recieve");
        
        width = gridSys.width;
        height = gridSys.height;
        cellSize = new Vector2(gridSys.gridTileSizeX, gridSys.gridTileSizeY);
        print(width.ToString() + ", " + height.ToString());
    }

    // Update is called once per frame
    void Update()
    {
        if (Pointer != null && Quad != null && Mouse.current != null)
        {
            Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
            if (Physics.Raycast(ray, out RaycastHit hit) && hit.collider.gameObject == Quad)
            {
                Vector3 localHit = Quad.transform.InverseTransformPoint(hit.point);

                int x = Mathf.FloorToInt((localHit.x + 0.5f) * width);
                int y = Mathf.FloorToInt((localHit.y + 0.5f) * height);

                //Vector2Int cell = new Vector2Int(x, y);
                //Vector3 cellLocalPos = new Vector3(x - 0.5f, y - 0.5f, 0f);
                
                if (x >= 0 && x < width && y >= 0 && y < height)
                {
                    Pointer.GetComponent<Image>().enabled = true;
                    Dot.GetComponent<Image>().enabled = true;
                    Vector3 globalpos = Quad.transform.TransformPoint(new Vector3(((x + 0.5f) / width) - 0.5f, ((y + 0.5f) / height) - 0.5f));
                    //Pointer.transform.position = new Vector2(Mouse.current.position.ReadValue().x, Mouse.current.position.ReadValue().y);
                    Pointer.transform.position = Camera.main.WorldToScreenPoint(new Vector2(globalpos.x, globalpos.y));
                    Dot.transform.position = Pointer.transform.position;

                    return;
                }
                else
                {
                    if (Pointer != null) Pointer.GetComponent<Image>().enabled = false;
                    if (Dot != null) Dot.GetComponent<Image>().enabled = false;
                }
            }
        }
        else
        {
            if (Pointer != null) Pointer.GetComponent<Image>().enabled = false;
            if (Dot != null) Dot.GetComponent<Image>().enabled = false;
        }
        
        if (Pointer != null) Pointer.GetComponent<Image>().enabled = false;
        if (Dot != null) Dot.GetComponent<Image>().enabled = false;
    }


}
