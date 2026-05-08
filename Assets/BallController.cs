using UnityEngine;

public class BallController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float constantSpeed = 5f;
    public float speedBoostOnHit = 2f; // Speed increase when hitting something
    public float slowDownRate = 2f; // How fast it returns to constant speed
    public Vector2 initialDirection = new Vector2(1f, 1f); // Starting direction (X, Z)

    [Header("Bounce Settings")]
    public float minBounceAngle = 15f; // Minimum angle from horizontal/vertical (prevents straight bounces)
    public float randomBounceVariation = 5f; // Random angle variation on each bounce
    public float brickBounceStrength = 1.5f; // Multiplier for bounce strength off bricks (>1 = stronger bounce back)
    [Range(0f, 1f)]
    public float brickBounceDirectness = 0.5f; // 0=natural physics, 1=perfectly perpendicular bounce away

    [Header("Audio")]
    public AudioClip bounceSound;

    private Rigidbody rb;
    private float currentSpeed;
    private bool gameStarted = false;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            Debug.LogError("Ball needs a Rigidbody component!");
            return;
        }

        // Configure rigidbody for top-down physics
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;

        // Use continuous collision detection to prevent tunneling through walls at high speeds
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        
        // Additional settings to prevent tunneling
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        
        // Ensure proper physics material settings
        Collider collider = GetComponent<Collider>();
        if (collider != null && collider.material == null)
        {
            Debug.LogWarning("Ball collider has no physics material assigned. Consider adding one for better collision response.");
        }

        currentSpeed = constantSpeed;
        
        // Don't start disabled anymore - this is now a prefab instantiated by GameManager
    }

    void Update()
    {
        // Only allow launching if game is in Playing state
        if (!gameStarted && GameManager.Instance != null && 
            GameManager.Instance.state == GameManager.GameState.Playing &&
            UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            LaunchBall();
        }
    }

    void FixedUpdate()
    {
        // Pause ball physics when game is paused
        if (GameManager.Instance != null && GameManager.Instance.state != GameManager.GameState.Playing)
        {
            rb.linearVelocity = Vector3.zero;
            return;
        }
        
        if (!gameStarted) return;

        // Gradually slow down to constant speed
        if (currentSpeed > constantSpeed)
        {
            currentSpeed -= slowDownRate * Time.fixedDeltaTime;
            currentSpeed = Mathf.Max(currentSpeed, constantSpeed);
        }

        // Maintain consistent speed with more aggressive clamping to prevent excessive speeds
        if (rb.linearVelocity.magnitude > 0.1f)
        {
            Vector3 clampedVelocity = rb.linearVelocity.normalized * currentSpeed;
            rb.linearVelocity = clampedVelocity;
        }
        
        // Safety check: if ball is moving too fast, clamp it
        float maxSafeSpeed = constantSpeed * 3f; // Allow up to 3x constant speed
        if (rb.linearVelocity.magnitude > maxSafeSpeed)
        {
            rb.linearVelocity = rb.linearVelocity.normalized * maxSafeSpeed;
            Debug.LogWarning($"Ball speed exceeded safe limit, clamped to {maxSafeSpeed}");
        }
    }

    void LaunchBall()
    {
        if (gameStarted)
        {
            Debug.Log("Ball already launched!");
            return;
        }

        gameStarted = true;
        Vector3 direction = new Vector3(initialDirection.x, 0f, initialDirection.y).normalized;
        rb.linearVelocity = direction * constantSpeed;
        Debug.Log($"Ball launched! Direction: {direction}, Speed: {constantSpeed}, Velocity: {rb.linearVelocity}");
    }

    void OnCollisionEnter(Collision collision)
    {
        // Speed boost on any collision
        currentSpeed = constantSpeed + speedBoostOnHit;

        bool isBrick = collision.gameObject.GetComponent<Brick>() != null;

        if (isBrick)
        {
            // Stronger, more direct bounce off bricks
            ApplyBrickBounce(collision);
        }
        else if (!collision.gameObject.CompareTag("Ball"))
        {
            // Only prevent straight bounces on walls, not on bricks
            PreventStraightBounce();
        }

        // Optional: Play bounce sound
        if (bounceSound != null)
        {
            AudioSource.PlayClipAtPoint(bounceSound, transform.position);
        }

        Debug.Log($"Ball hit {collision.gameObject.name}, speed boosted to {currentSpeed}");
    }

    void ApplyBrickBounce(Collision collision)
    {
        // Get the collision normal (direction to bounce away from brick)
        Vector3 normal = collision.contacts[0].normal;

        // Project normal onto XZ plane (ignore Y component for top-down game)
        normal.y = 0;
        normal.Normalize();

        // Calculate natural reflection vector
        Vector3 currentVelocity = rb.linearVelocity;
        Vector3 reflection = Vector3.Reflect(currentVelocity.normalized, normal);

        // Blend between natural reflection and direct perpendicular bounce
        // directness = 0: use natural reflection
        // directness = 1: bounce directly away perpendicular to surface
        Vector3 finalDirection = Vector3.Lerp(reflection, normal, brickBounceDirectness).normalized;

        // Apply stronger bounce with the blended direction
        rb.linearVelocity = finalDirection * currentSpeed * brickBounceStrength;

        Debug.Log($"Brick bounce: normal={normal}, reflection={reflection}, final={finalDirection}, directness={brickBounceDirectness}");
    }
    
    
    void PreventStraightBounce()
    {
        Vector3 velocity = rb.linearVelocity;

        // Get the angle of current trajectory (in XZ plane)
        float angle = Mathf.Atan2(velocity.z, velocity.x) * Mathf.Rad2Deg;

        // Normalize angle to 0-360
        if (angle < 0) angle += 360f;

        // Check if angle is too close to horizontal (0, 90, 180, 270 degrees)
        float closestCardinal = Mathf.Round(angle / 90f) * 90f;
        float angleFromCardinal = Mathf.Abs(angle - closestCardinal);

        // If too close to a cardinal direction, add correction
        if (angleFromCardinal < minBounceAngle)
        {
            float correction = minBounceAngle - angleFromCardinal;
            // Randomly decide which direction to correct
            if (Random.value > 0.5f) correction = -correction;

            angle = closestCardinal + correction;
            Debug.Log($"Corrected angle from {angleFromCardinal:F1}° to cardinal to {correction:F1}°");
        }

        // Add small random variation to break up patterns
        angle += Random.Range(-randomBounceVariation, randomBounceVariation);

        // Convert back to velocity
        float angleRad = angle * Mathf.Deg2Rad;
        Vector3 newDirection = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad));
        rb.linearVelocity = newDirection * velocity.magnitude;
    }

    // Public method to reset the ball
    public void ResetBall(Vector3 position)
    {
        gameStarted = false;
        transform.position = position;
        rb.linearVelocity = Vector3.zero;
        currentSpeed = constantSpeed;
    }
    
    // Public method to be called by GameManager when ball is spawned
    public void EnableAndLaunch()
    {
        // Ball is already active when instantiated from prefab
        Invoke(nameof(LaunchBall), 1f); // Small delay before launch
    }
}
