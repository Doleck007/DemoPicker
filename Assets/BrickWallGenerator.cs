using UnityEngine;

public class BrickWallGenerator : MonoBehaviour
{
    [Header("Brick Settings")]
    public GameObject brickPrefab;
    public float brickHeightOffset = 0f; // Adjust Y position of all bricks

    [Header("Circle Settings")]
    public Vector3 centerPoint = new Vector3(0f, 0f, 0f);
    public int numberOfCircleFormations = 4; // How many separate circular brick formations
    public float formationSeparationRadius = 5f; // Distance from center to place formations
    public int numberOfRows = 1; // Rings per formation
    public float innerRadius = 0.75f;
    public float rowSpacing = 0.3f;
    public int brickCount = 12;
    public bool scaleRowBrickCount = true; // Increase brick count for outer rows
    public float startAngle = 0f; // 3 o'clock position
    public bool clockwise = true;
    public float rowAngleOffset = 15f; // Offset each row's starting angle (0 = aligned, 15 = half-brick stagger for 12 bricks)

    [Header("Brick Scaling")]
    public bool scaleBricks = false;
    public float brickScaleFactor = 1f; // Scale bricks uniformly per row if needed

    [Header("Brick Rotation")]
    public float yRotationOffset = 0f; // Fine-tune Y rotation if needed

    [Header("Colors")]
    public Color[] brickColors;
    public bool randomizeColors = true;

    [Header("Center Circle")]
    public bool showCenterCircle = true;
    public GameObject centerCirclePrefab; // Optional prefab - if null, creates default cylinder
    public float centerCircleRadius = 0.8f;
    public Color centerCircleColor = Color.black;
    public string playerName = "Player";
    public Color textColor = Color.white;
    public int textFontSize = 40;
    public Vector3 textRotation = new Vector3(90f, 0f, 0f); // Adjust text rotation if needed

    void Start()
    {
        // Don't auto-generate - wait for GameManager to call GenerateWall()
    }
    
    public void GenerateWall(System.Collections.Generic.List<string> playerNames = null)
    {
        if (brickPrefab == null)
        {
            Debug.LogError("Brick prefab is not assigned!");
            return;
        }

        ClearExistingBricks();

        // Use player names count if provided, otherwise use numberOfCircleFormations
        int formationCount = playerNames != null && playerNames.Count > 0 
            ? playerNames.Count 
            : numberOfCircleFormations;

        // Generate multiple circular formations
        for (int formation = 0; formation < formationCount; formation++)
        {
            // Calculate position for this formation
            Vector3 formationCenter;
            if (formationCount == 1)
            {
                // Single formation at center
                formationCenter = centerPoint;
            }
            else
            {
                // Multiple formations arranged in a circle
                float formationAngle = (360f / formationCount) * formation;
                float formationAngleRad = formationAngle * Mathf.Deg2Rad;
                float x = centerPoint.x + formationSeparationRadius * Mathf.Cos(formationAngleRad);
                float z = centerPoint.z + formationSeparationRadius * Mathf.Sin(formationAngleRad);
                formationCenter = new Vector3(x, centerPoint.y, z);
            }

            // Generate concentric rows for this formation
            for (int row = 0; row < numberOfRows; row++)
            {
                float currentRadius = innerRadius + (row * rowSpacing);
                int currentBrickCount = brickCount;

                // Optionally scale brick count based on circumference
                if (scaleRowBrickCount && row > 0)
                {
                    currentBrickCount = Mathf.RoundToInt(brickCount * (currentRadius / innerRadius));
                }

                // Calculate the starting angle for this row with offset
                float rowStartAngle = startAngle + (row * rowAngleOffset);

                for (int i = 0; i < currentBrickCount; i++)
                {
                    float angleStep = 360f / currentBrickCount;
                    float angle = rowStartAngle + (clockwise ? angleStep * i : -angleStep * i);
                    float posAngle = rowStartAngle + (clockwise ? -angleStep * i : angleStep * i);

                    Vector3 position = CalculateBrickPosition(posAngle, currentRadius, formationCenter);
                    Quaternion rotation = CalculateBrickRotation(angle);

                    GameObject brick = Instantiate(brickPrefab, position, rotation, transform);
                    brick.name = $"Brick_F{formation}_R{row}_{i}";

                    // Optionally scale brick
                    if (scaleBricks)
                    {
                        brick.transform.localScale = Vector3.one * brickScaleFactor;
                    }

                    // Assign colors
                    if (brickColors.Length > 0)
                    {
                        Renderer renderer = brick.GetComponent<Renderer>();
                        if (renderer != null)
                        {
                            if (randomizeColors)
                            {
                                renderer.material.color = brickColors[Random.Range(0, brickColors.Length)];
                            }
                            else
                            {
                                // Use modulo to cycle through colors in order
                                renderer.material.color = brickColors[i % brickColors.Length];
                            }
                        }
                    }
                }
            }

            // Generate center circle for this formation
            if (showCenterCircle)
            {
                string nameForCircle = playerNames != null && formation < playerNames.Count 
                    ? playerNames[formation] 
                    : playerName;
                GenerateCenterCircle(formationCenter, formation, nameForCircle);
            }
        }
    }

    void GenerateCenterCircle(Vector3 formationCenter, int formationIndex, string name)
    {
        GameObject circle;

        if (centerCirclePrefab != null)
        {
            Debug.Log($"Using custom center circle prefab for formation {name}");
            // Use custom prefab
            circle = Instantiate(centerCirclePrefab, formationCenter, Quaternion.identity, transform);
            circle.name = $"CenterCircle_F{formationIndex}";

            // Scale the prefab based on centerCircleRadius
            //float scale = centerCircleRadius / 0.5f; // Assuming prefab is designed for radius 0.5
            //circle.transform.localScale = Vector3.one * scale;
        }
        else
        {
            // Create default cylinder
            circle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            circle.name = $"CenterCircle_F{formationIndex}";
            circle.transform.parent = transform;
            circle.transform.position = formationCenter;
            circle.transform.localScale = new Vector3(centerCircleRadius * 2f, 0.05f, centerCircleRadius * 2f);

            // Set color for default cylinder
            Renderer circleRenderer = circle.GetComponent<Renderer>();
            if (circleRenderer != null)
            {
                circleRenderer.material.color = centerCircleColor;
            }
        }

        // First, remove any CenterCircle components from children to avoid conflicts
        CenterCircle[] allCenterCircleComponents = circle.GetComponentsInChildren<CenterCircle>();
        foreach (CenterCircle comp in allCenterCircleComponents)
        {
            if (comp.gameObject != circle)
            {
                Debug.Log($"Removing CenterCircle component from child object: {comp.gameObject.name}");
                Destroy(comp);
            }
        }
        
        // Get or add the CenterCircle component on the root object only
        CenterCircle centerCircleScript = circle.GetComponent<CenterCircle>();
        if (centerCircleScript == null)
        {
            Debug.Log($"CenterCircle component not found on {circle.name}, adding one");
            centerCircleScript = circle.AddComponent<CenterCircle>();
        }
        else
        {
            Debug.Log($"Found existing CenterCircle component on {circle.name}");
        }
        
        // IMPORTANT: Set the player name immediately after instantiation
        centerCircleScript.playerName = name;
        Debug.Log($"Set playerName to '{name}' on {circle.name} - VERIFIED: {centerCircleScript.playerName}");

        // Search recursively for "PlayerName" transform (it's nested inside Canvas)
        Transform playerNameTransform = FindChildRecursive(circle.transform, "PlayerName");
        
        if (playerNameTransform != null)
        {
            // Try TextMeshProUGUI first (for UI Canvas), then TextMeshPro
            TMPro.TextMeshProUGUI tmpTextUI = playerNameTransform.GetComponent<TMPro.TextMeshProUGUI>();
            if (tmpTextUI != null)
            {
                tmpTextUI.text = name;
                //Debug.Log($"Set player name '{name}' on TextMeshProUGUI in center circle {formationIndex}");
            }
            else
            {
                TMPro.TextMeshPro tmpText = playerNameTransform.GetComponent<TMPro.TextMeshPro>();
                if (tmpText != null)
                {
                    tmpText.text = name;
                    //Debug.Log($"Set player name '{name}' on TextMeshPro in center circle {formationIndex}");
                }
                else
                {
                    //Debug.LogWarning($"PlayerName found but no TextMeshPro component on it for circle {formationIndex}");
                }
            }
        }
        else
        {
           // Debug.LogWarning($"No 'PlayerName' object found in center circle {formationIndex} hierarchy");
        }
    }

    Vector3 CalculateBrickPosition(float angleDegrees, float currentRadius, Vector3 formationCenter)
    {
        float angleRadians = angleDegrees * Mathf.Deg2Rad;
        float x = formationCenter.x + currentRadius * Mathf.Cos(angleRadians);
        float z = formationCenter.z + currentRadius * Mathf.Sin(angleRadians);
        float y = formationCenter.y + brickHeightOffset;

        return new Vector3(x, y, z);
    }

    Quaternion CalculateBrickRotation(float angleDegrees)
    {
        // Rotate around Y axis - each brick rotates to face tangent to circle
        return Quaternion.Euler(0f, angleDegrees + yRotationOffset, 0f);
    }
    
    void ClearExistingBricks()
    {
        // Clear in reverse order to avoid issues with collection modification
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
#if UNITY_EDITOR
            if (!Application.isPlaying)
                DestroyImmediate(child.gameObject);
            else
#endif
                Destroy(child.gameObject);
        }
    }
    
    // Helper method to recursively search for a child by name
    Transform FindChildRecursive(Transform parent, string childName)
    {
        // Check direct children first
        Transform result = parent.Find(childName);
        if (result != null) return result;
        
        // Search recursively in all children
        foreach (Transform child in parent)
        {
            result = FindChildRecursive(child, childName);
            if (result != null) return result;
        }
        
        return null;
    }
    
    // Public method to clear all generated bricks and circles
    public void ClearAll()
    {
        ClearExistingBricks();
        Debug.Log("All bricks and center circles cleared");
    }
    
    // Call this from the inspector or code to regenerate
    [ContextMenu("Regenerate Wall")]
    public void RegenerateWall()
    {
        GenerateWall();
    }
}