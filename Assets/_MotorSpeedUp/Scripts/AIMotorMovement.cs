using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AIMotorMovement : MonoBehaviour, IMotorMovement
{

    [Header("Specific Fields")]
    private float newVerticalInput;
    private float maxHorizontalInput = 0.7f;
    private float normalHorizontalInput = 1f;
    private float newHorizontalInput;

    [SerializeField] private float haftHorizontalRange = 2f;

    private MoveState currentState;
    private MoveState previousState;

    // for testing
    private Vector3 targetPoint = new Vector3(-8.56063652f, -2.40973282f, 48.5508347f);

    [Header("Base Fields")]
    [SerializeField] private MotorMovementBase motorMovementBase;

    public BaseMoveOnSpline BaseMoveOnSpline => motorMovementBase.BaseMoveOnSpline;
    public Quaternion InterpolatedRotation => BaseMoveOnSpline.InterpolatedRotation;
    public TrackPoint FurthestTrackPoint => BaseMoveOnSpline.FurthestTrackPoint;



    public void WorkingWithInput()
    {
        if (!IsGrounded())
        {
            newVerticalInput = 0;
        }
        else
        {
            newVerticalInput = 1f;
        }


        TrackPoint trackPointBehind = BaseMoveOnSpline.GetTrackPointBehind();
        if (trackPointBehind.index < 6)
        {
            currentState = MoveState.MoveToTarget;
        }
        else
        {
            currentState = MoveState.Normal;
        }

        if (currentState == MoveState.Normal)
        {
            if (previousState == MoveState.MoveToTarget)
            {
                newHorizontalInput = normalHorizontalInput;
            }
        }

        previousState = currentState;

        if (currentState == MoveState.Normal)
        {
            BaseMoveOnSpline.ReverseSignedHorizontalForAI(ref newHorizontalInput, haftHorizontalRange);
        }
        else if (currentState == MoveState.MoveToTarget)
        {
            newHorizontalInput = BaseMoveOnSpline.CalculateHorizontalInputToTargetPoint(targetPoint);
        }

        newHorizontalInput = Mathf.Clamp(newHorizontalInput, -maxHorizontalInput, maxHorizontalInput) * 2f;
        //Debug.Log($"AIHorizontalInput = {newHorizontalInput}");
        motorMovementBase.SetInput(newVerticalInput, newHorizontalInput);
    }

    public void Move()
    {

        BaseMoveOnSpline.Move(newVerticalInput, newHorizontalInput, IsGrounded());

        motorMovementBase.SetWheelTorque();
    }

    public void SetNoInput()
    {
        newVerticalInput = 0;
        newHorizontalInput = 0;

        motorMovementBase.SetInput(newVerticalInput, newHorizontalInput);
    }

    public bool IsGrounded()
    {
        return motorMovementBase.IsGrounded();
    }

    public void RotatePlayer()
    {

        motorMovementBase.RotatePlayer();

    }


    public void CalculateInterpolatedPosition()
    {
        motorMovementBase.CalculateInterpolatedPosition();
    }

    public void ResetVehicleFields(TrackPoint trackPoint)
    {
        motorMovementBase.ResetVehicleFields(trackPoint);
    }


    // this is called simultaneously with Start(), we haven't had rb,
    // so we have to GetComponent rb again
    public void Initialize(MapController mapController, Rigidbody rb, WheelCollider[] wheelColliders)
    {
        if (wheelColliders.Length == 0)
        {
            Debug.LogWarning("No WheelCollider found!", this);
        }

        motorMovementBase.Initialize(transform, mapController, rb, wheelColliders);


    }

    private void OnDrawGizmosSelected()
    {

        Vector3 start = transform.position + transform.up * 1f;
        Vector3 end = start - transform.up * motorMovementBase.CastDistance;

        // draw the boxcast gizmo
        Gizmos.matrix = Matrix4x4.TRS(
            transform.position + new Vector3(0, 1f, 0),
            transform.rotation,
            Vector3.one);

        Gizmos.DrawWireCube(
            Vector3.zero,
            motorMovementBase.HalfExtents * 2f);

        // draw castDistance line
        Gizmos.matrix = Matrix4x4.identity;
        Gizmos.color = Color.red;
        Gizmos.DrawLine(start, end);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawSphere(targetPoint + Vector3.up * 0.5f, 3f);
    }

    // creating enum for movement state
    private enum MoveState
    {
        Normal,
        MoveToTarget
    }    
}
