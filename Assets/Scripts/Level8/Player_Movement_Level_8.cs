using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Player_Movement_Level_8 : MonoBehaviour
{
    [SerializeField] public GameObject gameManager;
    public SecondWeLiveWeLoveWeLie gm;
    // private CharacterController controller;

    private Vector3 playerVelocity = new(0,0,0);
    private bool groundedPlayer;
    public static float basePlayerSpeed = 5.0f;

    public static float speedUp = 2.5f;

    // time to run from standstill
    private float jumpHeight = 1.0f;
    private float gravityValue = -9.81f;

    private float jumpVelocity;

    //private float playerMass = 120;

    public static float mouseSensitivity = 1;


    private float maxSpeed;
    // private readonly KeyCode failKey = KeyCode.M;
    private readonly KeyCode mainKey = KeyCode.Space;

    // [SerializeField] private GameObject crosshair;
    // [SerializeField] private GameObject bigCrosshair;

    [SerializeField] public GameObject laser;
    [SerializeField] public GameObject fakeLaser;
    [SerializeField] public GameObject mainCamera;
    [SerializeField] public GameObject gunAndArms;
    [SerializeField] public GameObject laserAnchor;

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


    private void Start()
    {
        gm = gameManager.GetComponent<SecondWeLiveWeLoveWeLie>();
        jumpVelocity = Mathf.Sqrt(-2 * gravityValue * jumpHeight);
        mouseSensitivity = PlayerPrefs.GetFloat("MouseSensitivity", 2.5f);
        laser.SetActive(false);
        fakeLaser.SetActive(false);
    }

    void Update()
    {
        if (gm == null)
        {
            return;
        }
        if (gm.gameActive) {
            interactRaycast();
            rotationHelper();
        }
        else
        {
            if (laser != null)
            {
                laser.SetActive(false);
            }
            if (fakeLaser != null)
            {
                fakeLaser.SetActive(false);
            }
        }
    }

    void rotationHelper() {
        mouseSensitivity = PlayerPrefs.GetFloat("MouseSensitivity", 2.5f);
        // Rotates the camera and character object
        float rotX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float rotY = -Input.GetAxis("Mouse Y") * mouseSensitivity;
        gameObject.transform.Rotate(0, rotX, 0);
        var cam = CachedMainCamera;
        if (cam == null) {
            return;
        }
        cam.transform.Rotate(rotY, 0, 0);
        if (cam.transform.localEulerAngles.y == 180 && cam.transform.localEulerAngles.z == 180) {
            float diffBetweenUpDir = Mathf.Abs(270 - cam.transform.localEulerAngles.x);
            float diffBetweenDownDir = Mathf.Abs(90 - cam.transform.localEulerAngles.x);
            if (diffBetweenDownDir <= diffBetweenUpDir) {
                cam.transform.localEulerAngles = new Vector3(90, 0, 0);
            } else {
                cam.transform.localEulerAngles = new Vector3(270, 0, 0);
            }
        }
    }

    void interactRaycast() {
        if (Application.isFocused && (Input.GetKey(mainKey) || Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.D))) {
            // Raycast and see if we hit a note block
            // If so, change the size of the laser to be enough to hit the note block, but not
            // too large so that it hits another one.
            laser.SetActive(true);
            fakeLaser.SetActive(false);
            laser.transform.rotation = mainCamera.transform.rotation;
            gunAndArms.transform.rotation = mainCamera.transform.rotation;
            laser.transform.position = laserAnchor.transform.position;
        } else {
            laser.SetActive(false);
            fakeLaser.SetActive(true);
            fakeLaser.transform.rotation = mainCamera.transform.rotation;
            gunAndArms.transform.rotation = mainCamera.transform.rotation;
            fakeLaser.transform.position = laserAnchor.transform.position;
        }
    }

    public void SetMouseSensitivity(float sensitivity) {
        mouseSensitivity = sensitivity;
        PlayerPrefs.SetFloat("MouseSensitivity", sensitivity); // Save to PlayerPrefs
        PlayerPrefs.Save();
    }
}
