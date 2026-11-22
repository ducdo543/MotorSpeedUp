using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class BaseMoveOnSpline
{
    private MapController mapController;
    private Rigidbody rb;
    private Transform transform;


    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    public float MoveSpeed => moveSpeed;

    [Tooltip("When enabled, acceleration and deceleration are ignored. The object instantly reaches the target speed.")]
    [SerializeField] private bool acchieveTargetSpeedInstantly = false;

    [SerializeField] private float acceleration = 10f;
    [SerializeField] private float decelerationForward = 10f;
    [SerializeField] private float decelerationRight = 10f;
    private float decelerationOnSky = 10f;


    [Header("TrackPoint")]


    private TrackPoint furthestTrackPoint = new TrackPoint();
    public TrackPoint FurthestTrackPoint => furthestTrackPoint;

    private TrackPoint trackPointBehind = new TrackPoint();

    private Quaternion previousRotation;
    private Quaternion interpolatedRotation;
    public Quaternion PreviousRotation => previousRotation;
    public Quaternion InterpolatedRotation => interpolatedRotation;

    [Header("Raycast")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float raycastDistance = 6f;

    public void SetFields(MapController mapController, Rigidbody rb, Transform transform)
    {
        this.mapController = mapController;
        this.rb = rb;
        this.transform = transform;

        // decelerationOnSky should be really small compare to rb.mass / Time.fixedDeltaTime, otherwise the player will move upwards when not grounded (cause forward is canceled out, but velocity.y is still not 0, so the player will move upwards)
        decelerationOnSky = (rb.mass / Time.fixedDeltaTime) / 50f;
    }
    private void GetClosestTrackPointBehind(bool isGrounded = true)
    {
        if (trackPointBehind.position == Vector3.zero)
        {
            trackPointBehind = mapController.TrackPoints[0];
        }
        if (furthestTrackPoint.position == Vector3.zero)
        {
            furthestTrackPoint = mapController.TrackPoints[0];
        }

        // project the vehicle onto the ground first
        // , to avoid the vehicle is above the sky, and the logic to calculate trackPointBehind could be wrong
        Vector3 origin = transform.position + Vector3.up * raycastDistance / 2f;
        Vector3 groundPoint = new Vector3();
        bool raycastDetect = false;

        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, raycastDistance, groundLayer))
        {
            groundPoint = hit.point;
            raycastDetect = true;
        }
        else
        {
            raycastDetect = false;
        }

        if (!raycastDetect)
        {
            //Debug.Log("Can't find ground");
            return;
        }

        // becareful, if the vehicle suddently jump to another trackPoint (like when it revive),
        // this logic can't be true anymore cause it supposes that the vehicle moves gradually
        // we will have to set the trackPointBehind again by a method
        Vector3 directionFromTrackPointToPlayer = groundPoint - trackPointBehind.position;
        if (Vector3.Dot(trackPointBehind.rotation * Vector3.forward, directionFromTrackPointToPlayer) < 0)
        {
            //if (trackPointBehind.index == 0)
            //{
            //    Debug.LogWarning("Out of map");
            //    return;
            //}
            for (int i = trackPointBehind.index - 1; i >= 0; i--)
            {
                TrackPoint trackPoint = mapController.TrackPoints[i];
                directionFromTrackPointToPlayer = groundPoint - trackPoint.position;
                if (Vector3.Dot(trackPoint.rotation * Vector3.forward, directionFromTrackPointToPlayer) >= 0)
                {
                    trackPointBehind = trackPoint; // update trackPointBehind
                    //Debug.Log($"trackPointBehind index: {trackPointBehind.index}");
                    break;
                }
            }
        }
        else
        {
            for (int i = trackPointBehind.index + 1; i < mapController.TrackPoints.Count; i++)
            {
                TrackPoint trackPoint = mapController.TrackPoints[i];
                directionFromTrackPointToPlayer = groundPoint - trackPoint.position;
                if (Vector3.Dot(trackPoint.rotation * Vector3.forward, directionFromTrackPointToPlayer) < 0)
                {

                    break;
                }
                trackPointBehind = trackPoint; // update trackPointBehind
                Debug.Log($"trackPointBehind index: {trackPointBehind.index}");
            }
        }
        if (trackPointBehind.index > furthestTrackPoint.index && isGrounded)
        {
            furthestTrackPoint = trackPointBehind;
            Debug.Log($"furthestTrackPoint index: {furthestTrackPoint.index}");
        }
        return;
    }

    public void CalculateInterpolatedPosition(bool isGrounded = true)
    {
        GetClosestTrackPointBehind(isGrounded);

        TrackPoint trackPointAhead = mapController.TrackPoints[trackPointBehind.index + 1];

        Vector3 trackDirection = Vector3.Dot(trackPointAhead.position - trackPointBehind.position, trackPointBehind.rotation * Vector3.forward) * (trackPointBehind.rotation * Vector3.forward);
        // changing the logic of CalculatedInterpolated so that when only going left or right, it never changes trackPointBehind, 
        // with the old logic: Vector3 trackDirection = trackPointAhead.position - trackPointBehind.position,
        // this may occur, because if trackPointBehind -1 +1 constantly, the motor change its rotation constantly, 
        // imagine going right but rotation change back and forth, that affects player experiences
        float t = Vector3.Dot(transform.position - trackPointBehind.position, trackDirection) / trackDirection.sqrMagnitude;
        t = Mathf.Clamp01(t);

        interpolatedRotation = Quaternion.Slerp(trackPointBehind.rotation, trackPointAhead.rotation, t);
        interpolatedRotation.Normalize();

        // for debug draw
        Debug.DrawLine(trackPointBehind.position + new Vector3(0, 1f, 0), trackPointAhead.position + new Vector3(0, 1f, 0), Color.blue);
        Debug.DrawLine(trackPointBehind.position + new Vector3(0, 1f, 0), trackPointBehind.position + trackDirection + new Vector3(0, 1f, 0), Color.blue);
        Vector3 interpolatedPosition = Vector3.Lerp(trackPointBehind.position, trackPointBehind.position + trackDirection, t);
        Debug.DrawLine(transform.position + new Vector3(0, 1f, 0), interpolatedPosition + new Vector3(0, 1f, 0), Color.blue);
    }

    public void Move(float verticalInput, float horizontalInput, bool isGrounded = true)
    {


        WorkingWithAcceleration();

        Vector3 targetVelocityForward = verticalInput * moveSpeed * (interpolatedRotation * Vector3.forward);
        Vector3 targetVelocityRight = horizontalInput * moveSpeed * (interpolatedRotation * Vector3.right);

        // rotate the current velocity based on previous and current rotation, but just use Yaw rotate (rotate around Up Y world axis)

        Vector3 prevForward = Vector3.ProjectOnPlane(previousRotation * Vector3.forward, Vector3.up).normalized;
        Vector3 currForward = Vector3.ProjectOnPlane(interpolatedRotation * Vector3.forward, Vector3.up).normalized;

        Quaternion yawRotation = Quaternion.FromToRotation(prevForward, currForward);
        //Quaternion deltaRotation = interpolatedRotation * Quaternion.Inverse(previousRotation);
        rb.velocity = yawRotation * rb.velocity;


        Vector3 currentVelocityRight;
        Vector3 currentVelocityWithoutRight;

      
        currentVelocityWithoutRight = Vector3.ProjectOnPlane(rb.velocity, interpolatedRotation * Vector3.right);
        currentVelocityRight = Vector3.Dot(rb.velocity, interpolatedRotation * Vector3.right) * (interpolatedRotation * Vector3.right);



        Vector3 speedErrorWithoutRight = targetVelocityForward - currentVelocityWithoutRight;
        Vector3 speedErrorRight = targetVelocityRight - currentVelocityRight;
        
        // addForce to reach the target velocity
        Vector3 forceWithoutRight = Vector3.zero;
        Vector3 forceRight;

        float newDecelerationForward;

        if (!isGrounded)
        {
            // if not grounded, we don't want to add force in world up direction, to avoid conflicting with gravity
            // and deceleration of forward (decelerationOnSky) should be small, if deceleration is too large, forward velocity will be canceled out, and velocity.y is still !0, making the player move upwards, that's weird
            newDecelerationForward = decelerationOnSky;
            forceWithoutRight = Vector3.ProjectOnPlane(speedErrorWithoutRight * newDecelerationForward, Vector3.up);
        }

        if (isGrounded)
        {
            if (targetVelocityForward == Vector3.zero)
            {
                newDecelerationForward = decelerationForward;
                if (Mathf.Abs(currentVelocityWithoutRight.magnitude) < 3f)
                {
                    newDecelerationForward = (rb.mass / Time.fixedDeltaTime) / 10f;
                }

                if (Mathf.Abs(currentVelocityWithoutRight.magnitude) < 0.4f)
                {
                    newDecelerationForward = rb.mass / Time.fixedDeltaTime;
                }
                forceWithoutRight = speedErrorWithoutRight * newDecelerationForward;


                float currentVelocityUp = Vector3.Dot(rb.velocity, interpolatedRotation * Vector3.up);
                if (currentVelocityUp < 0.45f) // remember consider even negative, we don't want to add force in up direction
                {
                    // don't add force in up direction any more to not conflict with wheel collider's suspension, to avoid jitter 
                    forceWithoutRight = Vector3.ProjectOnPlane(forceWithoutRight, interpolatedRotation * Vector3.up);
                }

            }
            else
            {
                forceWithoutRight = speedErrorWithoutRight * acceleration;
                // when accelerate the object, we don't add up force to avoid conflict with wheel collider's suspension, to avoid jitter while moving fast
                forceWithoutRight = Vector3.ProjectOnPlane(forceWithoutRight, interpolatedRotation * Vector3.up);
            }
        }

        if (targetVelocityRight == Vector3.zero)
        {
            forceRight = speedErrorRight * decelerationRight;
        }
        else
        {
            forceRight = speedErrorRight * acceleration;
        }



        rb.AddForce(forceWithoutRight, ForceMode.Force);
        rb.AddForce(forceRight, ForceMode.Force);

        previousRotation = interpolatedRotation;
    }

    private void WorkingWithAcceleration()
    {
        if (!acchieveTargetSpeedInstantly)
        {
            // if acceleration or deceleration surpasses rb.mass / Time.fixedDeltaTime, the player will surpass the target speed in one frame
            // that's not what we want (and this can also cause jitter issue), we will need to reduce acceleration or deceleration
            if (acceleration > rb.mass / Time.fixedDeltaTime || decelerationForward > rb.mass / Time.fixedDeltaTime || decelerationRight > rb.mass / Time.fixedDeltaTime)
            {
                Debug.LogWarning("Acceleration or deceleration is too high, it may cause jitter issue");
            }
        }
        else
        {
            acceleration = rb.mass / Time.fixedDeltaTime;
            decelerationForward = rb.mass / Time.fixedDeltaTime;
            decelerationRight = rb.mass / Time.fixedDeltaTime;
        }
    }

    // maybe not use
    public float GetVelocityForwardWorld()
    {
        
        Vector3 worldForward = Vector3.ProjectOnPlane(interpolatedRotation * Vector3.forward, Vector3.up).normalized;
        float velocityForwardWorld = Vector3.Dot(rb.velocity, worldForward);
        return velocityForwardWorld;
    }

    public void ResetVehicleFields(TrackPoint trackPoint)
    {
        trackPointBehind = trackPoint;
        rb.velocity = Vector3.zero;
    }

    // this method makes sure the AI vehicle will move within a limited horizontal range
    public void AutomaticHorizontalForAI(ref float horizontalInput, float haftHorizontalRange)
    {
        if (horizontalInput == 0)
        {
            return;
        }

        float signedDistance = CalculateDistanceToTrackDirectionPlane();
        if (-haftHorizontalRange < signedDistance && signedDistance < haftHorizontalRange)
        {
            return;
        }

        bool isVehicleOnRightSide = IsVehicleOnRightSide();
        if (isVehicleOnRightSide && horizontalInput > 0)
        {
            horizontalInput = -horizontalInput; // reverse the input to move left
        }
        else if (!isVehicleOnRightSide && horizontalInput < 0)
        {
            horizontalInput = -horizontalInput; // reverse the input to move right
        }
    }

    // check whether the vehicle is on the left or right side of the track direction,
    // if the vehicle is on the left side, return false, if on the right side, return true
    private bool IsVehicleOnRightSide()
    {
        float signedDistance = CalculateDistanceToTrackDirectionPlane();
        if (signedDistance > 0)
        {
            return true; // vehicle is on the right side
        }
        else
        {
            return false; // vehicle is on the left side
        }
    }

    // calculate the distance from the vehicle to the plane formed by the trackDirection and Vector3.up
    private float CalculateDistanceToTrackDirectionPlane()
    {
        float signedDistance = 0f;
        TrackPoint trackPointAhead = mapController.TrackPoints[trackPointBehind.index + 1];
        Vector3 direction = trackPointAhead.position - trackPointBehind.position;

        // create a plane that contains the track direction and is perpendicular to the up vector
        // we get its normal
        Vector3 normal = Vector3.Cross(Vector3.up, direction).normalized;

        // offset between the vehicle position and the track point behind
        Vector3 offset = transform.position - trackPointBehind.position;

        signedDistance = Vector3.Dot(offset, normal);
        return signedDistance;
    }
}
