using UnityEngine;

public class BoundaryWalls : MonoBehaviour
{
    [Header("Boundary Settings")]
    public float playAreaWidth = 20f;
    public float playAreaHeight = 20f;
    public float wallThickness = 0.5f;
    public float wallHeight = 2f;
    public bool showWalls = false; // Set to true to see the walls

    [Header("Physics Material")]
    public PhysicsMaterial wallPhysicsMaterial; // Assign your bouncy physics material

    void Start()
    {
        GenerateBoundaryWalls();
    }

    void GenerateBoundaryWalls()
    {
        // Clear existing walls
        foreach (Transform child in transform)
        {
            Destroy(child.gameObject);
        }

        // Create 4 walls: North, South, East, West
        CreateWall("NorthWall", new Vector3(0, wallHeight / 2, playAreaHeight / 2), new Vector3(playAreaWidth, wallHeight, wallThickness));
        CreateWall("SouthWall", new Vector3(0, wallHeight / 2, -playAreaHeight / 2), new Vector3(playAreaWidth, wallHeight, wallThickness));
        CreateWall("EastWall", new Vector3(playAreaWidth / 2, wallHeight / 2, 0), new Vector3(wallThickness, wallHeight, playAreaHeight));
        CreateWall("WestWall", new Vector3(-playAreaWidth / 2, wallHeight / 2, 0), new Vector3(wallThickness, wallHeight, playAreaHeight));
    }

    void CreateWall(string name, Vector3 position, Vector3 size)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.parent = transform;
        wall.transform.localPosition = position;
        wall.transform.localScale = size;

        // Add box collider
        BoxCollider collider = wall.GetComponent<BoxCollider>();
        if (wallPhysicsMaterial != null)
        {
            collider.material = wallPhysicsMaterial;
        }

        // Make walls invisible if desired
        if (!showWalls)
        {
            Renderer renderer = wall.GetComponent<Renderer>();
            renderer.enabled = false;
        }
    }

    [ContextMenu("Regenerate Walls")]
    void RegenerateWalls()
    {
        GenerateBoundaryWalls();
    }

    // Draw gizmos to visualize the play area
    void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(transform.position, new Vector3(playAreaWidth, 0.1f, playAreaHeight));
    }
}
