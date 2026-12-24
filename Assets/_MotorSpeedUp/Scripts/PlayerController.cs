using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// TODO: need to change this class to have the logic and structure just like MotorController
public class PlayerController : MonoBehaviour
{
    private PlayerMovement playerMovement;
    


    //[Header("Other serialized fields")]
    

    private void Start()
    {
        playerMovement = GetComponent<PlayerMovement>();

    }
    // Update is called once per frame
    void Update()
    {

    }


    private void FixedUpdate()
    {
        playerMovement.CalculateInterpolatedPosition();
        playerMovement.WorkingWithInput();
        playerMovement.GetRotation();
        playerMovement.RotatePlayer();

        playerMovement.Move();
    }
}
