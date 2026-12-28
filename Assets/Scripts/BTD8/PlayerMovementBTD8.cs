using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem; 

public class PlayerMovementBTD8 : MonoBehaviour
{
    public enum OpenExplorationVehicle {Walking, Scooter, F150};
    [SerializeField] public GameObject mainCamera;
    private CharacterController controller;

    private Vector3 playerVelocity = new(0,0,0);
    private bool groundedPlayer;

    private float jumpHeight = 2.0f;
    private float gravityValue = -16f;

    private float jumpVelocity;

    //private float playerMass = 120;

    public static float mouseSensitivity = 1;


    private float interactDistance = 5f;

    private float defaultFieldOfView;
    private float fieldOfViewMultiplier = 1.18f;
    private float fastFieldOfView;


    private readonly KeyCode runKey = KeyCode.LeftShift;
    private readonly KeyCode pushKey = KeyCode.Mouse0;
    private readonly KeyCode pullKey = KeyCode.Mouse1;

    [SerializeField] private GameObject crosshair;
    [SerializeField] private GameObject bigCrosshair;

    [SerializeField] public GameObject bodySlamSound;

    public float timeSinceLastKick;
    private float timeSinceGrounded;
    private float timeSinceLanded;

    public bool movementLocked;

    public bool autoBunnyHopping = false;

    private Vector3 initialPosition = Vector3.zero;
    private Quaternion initialRotation = Quaternion.identity;

    [SerializeField] private GameObject leftLeg;
    [SerializeField] private GameObject rightLeg;
    [SerializeField] private GameObject leftArm;
    [SerializeField] private GameObject rightArm;

    public OpenExplorationVehicle vehicle;

    [Header("Scooter Stats")]
    public Vector3 velocityScooter;
    public float gravityScooter = 32f;
    [SerializeField] private float acceleration = 1000f; // Acceleration rate
    [SerializeField] private float maxSpeed = 420f; // Maximum speed
    [SerializeField] private float brakeForce = 666f; // Braking power
    [SerializeField] private float friction = 0.98f; // Simulated drag
    [SerializeField] private float speedMultiplier = 20f; // Speed boost with Shift

    public float currentSpeed = 0f;
    public float groundCheckDistance = 1f;
    public LayerMask groundMask;
    public Vector3 lastPosition;
    [SerializeField] private bool isGroundedScooter;

    [Header("Scooter Rotation Settings")]
    public float rotationSpeed = 360f;   // degrees per second
    public float manualRotationSpeed = 30f;   // degrees per second

    [Header("Scooter Smoothing")]
    public float normalLerpSpeed = 10f;  // how quickly ground normal smooths

    private Vector3 smoothedNormal = Vector3.up;

    private Vector3 checkStartPosition;
    private float checkStartTime;

    [Header("BTD8 Stuff")]
    [SerializeField] private GameObject towerPlaceIndicator;
    [SerializeField] private GameObject basicTower;
    [SerializeField] private LayerMask towerPlacementMask = ~(1 << 2);
    [SerializeField, Min(1f)] private float towerPlacementRange = 80f;
    [SerializeField, Min(0f)] private float towerFootprintRadius = 1.5f;
    [SerializeField, Min(0f)] private float minTowerSpacing = 2.5f;
    [SerializeField, Range(0f, 1f)] private float minPlacementNormalY = 0.55f;
    [SerializeField] private float indicatorSurfaceOffset = 0.02f;
    [SerializeField] private bool tintPlacementIndicator = true;
    [SerializeField] private Color validPlacementColor = new Color(0.25f, 1f, 0.35f, 1f);
    [SerializeField] private Color invalidPlacementColor = new Color(1f, 0.25f, 0.25f, 1f);

    [Header("Cursor Mode")]
    [Tooltip("Toggles between FPS cursor-locked mode and free-cursor UI mode.")]
    [SerializeField] private KeyCode cursorModeToggleKey = KeyCode.Tab;
    [SerializeField] private bool startInCursorMode = false;

    private readonly List<GameObject> placedTowers = new List<GameObject>();
    private Renderer[] towerIndicatorRenderers;
    private MaterialPropertyBlock towerIndicatorBlock;
    private GameObject placementIndicatorInstance;
    private GameObject placementIndicatorSourcePrefab;
    private bool placementIndicatorOwned;
    private bool placementModeActive;
    private string placementTowerName;
    private GameObject placementTowerPrefab;
    private bool hasPlacementTarget;
    private bool towerPlacementValid;
    private Vector3 towerPlacementPoint;
    private Quaternion towerPlacementRotation = Quaternion.identity;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    public IReadOnlyList<GameObject> PlacedTowers => placedTowers;
    public GameObject BasicTowerPrefab => basicTower;
    public bool CursorModeUnlocked { get; private set; }
    public KeyCode CursorModeToggleKey => cursorModeToggleKey;
    public bool PlacementModeActive => placementModeActive;
    public bool HasPlacementTarget => hasPlacementTarget;
    public bool PlacementValid => hasPlacementTarget && towerPlacementValid;
    public Vector3 PlacementPoint => towerPlacementPoint;
    public Quaternion PlacementRotation => towerPlacementRotation;
    public string PlacementTowerName => placementTowerName;

    public event Action PlaceRequested;

    private float cameraPitch;

    private Camera _cachedMainCamera;
    private Camera CachedMainCamera
    {
        get
        {
            if (_cachedMainCamera == null || !_cachedMainCamera.gameObject.activeInHierarchy)
                _cachedMainCamera = Camera.main;
            else
            {
                var currentMain = Camera.main;
                if (currentMain != null && currentMain != _cachedMainCamera)
                    _cachedMainCamera = currentMain;
            }
            return _cachedMainCamera;
        }
    }

    private void Awake()
    {
        vehicle = OpenExplorationVehicle.Walking;
        initialPosition = gameObject.transform.position;
        initialRotation = gameObject.transform.rotation;
    }

    private void Start()
    {
        jumpVelocity = Mathf.Sqrt(-2 * gravityValue * jumpHeight);
        controller = gameObject.GetComponent<CharacterController>();
        if (controller == null)
        {
            Debug.LogError("PlayerMovementBTD8 requires a CharacterController on the same GameObject.", this);
            enabled = false;
            return;
        }
        // set the skin width appropriately according to Unity documentation: https://docs.unity3d.com/Manual/class-CharacterController.html
        controller.skinWidth = 0.1f * controller.radius;
        if (mainCamera == null && CachedMainCamera != null)
        {
            mainCamera = CachedMainCamera.gameObject;
        }
        var camInit = CachedMainCamera;
        if (camInit != null)
        {
            defaultFieldOfView = camInit.fieldOfView;
        }
        else
        {
            defaultFieldOfView = 60f;
        }
        fastFieldOfView = defaultFieldOfView * fieldOfViewMultiplier;
        mouseSensitivity = PlayerPrefs.GetFloat("MouseSensitivity", 2.5f);
        NormalizeCameraAfterConversation();
        SetSmallCrosshair(true);
        SetBigCrosshair(false);
        SetCursorMode(startInCursorMode);
        if (mainCamera != null)
        {
            mainCamera.SetActive(true);
        }
        if (bodySlamSound != null)
        {
            bodySlamSound.SetActive(true);
        }
        HidePlacementIndicator();
        timeSinceLastKick = 0;
        timeSinceGrounded = 0;
        timeSinceLanded = 0;
        // Application.targetFrameRate = 6;
    }

    private void OnDisable()
    {
        HidePlacementIndicator();
    }

    void Update()
    {
        if (Input.GetKeyDown(cursorModeToggleKey))
        {
            ToggleCursorMode();
        }

        if (vehicle == OpenExplorationVehicle.Walking)
        {
            if (!controller.enabled || movementLocked) {
                HidePlacementIndicator();
                return;
            }
            groundedPlayer = IsGrounded();

            jumpHelper();

            if (!CursorModeUnlocked)
            {
                rotationHelper();
            }
            UpdateTowerPlacement();
            timeSinceLastKick += Time.deltaTime;

            if (Input.GetKeyDown(KeyCode.R)) {
                Respawn();
            }
        }
        else if (vehicle == OpenExplorationVehicle.Scooter)
        {
            HidePlacementIndicator();
            if (!controller.enabled || movementLocked) {
                return;
            }
            if (PlayerPrefs.GetInt("legacyCollectSystem", 1) == 1)
            {
                SetSmallCrosshair(false);
                SetBigCrosshair(false);
            }
            else
            {
                interactRaycast();
            }
            isGroundedScooter = Physics.Raycast(transform.position, Vector3.down, groundCheckDistance, ~0);
            if (controller.isGrounded) {
                isGroundedScooter = true;
            }
            // if (transform.position.y <= 1) {
            //     isGroundedScooter = true;
            // }

            if (isGroundedScooter && velocityScooter.y < 0)
            {
                velocityScooter.y = -0.5f; // Small offset to keep grounded
            }
            else
            {
                velocityScooter.y -= 1 * gravityScooter * Time.deltaTime;
            }

            HandleMovementScooter();
            rotationHelperScooter();
            AlignWithGroundScooter();
            Vector3 move = Vector3.zero;
            move.y = velocityScooter.y * Time.deltaTime; // Apply gravity
            if (controller.enabled)
            {
                float verticalDistance = move.magnitude;
                int verticalSteps = Mathf.Max(1, Mathf.CeilToInt(verticalDistance / 1f));
                Vector3 verticalStep = move / verticalSteps;
                for (int i = 0; i < verticalSteps; i++)
                {
                    controller.Move(verticalStep);
                }
            }

            if (Input.GetKeyDown(KeyCode.R)) {
                Respawn();
            }

            if (Input.GetKeyDown(KeyCode.E) && currentScooter != null) {
                currentScooter.Dismount(gameObject);
            }

            if (MobileSuperCheat.Instance != null)
            {
                if (MobileSuperCheat.Instance.mobileSuperCheat
                    && MobileSuperCheat.Instance.interactPressed)
                {
                    if (currentScooter != null)
                    {
                        currentScooter.Dismount(gameObject);
                    }
                    MobileSuperCheat.Instance.interactPressed = false;
                }
            }
        }

    }

    private void FixedUpdate()
    {
        if (vehicle == OpenExplorationVehicle.Walking && controller != null && controller.enabled)
        {
            MovePlayer();
        }
    }

    public void ResetMomentum()
    {
        playerVelocity = Vector3.zero;
        velocityScooter = Vector3.zero;
        currentSpeed = 0f;
    }

    private void Respawn()
    {
        if (vehicle == OpenExplorationVehicle.Scooter && currentScooter != null)
        {
            currentScooter.Dismount(gameObject);
        }
        currentSpeed = 0f;
        controller.enabled = false;
        transform.position = initialPosition;
        transform.rotation = initialRotation;
        controller.enabled = true;
        playerVelocity = Vector3.zero;
        // vehicle = OpenExplorationVehicle.Walking;
    }

    // ============================
    // WALKING MOVEMENT FUNCTIONS
    // ============================

    private void MovePlayer()
    {
        HorizontalMovementHelper();
        controller.Move(playerVelocity * Time.deltaTime);
    }

    private float jumpBufferTime = 0.3f;
    private float jumpBufferCounter = 0f;
    private bool hasJumpedThisLanding = false;
    void jumpHelper() {
        if (groundedPlayer) {
            //needs a little bit of downward velocity to prevent slowly sinking into the ground
            //and also allows proper grounded detection
            //if (playerVelocity.y < 0)
            //{
            //    playerVelocity.y = 0f;
            //}

            hasJumpedThisLanding = false;
        }

        bool didJump = false;

        if (Input.GetKeyDown(KeyCode.Space)
            || (autoBunnyHopping && Input.GetKey(KeyCode.Space))
            || (MobileSuperCheat.Instance != null && MobileSuperCheat.Instance.jumpPressed))
        {
            jumpBufferCounter = jumpBufferTime;
            didJump = true;
        }

        if (jumpBufferCounter > 0)
        {
            jumpBufferCounter -= Time.deltaTime;
        }

        // conditions for jumping include coyote time and jump buffering
        const float coyoteTime = 0.05f;
        if (timeSinceGrounded <= coyoteTime && jumpBufferCounter > 0 && !hasJumpedThisLanding) {
            playerVelocity.y = jumpVelocity;
            timeSinceGrounded = coyoteTime + Time.deltaTime;
            jumpBufferCounter = 0f;
            consecutiveBhops += 1;
            hasJumpedThisLanding = true;
        }

        if (!groundedPlayer)
        {
            playerVelocity.y += gravityValue * Time.deltaTime;
        }

        // Consume the mobile input
        if (MobileSuperCheat.Instance != null) {
            if (MobileSuperCheat.Instance.jumpPressed && didJump)
            {
                Debug.Log("Consuming a jump");
                MobileSuperCheat.Instance.jumpPressed = false;
            }
        }
    }
    private Vector3 GetBottomPos()
    {
        return controller.transform.position + controller.center - new Vector3(0, gameObject.transform.localScale.y * controller.height / 2, 0);
    }

    private bool IsGrounded()
    {
        float sphereRadius = controller.radius * 0.99f;
        Vector3 bottomPos = GetBottomPos() + 1.001f * sphereRadius * Vector3.up;
        bool grounded = Physics.SphereCast(new Ray(bottomPos, Vector3.down), sphereRadius, 1.002f * sphereRadius);
        timeSinceGrounded = grounded ? 0f : timeSinceGrounded + Time.deltaTime;
        timeSinceLanded += Time.deltaTime;
        if (!groundedPlayer && grounded)
        {
            playerVelocity.y = 0f;
            timeSinceLanded = 0f;
        }
        return grounded;
    }

    private const float baseAcceleration = 80f;
    private const float airAccelerationFactor = 5f / baseAcceleration;
    private const float maxAirSpeed = 200f;
    private const float maxRunningSpeed = 21f;
    private const float maxWalkingSpeed = 5f;
    private const float minSpeedThreshold = 0.1f;
    private const float frictionFactor = 0.9f;
    private int consecutiveBhops = 0;
    private const float bhopsRequired = 1;

    void ApplyRotation(Transform part, float targetX)
    {
        if (part == null)
        {
            return;
        }

        Quaternion target =
            Quaternion.Euler(targetX, 0, 0);

        part.localRotation =
            Quaternion.Lerp(
                part.localRotation,
                target,
                Time.deltaTime * 8f
            );
    }
    void HorizontalMovementHelper() {
        //simplified friction

        float diffFOV = math.abs(fastFieldOfView - defaultFieldOfView);
        Vector3 inputDirection = Vector3.zero;

        if (Input.GetKey(KeyCode.W))
        {
            inputDirection += transform.forward;
        }
        if (Input.GetKey(KeyCode.S))
        {
            inputDirection -= transform.forward;
        }
        if (Input.GetKey(KeyCode.A))
        {
            inputDirection -= transform.right;
        }
        if (Input.GetKey(KeyCode.D))
        {
            inputDirection += transform.right;
        }

        if (MobileSuperCheat.Instance != null)
        {
            if (MobileSuperCheat.Instance.mobileSuperCheat)
            {
                inputDirection += MobileSuperCheat.Instance.horizontal * transform.right;
                inputDirection += MobileSuperCheat.Instance.vertical * transform.forward;
            }
        }

        if (inputDirection == Vector3.zero)
        {
            if (leftLeg != null) ApplyRotation(leftLeg.transform, 0);
            if (rightLeg != null) ApplyRotation(rightLeg.transform, 0);
            if (leftArm != null) ApplyRotation(leftArm.transform, 0);
            if (rightArm != null) ApplyRotation(rightArm.transform, 0);
        }
        else
        {
            bool running = Input.GetKey(KeyCode.LeftShift);
            if (MobileSuperCheat.Instance != null)
            {
                if (MobileSuperCheat.Instance.mobileSuperCheat)
                {
                    running = true;
                }
            }
            float runSpeed = 12f;
            float runAngle = 60f;
            float walkSpeed = 5f;
            float walkAngle = 45f;
            float animSpeed = running ? runSpeed : walkSpeed;
            float angle = running ? runAngle : walkAngle;

            float swing =
                Mathf.Sin(Time.time * animSpeed) * angle;

            if (leftLeg != null) ApplyRotation(leftLeg.transform, swing);
            if (rightLeg != null) ApplyRotation(rightLeg.transform, -swing);
            if (leftArm != null) ApplyRotation(leftArm.transform, -swing);
            if (rightArm != null) ApplyRotation(rightArm.transform, swing);
        }

        inputDirection = Vector3.Normalize(inputDirection);

        bool isRunning = false;
        //running
        Vector3 playerAcceleration = inputDirection * baseAcceleration;
        if ((Input.GetKey(runKey) && !Input.GetKey(KeyCode.S)) || (MobileSuperCheat.Instance != null && MobileSuperCheat.Instance.mobileSuperCheat)) {
            isRunning = true;
            playerAcceleration *= 1.5f;
            //do not change the fov when holding shift alone
            if (inputDirection.magnitude > 0)
            {
                var camFov = CachedMainCamera;
                if (camFov != null)
                    camFov.fieldOfView = Mathf.MoveTowards(camFov.fieldOfView, fastFieldOfView, diffFOV * Time.deltaTime / 0.25f);
            }
        } else {
            var camFov2 = CachedMainCamera;
            if (camFov2 != null)
                camFov2.fieldOfView = Mathf.MoveTowards(camFov2.fieldOfView, defaultFieldOfView, diffFOV * Time.deltaTime / 0.25f);
        }
        
        //set horizontal acceleration to 0 when crossing speed threshold and grounded for more than 10 frames
        Vector3 horizontalVelocity = new Vector3(playerVelocity.x, 0, playerVelocity.z);
        float maxGroundSpeed = isRunning ? maxRunningSpeed : maxWalkingSpeed;
        if (groundedPlayer && timeSinceLanded > 10 * Time.deltaTime)
        {
            consecutiveBhops = 0;
            if (horizontalVelocity.magnitude > 1)
            {
                horizontalVelocity *= frictionFactor;
            } else if (inputDirection.magnitude == 0)
            {
                //much faster deceleration at slower speeds

                horizontalVelocity.x = Mathf.Sign(horizontalVelocity.x) * Mathf.Abs(Mathf.Pow(horizontalVelocity.x, 5f));
                horizontalVelocity.z = Mathf.Sign(horizontalVelocity.z) * Mathf.Abs(Mathf.Pow(horizontalVelocity.z, 5f));
            }
            if (horizontalVelocity.magnitude > maxGroundSpeed)
            {
                horizontalVelocity = Vector3.Normalize(horizontalVelocity) * maxGroundSpeed;
            }
        } else {
            if (horizontalVelocity.magnitude > 0.1f)
            {
                Vector3 velocityDir = horizontalVelocity.normalized;

                // decompose acceleration into parallel and perpendicular components
                float parallelComponent = Vector3.Dot(playerAcceleration, velocityDir);
                Vector3 parallelAccel = velocityDir * parallelComponent;
                Vector3 perpAccel = horizontalVelocity.magnitude > 10f ? playerAcceleration - parallelAccel : Vector3.zero;

                // allow full perpendicular control (strafing)
                // while limiting forward acceleration when over max speed
                if (horizontalVelocity.magnitude > maxGroundSpeed && parallelComponent > 0)
                {
                    parallelAccel *= consecutiveBhops >= bhopsRequired ? airAccelerationFactor : 0f;
                }

                playerAcceleration = parallelAccel + perpAccel;
            }
            else if (horizontalVelocity.magnitude > maxGroundSpeed)
            {
                // when starting from near-zero, just reduce all acceleration
                playerAcceleration *= airAccelerationFactor;
            }

            // hard cap at max air speed
            if (horizontalVelocity.magnitude > maxAirSpeed)
            {
                horizontalVelocity = Vector3.Normalize(horizontalVelocity) * maxAirSpeed;
            } else if (consecutiveBhops < bhopsRequired)
            {
                horizontalVelocity = Vector3.Normalize(horizontalVelocity) * maxGroundSpeed;
            }
        }
        
        //allows player to come to a complete stop when not holding anything
        if (horizontalVelocity.magnitude < minSpeedThreshold && inputDirection.magnitude == 0)
        {
            horizontalVelocity = Vector3.zero;
        }

        //counter strafing
        if (Vector3.Dot(horizontalVelocity, inputDirection) < -Mathf.Sin(46f * Mathf.Deg2Rad) && horizontalVelocity.magnitude < maxGroundSpeed / 2f)
        {
            horizontalVelocity *= 0.5f;
            playerAcceleration = Vector3.zero;
        }
        playerVelocity.x = horizontalVelocity.x;
        playerVelocity.z = horizontalVelocity.z;
        playerVelocity += playerAcceleration * Time.deltaTime;
    }


    void rotationHelper() {
        mouseSensitivity = PlayerPrefs.GetFloat("MouseSensitivity", 2.5f);
        // Rotates the camera and character object
        float rotX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float rotY = -Input.GetAxis("Mouse Y") * mouseSensitivity;

        if (MobileSuperCheat.Instance != null && MobileSuperCheat.Instance.mobileSuperCheat)
        {
            rotX = MobileSuperCheat.Instance.lookX;
            rotY = -MobileSuperCheat.Instance.lookY;
        }

        gameObject.transform.Rotate(0, rotX, 0);
        var cam = CachedMainCamera;
        if (cam == null) return;
        cameraPitch = Mathf.Clamp(cameraPitch + rotY, -89f, 89f);
        cam.transform.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
    }

    public void NormalizeCameraAfterConversation()
    {
        var cam = CachedMainCamera;
        if (cam == null)
        {
            return;
        }
        float forwardY = Mathf.Clamp(cam.transform.forward.y, -1f, 1f);
        cameraPitch = Mathf.Clamp(-Mathf.Asin(forwardY) * Mathf.Rad2Deg, -89f, 89f);
        cam.transform.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
    }

    private void SetSmallCrosshair(bool active)
    {
        if (crosshair != null)
        {
            crosshair.SetActive(active);
        }
    }

    private void SetBigCrosshair(bool active)
    {
        if (bigCrosshair != null)
        {
            bigCrosshair.SetActive(active);
        }
    }

    // ============================
    // CURSOR MODE
    // ============================

    public void ToggleCursorMode()
    {
        SetCursorMode(!CursorModeUnlocked);
    }

    public void SetCursorMode(bool unlocked)
    {
        CursorModeUnlocked = unlocked;
        if (unlocked)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SetSmallCrosshair(false);
            SetBigCrosshair(false);
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            if (vehicle == OpenExplorationVehicle.Walking)
            {
                SetSmallCrosshair(true);
                SetBigCrosshair(false);
            }
        }
    }

    private void PlayBodySlamSound()
    {
        if (bodySlamSound == null)
        {
            return;
        }

        AudioSource source = bodySlamSound.GetComponent<AudioSource>();
        if (source != null)
        {
            source.Play();
        }
    }

    // ============================
    // BTD8 TOWER PLACEMENT
    // ============================

    public void BeginTowerPlacement(string towerName, GameObject towerPrefab)
    {
        placementModeActive = true;
        placementTowerName = towerName;
        placementTowerPrefab = towerPrefab != null ? towerPrefab : basicTower;
        hasPlacementTarget = false;
        towerPlacementValid = false;

        EnsurePlacementIndicator(placementTowerPrefab);
        HidePlacementIndicator();
    }

    public void CancelTowerPlacement()
    {
        placementModeActive = false;
        placementTowerName = null;
        placementTowerPrefab = null;
        hasPlacementTarget = false;
        towerPlacementValid = false;
        HidePlacementIndicator();
    }

    public bool TryPlaceCurrentTower(out GameObject placedTower)
    {
        placedTower = null;
        if (!placementModeActive || !towerPlacementValid || !hasPlacementTarget)
        {
            return false;
        }

        GameObject prefab = placementTowerPrefab != null ? placementTowerPrefab : basicTower;
        if (prefab == null)
        {
            Debug.LogWarning("No tower prefab is available for placement.", this);
            return false;
        }

        placedTower = Instantiate(prefab, towerPlacementPoint, towerPlacementRotation);
        placedTower.name = prefab.name + " (Placed)";
        placedTowers.Add(placedTower);
        return true;
    }

    private void UpdateTowerPlacement()
    {
        if (!placementModeActive)
        {
            hasPlacementTarget = false;
            towerPlacementValid = false;
            HidePlacementIndicator();
            return;
        }

        Camera cam = CachedMainCamera;
        if (cam == null)
        {
            hasPlacementTarget = false;
            towerPlacementValid = false;
            HidePlacementIndicator();
            return;
        }

        // Placement always uses the camera-center ray (crosshair). In cursor mode
        // the mouse is free for the card UI, so the ghost stays where the player
        // was aiming instead of jumping behind the UI buttons.
        Ray placementRay = new Ray(cam.transform.position, cam.transform.forward);

        if (!TryGetTowerPlacementHit(placementRay, out RaycastHit hit))
        {
            hasPlacementTarget = false;
            towerPlacementValid = false;
            HidePlacementIndicator();
            return;
        }

        hasPlacementTarget = true;
        towerPlacementPoint = hit.point;
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, hit.normal);
        if (forward.sqrMagnitude < 0.0001f)
        {
            forward = Vector3.ProjectOnPlane(transform.up, hit.normal);
        }
        if (forward.sqrMagnitude < 0.0001f)
        {
            forward = Vector3.forward;
        }
        towerPlacementRotation = Quaternion.LookRotation(forward.normalized, hit.normal);
        towerPlacementValid = IsTowerPlacementValid(hit.point, hit.normal);

        if (placementIndicatorInstance != null)
        {
            placementIndicatorInstance.SetActive(true);
            placementIndicatorInstance.transform.SetPositionAndRotation(
                hit.point + hit.normal * indicatorSurfaceOffset,
                towerPlacementRotation);
            ApplyTowerIndicatorTint(towerPlacementValid);
        }

        // In locked FPS mode left-click confirms placement. In free-cursor mode use
        // the Place button on the selected card instead.
        if (!CursorModeUnlocked && Input.GetKeyDown(pushKey) && towerPlacementValid)
        {
            PlaceRequested?.Invoke();
        }
    }

    private bool TryGetTowerPlacementHit(Ray ray, out RaycastHit placementHit)
    {
        placementHit = default;
        RaycastHit[] hits = Physics.RaycastAll(
            ray.origin,
            ray.direction,
            towerPlacementRange,
            towerPlacementMask,
            QueryTriggerInteraction.Ignore);

        if (hits == null || hits.Length == 0)
        {
            return false;
        }

        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        for (int i = 0; i < hits.Length; i++)
        {
            Collider collider = hits[i].collider;
            if (collider == null)
            {
                continue;
            }

            // Ignore the player, placement ghost, slimes and existing towers; the
            // ray should find the map surface.
            if (collider.transform.IsChildOf(transform))
            {
                continue;
            }
            if (placementIndicatorInstance != null && collider.transform.IsChildOf(placementIndicatorInstance.transform))
            {
                continue;
            }
            if (collider.GetComponentInParent<BTD8_Slime>() != null)
            {
                continue;
            }
            if (collider.GetComponentInParent<TowerBase>() != null)
            {
                continue;
            }
            if (collider.GetComponentInParent<PlayerMovementBTD8>() != null)
            {
                continue;
            }

            placementHit = hits[i];
            return true;
        }

        return false;
    }

    private void EnsurePlacementIndicator(GameObject preferredSource)
    {
        GameObject source = preferredSource != null
            ? preferredSource
            : (towerPlaceIndicator != null ? towerPlaceIndicator : basicTower);
        if (source == null)
        {
            return;
        }

        if (placementIndicatorInstance != null && placementIndicatorSourcePrefab == source)
        {
            return;
        }

        if (placementIndicatorInstance != null && placementIndicatorOwned)
        {
            Destroy(placementIndicatorInstance);
        }

        placementIndicatorSourcePrefab = source;
        towerIndicatorRenderers = null;
        towerIndicatorBlock = null;

        if (source.scene.IsValid() && source != gameObject && !source.transform.IsChildOf(transform))
        {
            // A real scene object was assigned as the indicator; use it directly.
            placementIndicatorInstance = source;
            placementIndicatorOwned = false;
        }
        else
        {
            // The inspector fields on the existing Player prefab point at prefab
            // assets, so instantiate a real scene copy to use as the ghost.
            placementIndicatorInstance = Instantiate(source);
            placementIndicatorInstance.name = source.name + " (Placement Indicator)";
            placementIndicatorInstance.transform.SetParent(null, false);
            placementIndicatorOwned = true;

            Collider[] colliders = placementIndicatorInstance.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null)
                {
                    Destroy(colliders[i]);
                }
            }

            MonoBehaviour[] behaviours = placementIndicatorInstance.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] != null)
                {
                    Destroy(behaviours[i]);
                }
            }
        }

        if (placementIndicatorInstance != null)
        {
            placementIndicatorInstance.SetActive(false);
        }
    }

    private void HidePlacementIndicator()
    {
        if (placementIndicatorInstance != null)
        {
            placementIndicatorInstance.SetActive(false);
        }
    }

    private bool IsTowerPlacementValid(Vector3 point, Vector3 normal)
    {
        if (normal.y < minPlacementNormalY)
        {
            return false;
        }

        float spacing = Mathf.Max(minTowerSpacing, towerFootprintRadius * 2f);
        Vector3 flatPoint = new Vector3(point.x, 0f, point.z);

        for (int i = placedTowers.Count - 1; i >= 0; i--)
        {
            GameObject tower = placedTowers[i];
            if (tower == null)
            {
                placedTowers.RemoveAt(i);
                continue;
            }

            Vector3 flatTower = new Vector3(tower.transform.position.x, 0f, tower.transform.position.z);
            if (Vector3.Distance(flatPoint, flatTower) < spacing)
            {
                return false;
            }
        }

        // Also block placement against towers that already exist in the scene
        // (for example the pre-placed Basic tower), not just ones placed at runtime.
        TowerBase[] existingTowers = FindObjectsByType<TowerBase>(FindObjectsSortMode.None);
        for (int i = 0; i < existingTowers.Length; i++)
        {
            TowerBase existing = existingTowers[i];
            if (existing == null)
            {
                continue;
            }
            if (placementIndicatorInstance != null &&
                existing.transform.IsChildOf(placementIndicatorInstance.transform))
            {
                continue;
            }

            Vector3 flatTower = new Vector3(existing.transform.position.x, 0f, existing.transform.position.z);
            if (Vector3.Distance(flatPoint, flatTower) < spacing)
            {
                return false;
            }
        }

        if (controller != null)
        {
            Vector3 flatPlayer = new Vector3(transform.position.x, 0f, transform.position.z);
            if (Vector3.Distance(flatPoint, flatPlayer) < towerFootprintRadius + controller.radius)
            {
                return false;
            }
        }

        return true;
    }

    private void ApplyTowerIndicatorTint(bool valid)
    {
        if (!tintPlacementIndicator || placementIndicatorInstance == null)
        {
            return;
        }

        if (towerIndicatorRenderers == null)
        {
            towerIndicatorRenderers = placementIndicatorInstance.GetComponentsInChildren<Renderer>(true);
        }
        if (towerIndicatorRenderers == null || towerIndicatorRenderers.Length == 0)
        {
            return;
        }

        if (towerIndicatorBlock == null)
        {
            towerIndicatorBlock = new MaterialPropertyBlock();
        }

        Color color = valid ? validPlacementColor : invalidPlacementColor;
        towerIndicatorBlock.SetColor(BaseColorId, color);
        towerIndicatorBlock.SetColor(ColorId, color);

        for (int i = 0; i < towerIndicatorRenderers.Length; i++)
        {
            Renderer r = towerIndicatorRenderers[i];
            if (r != null)
            {
                r.SetPropertyBlock(towerIndicatorBlock);
            }
        }
    }

    private Door currentDoor = null;
    private Open_Exploration_Collectible currentCollectible = null;
    private float collectBufferUntil;

    public Open_Exploration_Scooter currentScooter = null;

    void interactRaycastLegacy()
    {
        RaycastHit hit;
        var cam = CachedMainCamera;
        if (cam == null) return;
        Vector3 origin = cam.transform.position;
        Vector3 dir = cam.transform.forward;
        Door newDoor = null;
        Open_Exploration_Collectible collectible = null;
        Open_Exploration_Scooter scooter = null;
        bool didInteract = false;

        float radius = 0.05f;
        if (Physics.SphereCast(origin, radius, dir, out hit, interactDistance))
        {
            newDoor = hit.collider.GetComponent<Door>();
            collectible = hit.collider.GetComponent<Open_Exploration_Collectible>();
            scooter = hit.collider.GetComponent<Open_Exploration_Scooter>();
        }

        // Only update state if changed
        if (newDoor != currentDoor)
        {
            currentDoor = newDoor;

            if (currentDoor != null)
            {
                SetSmallCrosshair(false);
                SetBigCrosshair(true);
            }
            else
            {
                SetSmallCrosshair(true);
                SetBigCrosshair(false);
            }
        }

        // Only interact if we currently have a valid target
        if (currentDoor != null)
        {
            if (MobileSuperCheat.Instance != null)
            {
                if (MobileSuperCheat.Instance.mobileSuperCheat)
                {
                    if (MobileSuperCheat.Instance.interactPressed)
                    {
                        currentDoor.Interact();
                        MobileSuperCheat.Instance.interactPressed = false;
                        didInteract = true;
                    }
                }
                else
                {
                    if (Input.GetKeyDown(pushKey))
                    {
                        currentDoor.Interact();
                        didInteract = true;
                    }
                    else if (Input.GetKeyDown(pullKey))
                    {
                        currentDoor.Interact();
                        didInteract = true;
                    }
                }
            }
            else
            {
                if (Input.GetKeyDown(pushKey))
                {
                    currentDoor.Interact();
                }
                else if (Input.GetKeyDown(pullKey))
                {
                    currentDoor.Interact();
                }
            }
        }

        // Only update state if changed
        if (collectible != currentCollectible)
        {
            currentCollectible = collectible;

            if (currentCollectible != null)
            {
                SetSmallCrosshair(false);
                SetBigCrosshair(true);
            }
            else
            {
                SetSmallCrosshair(true);
                SetBigCrosshair(false);
            }
        }

        // Only interact if we currently have a valid target
        if (currentCollectible != null)
        {
            if (MobileSuperCheat.Instance != null)
            {
                if (MobileSuperCheat.Instance.mobileSuperCheat
                    && MobileSuperCheat.Instance.interactPressed)
                {
                    currentCollectible.Interact();
                    MobileSuperCheat.Instance.interactPressed = false;
                    didInteract = true;
                }
            }

            if (!didInteract)
            {
                if (Input.GetKeyDown(pushKey))
                {
                    currentCollectible.Interact(); // or InteractPush()
                }
                else if (Input.GetKeyDown(pullKey))
                {
                    currentCollectible.Interact(); // or InteractPull()
                }
            }
        }

        // Only update state if changed
        if (scooter != currentScooter)
        {
            currentScooter = scooter;

            if (currentScooter != null)
            {
                SetSmallCrosshair(false);
                SetBigCrosshair(true);
            }
            else
            {
                SetSmallCrosshair(true);
                SetBigCrosshair(false);
            }
        }

        // Only interact if we currently have a valid target
        if (currentScooter != null)
        {
            if (MobileSuperCheat.Instance != null)
            {
                if (MobileSuperCheat.Instance.mobileSuperCheat
                    && MobileSuperCheat.Instance.interactPressed)
                {
                    currentScooter.Mount(gameObject);
                    MobileSuperCheat.Instance.interactPressed = false;
                    didInteract = true;
                }
            }

            if (!didInteract)
            {
                if (Input.GetKeyDown(pushKey))
                {
                    currentScooter.Mount(gameObject); // or InteractPush()
                }
                else if (Input.GetKeyDown(pullKey))
                {
                    currentScooter.Mount(gameObject); // or InteractPull()
                }
            }
        }
    }

    void interactRaycast()
    {
        if (PlayerPrefs.GetInt("legacyCollectSystem", 1) == 1)
        {
            interactRaycastLegacy();
            return;
        }
        var cam = CachedMainCamera;
        if (cam == null) return;
        Vector3 origin = cam.transform.position;
        Vector3 dir = cam.transform.forward;
        Door newDoor = null;
        Open_Exploration_Collectible collectible = null;
        Open_Exploration_Scooter scooter = null;
        bool didInteract = false;

        float radius = 0.15f;
        RaycastHit[] hits = Physics.SphereCastAll(origin, radius, dir, interactDistance);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        float solidBlockDistance = float.MaxValue;
        for (int i = 0; i < hits.Length; i++)
        {
            Door hitDoor = hits[i].collider.GetComponentInParent<Door>();
            Open_Exploration_Collectible hitCollectible = hits[i].collider.GetComponentInParent<Open_Exploration_Collectible>();
            Open_Exploration_Scooter hitScooter = hits[i].collider.GetComponentInParent<Open_Exploration_Scooter>();
            if (hitDoor != null || hitCollectible != null || hitScooter != null)
            {
                if (hits[i].distance <= solidBlockDistance + 0.5f)
                {
                    newDoor = hitDoor;
                    collectible = hitCollectible;
                    scooter = hitScooter;
                }
                break;
            }
            if (!hits[i].collider.isTrigger && solidBlockDistance == float.MaxValue)
            {
                solidBlockDistance = hits[i].distance;
            }
        }
        if (newDoor == null && collectible == null && scooter == null)
        {
            Collider[] overlaps = Physics.OverlapSphere(origin, 1f);
            for (int i = 0; i < overlaps.Length; i++)
            {
                Open_Exploration_Collectible overlapCollectible = overlaps[i].GetComponentInParent<Open_Exploration_Collectible>();
                if (overlapCollectible != null)
                {
                    collectible = overlapCollectible;
                    break;
                }
            }
        }

        // Only update state if changed
        if (newDoor != currentDoor)
        {
            currentDoor = newDoor;

            if (currentDoor != null)
            {
                SetSmallCrosshair(false);
                SetBigCrosshair(true);
            }
            else
            {
                SetSmallCrosshair(true);
                SetBigCrosshair(false);
            }
        }

        // Only interact if we currently have a valid target
        if (currentDoor != null)
        {
            if (MobileSuperCheat.Instance != null)
            {
                if (MobileSuperCheat.Instance.mobileSuperCheat)
                {
                    if (MobileSuperCheat.Instance.interactPressed)
                    {
                        currentDoor.Interact();
                        MobileSuperCheat.Instance.interactPressed = false;
                        didInteract = true;
                    }
                }
                else
                {
                    if (Input.GetKeyDown(pushKey))
                    {
                        currentDoor.Interact();
                        didInteract = true;
                    }
                    else if (Input.GetKeyDown(pullKey))
                    {
                        currentDoor.Interact();
                        didInteract = true;
                    }
                }
            }
            else
            {
                if (Input.GetKeyDown(pushKey))
                {
                    currentDoor.Interact();
                }
                else if (Input.GetKeyDown(pullKey))
                {
                    currentDoor.Interact();
                }
            }
        }

        // Only update state if changed
        if (collectible != currentCollectible)
        {
            currentCollectible = collectible;

            if (currentCollectible != null)
            {
                SetSmallCrosshair(false);
                SetBigCrosshair(true);
            }
            else
            {
                SetSmallCrosshair(true);
                SetBigCrosshair(false);
            }
        }

        // Only interact if we currently have a valid target
        if (currentCollectible != null)
        {
            if (MobileSuperCheat.Instance != null)
            {
                if (MobileSuperCheat.Instance.mobileSuperCheat
                    && MobileSuperCheat.Instance.interactPressed)
                {
                    currentCollectible.Interact();
                    MobileSuperCheat.Instance.interactPressed = false;
                    didInteract = true;
                }
            }

            if (!didInteract)
            {
                if (Input.GetKeyDown(pushKey) || Input.GetKeyDown(pullKey))
                {
                    collectBufferUntil = Time.unscaledTime + 0.25f;
                }
                if (Input.GetKey(pushKey) || Input.GetKey(pullKey) || Time.unscaledTime < collectBufferUntil)
                {
                    currentCollectible.Interact(); // or InteractPush()
                    collectBufferUntil = 0f;
                }
            }
        }

        // Only update state if changed
        if (scooter != currentScooter)
        {
            currentScooter = scooter;

            if (currentScooter != null)
            {
                SetSmallCrosshair(false);
                SetBigCrosshair(true);
            }
            else
            {
                SetSmallCrosshair(true);
                SetBigCrosshair(false);
            }
        }

        // Only interact if we currently have a valid target
        if (currentScooter != null)
        {
            if (MobileSuperCheat.Instance != null)
            {
                if (MobileSuperCheat.Instance.mobileSuperCheat
                    && MobileSuperCheat.Instance.interactPressed)
                {
                    currentScooter.Mount(gameObject);
                    MobileSuperCheat.Instance.interactPressed = false;
                    didInteract = true;
                }
            }

            if (!didInteract)
            {
                if (Input.GetKeyDown(pushKey))
                {
                    currentScooter.Mount(gameObject); // or InteractPush()
                }
                else if (Input.GetKeyDown(pullKey))
                {
                    currentScooter.Mount(gameObject); // or InteractPull()
                }
            }
        }
    }

    public void SetMouseSensitivity(float sensitivity) {
        mouseSensitivity = sensitivity;
        PlayerPrefs.SetFloat("MouseSensitivity", sensitivity); // Save to PlayerPrefs
        PlayerPrefs.Save();
    }

    void OnControllerColliderHit(ControllerColliderHit hit) {
        if (hit.rigidbody != null) {
            if (timeSinceLastKick >= 1f) {
                if (Input.GetKey(runKey) || (MobileSuperCheat.Instance != null && MobileSuperCheat.Instance.mobileSuperCheat)) {
                    Vector3 horizontalDir = new Vector3(hit.moveDirection.x, 0.1f, hit.moveDirection.z);
                    hit.rigidbody.AddForce(horizontalDir * 300000 * Time.fixedDeltaTime);
                } else {
                    Vector3 horizontalDir = new Vector3(hit.moveDirection.x, 0.01f, hit.moveDirection.z);
                    hit.rigidbody.AddForce(horizontalDir * 60000 * Time.fixedDeltaTime);
                }
                PlayBodySlamSound();
                timeSinceLastKick = 0f;
            } else
            {
                if (Input.GetKey(runKey) || (MobileSuperCheat.Instance != null && MobileSuperCheat.Instance.mobileSuperCheat)) {
                    Vector3 horizontalDir = new Vector3(hit.moveDirection.x, 0.1f, hit.moveDirection.z);
                    hit.rigidbody.AddForce(horizontalDir * 30000 * Time.fixedDeltaTime);
                } else {
                    Vector3 horizontalDir = new Vector3(hit.moveDirection.x, 0.01f, hit.moveDirection.z);
                    hit.rigidbody.AddForce(horizontalDir * 6000 * Time.fixedDeltaTime);
                }
                PlayBodySlamSound();
                timeSinceLastKick = 0f;
            }
        }
    }

    // ==========================
    // SCOOTER MOVEMENT FUNCTIONS
    // ==========================
    void HandleMovementScooter()
    {
        float moveInput = 0f;

        // Forward and backward movement
        if (Input.GetKey(KeyCode.W))
        {
            moveInput = 1f;
        }
        else if (Input.GetKey(KeyCode.S))
        {
            moveInput = -1f;
        }

        // Boost logic
        bool isBoosting = Input.GetKey(KeyCode.LeftShift);

        if (MobileSuperCheat.Instance != null)
        {
            if (MobileSuperCheat.Instance.mobileSuperCheat)
            {
                moveInput += MobileSuperCheat.Instance.vertical;
                isBoosting = true;
            }
        }

        float speedFactor = isBoosting ? speedMultiplier : 1f;
        
        if (isGroundedScooter) {
            // currentSpeed *= speedFactor;
            currentSpeed += moveInput * acceleration * Time.deltaTime * speedFactor;
            // Apply friction
            float referenceFPS = 120f;

            float frictionPerSecond = Mathf.Pow(friction, referenceFPS);
            currentSpeed *= Mathf.Pow(frictionPerSecond, Time.deltaTime);
            // currentSpeed *= friction;
        }
        // Accelerate and decelerate
        currentSpeed = Mathf.Clamp(currentSpeed, -maxSpeed, maxSpeed);

        // Braking
        if (Input.GetKey(KeyCode.S) && currentSpeed > 0)
        {
            currentSpeed -= brakeForce * Time.deltaTime;
        }

        if (Mathf.Abs(currentSpeed) < 0.05f) {
            currentSpeed = 0f;
        }

        // Apply movement in small substeps so collision behaviour does not
        // depend on frame rate (large per-frame steps tunnel at low FPS).
        Vector3 movement = currentSpeed * Time.deltaTime * transform.forward;
        if (controller.enabled)
        {
            float distance = movement.magnitude;
            int steps = Mathf.Max(1, Mathf.CeilToInt(distance / 1f));
            Vector3 stepMovement = movement / steps;
            for (int i = 0; i < steps; i++)
            {
                controller.Move(stepMovement);
            }
        }

        // Velocity check
        float elapsed = Time.time - checkStartTime;
        if (elapsed >= 0.05f) // check every 0.1 seconds
        {
            float actualDistance = Vector3.Distance(checkStartPosition, transform.position);
            float expectedDistance = Mathf.Abs(currentSpeed) * elapsed;

            // If scooter barely moved compared to expected distance, wall hit
            if (actualDistance < expectedDistance * 0.25f) // tolerance factor
            {
                Debug.Log("Likely hit a wall");
                currentSpeed = 0f;
            }

            // Reset for next interval
            checkStartPosition = transform.position;
            checkStartTime = Time.time;
        }

        lastPosition = new Vector3(transform.position.x, 0, transform.position.z);
    }

    void AlignWithGroundScooter()
    {
        // Raycast straight down from the center
        RaycastHit[] hits = Physics.RaycastAll(transform.position + Vector3.up, Vector3.down, groundCheckDistance * 20f);
        bool seeARamp = false;
        foreach (RaycastHit hit in hits)
        { 
            // Debug.Log(hit.collider.gameObject.name);
            if (!hit.collider.transform.IsChildOf(transform)) // ignore self
            {
                // Debug.Log("Hit normal: " + hit.normal);
                // Debug.DrawRay(hit.point, hit.normal * 30f, Color.green);
                if (!hit.collider.gameObject.name.Contains("Building")) {
                    seeARamp = true;
                    isGroundedScooter = true;
                    Vector3 groundNormal = hit.normal;

                    // Use cross-product to build a stable forward
                    // This ensures we get tilt along ramps, not just flat up
                    Vector3 forward = Vector3.Cross(transform.right, groundNormal).normalized;

                    // Build the target rotation
                    Quaternion targetRotation = Quaternion.LookRotation(forward, groundNormal);

                    // Smooth rotation into place
                    transform.rotation = Quaternion.RotateTowards(
                        transform.rotation,
                        targetRotation,
                        rotationSpeed * Time.deltaTime
                    );
                }
            }
        }
        if (!seeARamp) {
            if (!Input.GetKey(KeyCode.B)) {
                if (Input.GetKey(KeyCode.Space)) {
                    transform.rotation = Quaternion.Lerp(transform.rotation, Quaternion.Euler(0, transform.eulerAngles.y, 0), Time.deltaTime / 2f);
                } else {
                    // Reset rotation when not on a ramp
                    transform.rotation = Quaternion.Lerp(transform.rotation, Quaternion.Euler(0, transform.eulerAngles.y, 0), Time.deltaTime);
                }
            }
        }
    }

    void rotationHelperScooter() {
        mouseSensitivity = PlayerPrefs.GetFloat("MouseSensitivity", 2.5f);
        // Rotates the camera and character object
        float rotX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float rotY = -Input.GetAxis("Mouse Y") * mouseSensitivity;

        if (Input.GetKey(KeyCode.A)) {
            if (Input.GetKey(KeyCode.S)) {
                rotX = manualRotationSpeed * Time.deltaTime;
            } else {
                rotX = -manualRotationSpeed * Time.deltaTime;
            }
        }
        if (Input.GetKey(KeyCode.D)) {
            if (Input.GetKey(KeyCode.S)) {
                rotX = -manualRotationSpeed * Time.deltaTime;
            } else {
                rotX = manualRotationSpeed * Time.deltaTime;
            }
        }

        if (MobileSuperCheat.Instance != null && MobileSuperCheat.Instance.mobileSuperCheat)
        {
            rotX = MobileSuperCheat.Instance.lookX;
            rotY = -MobileSuperCheat.Instance.lookY;
        }

        gameObject.transform.Rotate(0, rotX, 0);
        var cam = CachedMainCamera;
        if (cam == null) {
            return;
        }
        cameraPitch = Mathf.Clamp(cameraPitch + rotY, -89f, 89f);
        cam.transform.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
    }
}
