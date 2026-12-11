using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AIMotorMovement : MonoBehaviour, IMotorMovement
{
    [Header("From Base Fields")]
    [SerializeField] private MotorMovementBase motorMovementBase;

    public BaseMoveOnSpline BaseMoveOnSpline => motorMovementBase.BaseMoveOnSpline;
    public Quaternion InterpolatedRotation => BaseMoveOnSpline.InterpolatedRotation;
    public TrackPoint FurthestTrackPoint => BaseMoveOnSpline.FurthestTrackPoint;
    private MapController MapController => motorMovementBase.MapController;

    [Header("Specific Fields")]
    private float newVerticalInput;
    private float maxHorizontalInput = 0.7f;
    private float normalHorizontalInput = 0.4f;
    private float newHorizontalInput;

    [SerializeField] private float haftHorizontalRange = 1.5f;

    private MoveState currentState;
    private MoveState previousState;

    private int inFrontHazardIndex;

    // for testing
    private Vector3 targetPoint = new Vector3(-8.56063652f, -2.40973282f, 48.5508347f);



    public void WorkingWithInput()
    {
        if (!IsGrounded())
        {
            newVerticalInput = 0;
        }
        else
        {
            newVerticalInput = 0.8f;
        }


        TrackPoint trackPointBehind = BaseMoveOnSpline.TrackPointBehind;
        TrackPointFollower hazardTrackPointFollower = GetInFrontHazard();

        AIHazardSettings hazardSettings = hazardTrackPointFollower.GetComponent<AIHazardSettings>();
        if (hazardSettings == null) Debug.LogWarning("AIHazardSettings is missing!", this);
        
        TrackPoint hazardTrackPoint = hazardTrackPointFollower.TrackPoint;

        //if AIMotor detects targetPoint as far away as possible, it can change the horizontal sooner 
        // if it only changes horizontalInput when it is too close to the hazard, it's easier to die
        if (trackPointBehind.index + 12 < hazardTrackPoint.index)
        {
            currentState = MoveState.Normal;
        }
        else
        {
            //currentState = MoveState.MoveToTarget;
            DodgeType dodgeType = hazardSettings.DodgeType;
            if (dodgeType == DodgeType.HasSafetyPoint)
            {
                currentState = MoveState.MoveToTarget;
            }

            if (dodgeType == DodgeType.None)
            {
                currentState = MoveState.Normal;
            }

            if (dodgeType == DodgeType.NeedToWait)
            {
                currentState = MoveState.SlowDownToDodge;
            }
        }


        if (currentState == MoveState.Normal)
        {
            if (previousState != MoveState.Normal)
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
            targetPoint = hazardSettings.SafetyPoint.position;
            if (targetPoint == null)
            {
                Debug.Log($"targetPoint is null");
                return;
            }
            //newHorizontalInput = BaseMoveOnSpline.HorizontalInputToTargetPoint(targetPoint);
            newHorizontalInput = BaseMoveOnSpline.HorizontalInputToLateralPlane(targetPoint, hazardTrackPoint);

        }
        else if (currentState == MoveState.SlowDownToDodge)
        {
            


            // first, we want the horizontalInput will push the vehicle into the middle of the road
            targetPoint = Vector3.zero;
            TrackPoint trackPointOfTarget = MapController.TrackPoints[0];
            newHorizontalInput = BaseMoveOnSpline.HorizontalInputToLateralPlane(targetPoint, trackPointOfTarget);

            //Debug.LogWarning($"haven't had the algorithm to slow down to dodge");

            // currently discard the below
            //// then, we want the verticalInput will slow down the vehicle
            //HazardMotion middleHazardMotion = hazardSettings.MiddleHazardMotion;
            //newVerticalInput = BaseMoveOnSpline.VerticalInputToWaitMiddleHazard(middleHazardMotion, hazardTrackPoint);
        }


        newHorizontalInput = Mathf.Clamp(newHorizontalInput, -maxHorizontalInput, maxHorizontalInput) * 2f;
        //Debug.Log($"AIHorizontalInput = {newHorizontalInput}");
        motorMovementBase.SetInput(newVerticalInput, newHorizontalInput);
    }

    private TrackPointFollower GetInFrontHazard()
    {
        HazardHolder hazardHolder = MapController.GetComponentInChildren<HazardHolder>();
        if (hazardHolder == null)
        {
            Debug.LogWarning($"Can't find HazardHolder.cs");
            return null;
        }

        TrackPointFollower[] sortedHazardTrackPointFollowers = hazardHolder.SortedTrackPointFollowers;

        while (inFrontHazardIndex < sortedHazardTrackPointFollowers.Length)
        {
            TrackPointFollower hazardTrackPointFollower = sortedHazardTrackPointFollowers[inFrontHazardIndex];

            if (hazardTrackPointFollower.TrackPoint.index > BaseMoveOnSpline.TrackPointBehind.index)
            {
                return hazardTrackPointFollower;
            }

            inFrontHazardIndex++;
        }

        return null;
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
        //Debug.Log($"IsGrounded: {motorMovementBase.IsGrounded()}", this);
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

        inFrontHazardIndex = 0;
    }


    // this is called simultaneously with Start(), we haven't had rb,
    // so we have to GetComponent rb again
    public void Initialize(MapController mapController, Rigidbody rb, WheelCollider[] wheelColliders)
    {
        if (wheelColliders.Length == 0)
        {
            Debug.LogWarning("No WheelCollider found!", this);
        }

        newHorizontalInput = normalHorizontalInput;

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
        MoveToTarget,
        SlowDownToDodge,
    }    
}
