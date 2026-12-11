using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
// using System.Diagnostics;

public class Elevator : MonoBehaviour
{
    public Transform elevatorPlatform; // The elevator object
    public Transform targetPosition;   // The position where the elevator moves up to
    public Transform startPosition;    // The position where the elevator moves down to (starting position)
    [SerializeField] public float elevatorSpeed; // Speed of the elevator movement
    
    private bool playerInTrigger = false;  // To track if player is in the trigger area
    private bool isMoving = false;         // To check if the elevator is already moving

    [SerializeField] private bool isUp;
    [SerializeField] private GameObject lightObject;

    private void CallElevatorUp()
    {
        elevatorPlatform.position = targetPosition.position;
        isUp = true;
    }

    private void CallElevatorDown()
    {
        elevatorPlatform.position = startPosition.position;
        isUp = false;
    }

    // Detect when the player enters the trigger area
    private void OnTriggerEnter(Collider other)
    {
        Debug.Log(other.gameObject.name);
        if (other.gameObject.name.Contains("Player") && !isMoving)
        {
            playerInTrigger = true;
            if (MathF.Abs(other.gameObject.transform.position.y - startPosition.position.y)
                > MathF.Abs(other.gameObject.transform.position.y - targetPosition.position.y))
            {
                CallElevatorUp();
            }
            else
            {
                CallElevatorDown();
            }

            if (isUp)
            {
                StartCoroutine(MoveElevatorDown());
            }
            else
            {
                StartCoroutine(MoveElevatorUp());
            }
        }
    }

    // Detect when the player exits the trigger area
    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject.name.Contains("Player"))
        {
            playerInTrigger = false;
        }
    }

    // Coroutine to move the elevator up
    IEnumerator MoveElevatorUp()
    {
        isMoving = true;

        // Move the elevator to the target position
        while (Vector3.Distance(elevatorPlatform.position, targetPosition.position) > 0.5f)
        {
            elevatorPlatform.position = Vector3.MoveTowards(elevatorPlatform.position, targetPosition.position, elevatorSpeed * Time.deltaTime);
            yield return null;
        }

        elevatorPlatform.position = targetPosition.position;

        // Wait for a delay before moving down
        isMoving = false;
    }

    // Coroutine to move the elevator down
    IEnumerator MoveElevatorDown()
    {
        isMoving = true;

        // Move the elevator to the start position
        while (Vector3.Distance(elevatorPlatform.position, startPosition.position) > 0.5f)
        {
            elevatorPlatform.position = Vector3.MoveTowards(elevatorPlatform.position, startPosition.position, elevatorSpeed * Time.deltaTime);
            yield return null;
        }

        elevatorPlatform.position = startPosition.position;

        isMoving = false; // The elevator is now ready to be triggered again
    }
    // Start is called before the first frame update
    void Start()
    {
        isUp = false;
    }

    // Update is called once per frame
    void Update()
    {
        lightObject.SetActive(playerInTrigger);
    }
}