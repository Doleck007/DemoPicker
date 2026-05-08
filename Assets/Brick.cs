using UnityEngine;

public class Brick : MonoBehaviour
{
    [Header("Destruction")]
    public GameObject destructionEffect; // Optional particle effect
    public AudioClip breakSound; // Optional sound effect

    void Start()
    {
        // Ensure proper collision detection for bricks
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            // If brick has a rigidbody, set it to continuous detection
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        // Check if the ball hit the brick
        if (collision.gameObject.CompareTag("Ball"))
        {
            // Optional: Spawn destruction effect
            if (destructionEffect != null)
            {
                Instantiate(destructionEffect, transform.position, Quaternion.identity);
            }

            // Optional: Play sound
            if (breakSound != null)
            {
                AudioSource.PlayClipAtPoint(breakSound, transform.position);
            }

            // Destroy the brick
            Destroy(gameObject);
        }
    }
}
