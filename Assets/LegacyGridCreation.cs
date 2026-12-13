using UnityEngine;

public class GridCreation : MonoBehaviour


{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public GameObject tileObject;
    public int gridSizeX;
    public int gridSizeY;

    float tileSizeX = 1.0f; // default size value
    float tileSizeY = 1.0f; // you'll never guess


    //public GridTile GridTile;
    void Start()
    {
        print("initializing grid"); // something i dont like bout cs is how u gotta do stuff in either Start() or Update(), theres no inbetween.

        tileSizeX = tileObject.transform.lossyScale.x;
        tileSizeY = tileObject.transform.lossyScale.y;


        float startX = -(gridSizeX * tileSizeX) / 2f + (tileSizeX / 2f);
        float startY = -(gridSizeY * tileSizeY) / 2f + (tileSizeY / 2f);
        for (int x = 0; x < gridSizeX; x++)
        {
            for (int y = 0; y < gridSizeY; y++)

            {
                print("x = " + x.ToString() + ", y = " + y.ToString());

                GameObject currentTile = Instantiate(tileObject, new Vector2(startX + (x * tileSizeX), startY + (y * tileSizeY)), Quaternion.identity);
                currentTile.name = "tile_" + x.ToString() + "," + y.ToString(); // god i can never remember adding these stupid ;s
                currentTile.transform.SetParent(transform);

                GridTile gt = currentTile.GetComponent<GridTile>();

                if (gt != null) // if (gt ~= nil) then -- (sorry i cant help it my mind defaults to luau T^T)
                {
                    gt.tileX = x;
                    gt.tileY = y;
                } // end
            }
        }

        Destroy(tileObject, 0.0f); // dang, they cant even get the gameObjects to destroy themselves, gotta get someone else to


    }

    // Update is called once per frame -- wooaahhhh really?! cs scripts in unity come with actually useful stuff pre-written omg!!
    void Update()
    {
        
    }
}
