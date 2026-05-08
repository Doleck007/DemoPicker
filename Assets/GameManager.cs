using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;     // for Button
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public enum GameState { Setup, Playing, Paused, Result }

    [System.Serializable]
    public class RunConfig
    {
        public List<string> names = new List<string>();
        public int bricksPerRing = 10;
        public float ringRadius = 4f;
        public float formationSeparationRadius = 5f;
        public int ballCount = 1;
        public float ballSpeed = 10f;
        public int seed = 0; // 0 = random each run
    }

    [Header("State")]
    public GameState state = GameState.Setup;
    public RunConfig config = new RunConfig();

    // ---------- SETUP UI ----------
    [Header("Setup UI")]
    [Tooltip("Panel that contains the name / config inputs and GO button.")]
    public GameObject setupPanel;

    [Tooltip("Multiline TMP_InputField: one name per line.")]
    public TMP_InputField namesInput;

    [Tooltip("Optional: bricks per ring input. Leave null to use default.")]
    public TMP_InputField bricksPerRingInput;

    [Tooltip("Optional: ring radius input. Leave null to use default.")]
    public TMP_InputField ringRadiusInput;

    [Tooltip("Optional: formation separation radius input. Leave null to use default.")]
    public TMP_InputField formationSeparationRadiusInput;

    [Tooltip("Optional: ball count input. Leave null to use default.")]
    public TMP_InputField ballCountInput;

    [Tooltip("Optional: ball speed input. Leave null to use default.")]
    public TMP_InputField ballSpeedInput;

    [Tooltip("Optional: seed input (0 = random). Leave null to use default.")]
    public TMP_InputField seedInput;

    [Tooltip("Optional: error text for setup validation.")]
    public TMP_Text setupErrorText;

    [Header("Setup Buttons")]
    [Tooltip("GO button in the SetupPanel.")]
    public Button goButton;

    [Header("Message Panel Buttons")]
    [Tooltip("Next button on the MessagePanel (for center circle hits).")]
    public Button nextButton;
    
    [Tooltip("Text component of the Next button (to change between 'Next' and 'End').")]
    public TMP_Text nextButtonText;

    // ---------- GAMEPLAY UI ----------
    [Header("Gameplay UI References")]
    [Tooltip("Panel used to show 'X is up!' messages.")]
    public GameObject messagePanel;

    [Tooltip("TMP text used for the message content.")]
    public TextMeshProUGUI messageText;

    [Header("Pause Settings")]
    [Tooltip("How long to pause when showing the message (if not waiting for key).")]
    public float pauseDuration = 2f;

    [Tooltip("If true, wait for spacebar to resume; otherwise auto-resume after pauseDuration.")]
    public bool requireKeyPress = true;

    // ---------- GAMEPLAY HOOKS ----------
    [Header("Gameplay Hooks")]
    [Tooltip("Reference to the BrickWallGenerator script.")]
    public BrickWallGenerator brickWallGenerator;

    [Header("Ball Settings")]
    [Tooltip("Ball prefab with BallController component attached.")]
    public GameObject ballPrefab;

    [Tooltip("Position where new balls spawn.")]
    public Vector3 ballSpawnPosition = new Vector3(0f, 0.5f, 0f);

    private bool isPaused = false;
    private GameObject currentBall;
    private int circlesHit = 0;

    // =========================
    // LIFECYCLE
    // =========================

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        // Wire the GO button automatically if assigned
        if (goButton != null)
        {
            goButton.onClick.AddListener(OnClickGo);
        }
        else
        {
            Debug.LogWarning("GameManager: goButton is not assigned in the Inspector.");
        }

        // Wire the Next button if assigned
        if (nextButton != null)
        {
            nextButton.onClick.AddListener(OnClickNext);
            nextButton.gameObject.SetActive(false); // Hide initially
        }
        else
        {
            Debug.LogWarning("GameManager: nextButton is not assigned in the Inspector.");
        }

        // sanity check some important refs
        if (setupPanel == null) Debug.LogWarning("GameManager: setupPanel not assigned.");
        if (namesInput == null) Debug.LogWarning("GameManager: namesInput not assigned.");
        if (messagePanel == null) Debug.LogWarning("GameManager: messagePanel not assigned.");
        if (messageText == null) Debug.LogWarning("GameManager: messageText not assigned.");

        ShowSetup();
    }

    void Update()
    {
        // Only allow spacebar resume if we're paused due to message pause
        if (isPaused && requireKeyPress && Input.GetKeyDown(KeyCode.Space))
        {
            ResumeGame();
        }
    }

    // =========================
    // SETUP FLOW
    // =========================

    public void ShowSetup()
    {
        state = GameState.Setup;

        // Ensure time is running in the menu
        Time.timeScale = 1f;
        isPaused = false;

        if (setupPanel != null) setupPanel.SetActive(true);
        if (messagePanel != null) messagePanel.SetActive(false);

        SetGameplayEnabled(false);
        ClearSetupError();
    }

    // Called either by the GO button (via OnClick) or manually
    public void OnClickGo()
    {
        ClearSetupError();

        var names = ParseNames(namesInput != null ? namesInput.text : "");

        if (names.Count < 2)
        {
            SetSetupError("Enter at least 2 names (one per line).");
            return;
        }

        config.names = names;
        config.bricksPerRing = ReadInt(bricksPerRingInput, 24);
        config.ringRadius = ReadFloat(ringRadiusInput, 4f);
        config.formationSeparationRadius = ReadFloat(formationSeparationRadiusInput, 5f);
        config.ballCount = Mathf.Clamp(ReadInt(ballCountInput, 1), 1, 10);
        config.ballSpeed = Mathf.Clamp(ReadFloat(ballSpeedInput, 10f), 1f, 50f);
        config.seed = ReadInt(seedInput, 0);

        StartRun();
    }

    void StartRun()
    {
        state = GameState.Playing;
        circlesHit = 0; // Reset counter for new game

        if (setupPanel != null) setupPanel.SetActive(false);
        if (messagePanel != null) messagePanel.SetActive(false);

        // Seed random (if you use Random.Range anywhere for launch/spawns)
        if (config.seed == 0) Random.InitState(System.Environment.TickCount);
        else Random.InitState(config.seed);

        // Generate the brick wall with player names and config settings
        if (brickWallGenerator != null)
        {
            // Apply config settings to brick generator
            brickWallGenerator.brickCount = config.bricksPerRing;
            brickWallGenerator.innerRadius = config.ringRadius;
            brickWallGenerator.formationSeparationRadius = config.formationSeparationRadius;
            
            brickWallGenerator.GenerateWall(config.names);
            Debug.Log($"Brick wall generated with {config.names.Count} player formations, {config.bricksPerRing} bricks per ring, radius {config.ringRadius}, separation {config.formationSeparationRadius}!");
        }
        else
        {
            Debug.LogWarning("GameManager: brickWallGenerator not assigned!");
        }

        // Spawn and launch the first ball
        SpawnNewBall();

        ShowMessage($"Starting: {config.names.Count} players");

        // Optional: auto-hide quickly if you don't want a full pause
        if (!requireKeyPress)
            Invoke(nameof(HideMessageOnly), 0.9f);
    }

    void SetGameplayEnabled(bool enabled)
    {
        // This method is kept for backward compatibility but is now mostly unused
        // Game control is now handled directly in StartRun() via brickWallGenerator and ballController
        if (enabled)
        {
            Debug.Log("Game enabled!");
        }
    }

    // =========================
    // EXISTING PAUSE/MESSAGE FLOW
    // =========================

    public void OnCenterCircleHit(string playerName, GameObject ball)
    {
        // Only respond during gameplay
        if (state != GameState.Playing) return;
        if (isPaused) return;

        // Increment hit counter
        circlesHit++;
        
        // Remove the ball
        if (ball != null)
        {
            Destroy(ball);
            currentBall = null;
            Debug.Log("Ball destroyed after hitting center circle");
        }

        // Check if this is the last circle
        bool isLastCircle = (circlesHit >= config.names.Count);
        
        // Update button text based on whether this is the last circle
        if (nextButtonText != null)
        {
            nextButtonText.text = isLastCircle ? "End" : "Next";
        }
        
        // Show message with Next/End button
        ShowMessage($"{playerName} is up!");
        PauseGame();

        // Show button
        if (nextButton != null)
        {
            nextButton.gameObject.SetActive(true);
        }
        
        Debug.Log($"Circle hit: {circlesHit}/{config.names.Count} - Button shows: {(isLastCircle ? "End" : "Next")}");
    }

    public void OnClickNext()
    {
        // Hide button
        if (nextButton != null)
        {
            nextButton.gameObject.SetActive(false);
        }

        // Check if all circles have been hit
        if (circlesHit >= config.names.Count)
        {
            // Game is over, return to setup
            EndGame();
        }
        else
        {
            // Continue playing - spawn new ball and resume game
            SpawnNewBall();
            ResumeGame();
        }
    }
    
    void EndGame()
    {
        Debug.Log("Game ended - all circles hit!");
        
        // Destroy current ball if it exists
        if (currentBall != null)
        {
            Destroy(currentBall);
            currentBall = null;
        }
        
        // Clear all bricks and circles
        if (brickWallGenerator != null)
        {
            brickWallGenerator.ClearAll();
        }
        
        // Reset state and return to setup
        circlesHit = 0;
        ShowSetup();
    }

    void SpawnNewBall()
    {
        if (ballPrefab == null)
        {
            Debug.LogWarning("GameManager: ballPrefab not assigned, cannot spawn new ball!");
            return;
        }

        // Create new ball at spawn position from prefab
        GameObject newBall = Instantiate(ballPrefab, ballSpawnPosition, Quaternion.identity);
        currentBall = newBall;
        
        // Ensure ball has correct tag (important for collision detection)
        if (!newBall.CompareTag("Ball"))
        {
            newBall.tag = "Ball";
            Debug.Log("Set ball tag to 'Ball'");
        }
        
        // Verify Rigidbody settings are correct
        Rigidbody rb = newBall.GetComponent<Rigidbody>();
        if (rb != null)
        {
            // Force continuous dynamic collision detection
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            
            // Ensure physics is properly configured
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
            
            Debug.Log($"Ball Rigidbody configured: CollisionMode={rb.collisionDetectionMode}, Interpolation={rb.interpolation}, Layer={newBall.layer}");
        }
        
        // Verify Collider settings
        Collider ballCollider = newBall.GetComponent<Collider>();
        if (ballCollider != null)
        {
            Debug.Log($"Ball Collider: Type={ballCollider.GetType().Name}, IsTrigger={ballCollider.isTrigger}, Material={ballCollider.material?.name ?? "None"}");
            
            // Ensure collider is not a trigger
            if (ballCollider.isTrigger)
            {
                ballCollider.isTrigger = false;
                Debug.LogWarning("Ball collider was set to trigger - fixed!");
            }
        }

        // Get the BallController component and configure it
        BallController newBallController = newBall.GetComponent<BallController>();
        if (newBallController != null)
        {
            // Apply ball speed from config
            newBallController.constantSpeed = config.ballSpeed;
            newBallController.EnableAndLaunch();
            Debug.Log($"New ball spawned at {ballSpawnPosition} with speed {config.ballSpeed} and will launch soon!");
        }
        else
        {
            Debug.LogWarning("GameManager: Ball prefab doesn't have a BallController component!");
        }
    }

    void ShowMessage(string message)
    {
        if (messageText == null)
        {
            Debug.LogError("GameManager: messageText is NOT assigned.");
            return;
        }

        if (messagePanel == null)
        {
            Debug.LogError("GameManager: messagePanel is NOT assigned.");
            return;
        }

        messageText.text = message;
        messagePanel.SetActive(true);

        Debug.Log($"[MESSAGE] {message}");
    }

    void HideMessageOnly()
    {
        if (messagePanel != null) messagePanel.SetActive(false);
    }

    void PauseGame()
    {
        isPaused = true;
        state = GameState.Paused;
        Time.timeScale = 0f;
    }

    void ResumeGame()
    {
        isPaused = false;
        state = GameState.Playing;
        Time.timeScale = 1f;

        if (messagePanel != null)
        {
            messagePanel.SetActive(false);
        }

        CancelInvoke(nameof(ResumeGame));
    }

    public void ManualResume()
    {
        ResumeGame();
    }

    // =========================
    // HELPERS
    // =========================

    List<string> ParseNames(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return new List<string>();

        var lines = raw
            .Split('\n')
            .Select(s => s.Trim())
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .ToList();

        // de-dupe case-insensitive
        var unique = new List<string>();
        var seen = new HashSet<string>();
        foreach (var n in lines)
        {
            var key = n.ToLowerInvariant();
            if (seen.Add(key)) unique.Add(n);
        }
        return unique;
    }

    int ReadInt(TMP_InputField f, int def)
        => (f != null && int.TryParse(f.text, out var v)) ? v : def;

    float ReadFloat(TMP_InputField f, float def)
        => (f != null && float.TryParse(f.text, out var v)) ? v : def;

    void SetSetupError(string msg)
    {
        if (setupErrorText != null) setupErrorText.text = msg;
        Debug.LogWarning(msg);
    }

    void ClearSetupError()
    {
        if (setupErrorText != null) setupErrorText.text = "";
    }
}
