using UnityEngine;

public class CenterCircle : MonoBehaviour
{
    public string playerName = "Player";
    
    [Header("Materials")]
    [Tooltip("Material to use when circle is active (before being hit).")]
    public Material activeMaterial;
    
    [Tooltip("Material to use when circle is inactive (after being hit).")]
    public Material inactiveMaterial;
    
    private bool hasBeenHit = false;

    void Start()
    {
        // Add collision forwarders to any child objects with colliders
        foreach (Collider col in GetComponentsInChildren<Collider>())
        {
            if (col.gameObject != gameObject)
            {
                // Add forwarder to child if it doesn't have one
                if (col.GetComponent<CenterCircleCollisionForwarder>() == null)
                {
                    col.gameObject.AddComponent<CenterCircleCollisionForwarder>().parent = this;
                }
            }
        }
        
        // Set initial active material
        SetMaterial(activeMaterial);
    }

    void OnCollisionEnter(Collision collision)
    {
        HandleBallCollision(collision.gameObject);
    }

    public void HandleBallCollision(GameObject other)
    {
        // Only pause game on first hit
        if (hasBeenHit) return;
        
        if (other.CompareTag("Ball"))
        {
            hasBeenHit = true;
            
            // Change to inactive color
            SetMaterial(inactiveMaterial);
            
            GameManager gameManager = FindFirstObjectByType<GameManager>();
            if (gameManager != null)
            {
                gameManager.OnCenterCircleHit(playerName, other);
            }
            
            Debug.Log($"Center circle '{playerName}' has been hit and changed to inactive color");
        }
    }
    
    void SetMaterial(Material material)
    {
        if (material == null) return;
        
        // Apply material to all renderers on this object and its children
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        foreach (Renderer renderer in renderers)
        {
            renderer.material = material;
        }
    }
}

// Helper class to forward collisions from child objects to parent CenterCircle
public class CenterCircleCollisionForwarder : MonoBehaviour
{
    [HideInInspector]
    public CenterCircle parent;

    void OnCollisionEnter(Collision collision)
    {
        if (parent != null)
        {
            parent.HandleBallCollision(collision.gameObject);
        }
    }
}
