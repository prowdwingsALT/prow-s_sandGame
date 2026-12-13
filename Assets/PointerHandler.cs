using UnityEngine.InputSystem;
using UnityEngine.UI;
using System.Collections.Generic;
using UnityEngine;
using System.Net.Http.Headers;
using System.Threading.Tasks;


public class PointerHandler : MonoBehaviour
{

    public Image Pointer;
    public GameObject Quad;

    private GridSystem gridSys;
    private int width;
    private int height;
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
        print(width.ToString() + ", " + height.ToString());
    }

    // Update is called once per frame
    void Update()
    {
        if (Pointer != null && Quad != null && Mouse.current != null)
        {
            Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                int x = (int)(hit.textureCoord.x * width);
                int y = (int)(hit.textureCoord.y * height);

                if (x >= 0 && x < width && y >= 0 && y < height)
                {
                    Pointer.transform.position = new Vector2(Mouse.current.position.ReadValue().x, Mouse.current.position.ReadValue().y);
                }
                else
                    print("x = " + x.ToString() + ", y = " + y.ToString());
            }
        }
    }
}
