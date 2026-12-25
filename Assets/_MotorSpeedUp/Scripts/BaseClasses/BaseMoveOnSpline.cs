using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.ParticleSystem;

[System.Serializable]
public class BaseMoveOnSpline
{
    private MapController mapController;
    private Rigidbody rb;
    private Transform transform;


    [Header("Movement")]
    [SerializeField] private float moveSpeed = 50f;
    public float MoveSpeed => moveSpeed;

    [Tooltip("When enabled, acceleration and deceleration are ignored. The object instantly reaches the target speed.")]
    [SerializeField] private bool acchieveTargetSpeedInstantly = false;

    // note that, we don't want each motor has its own acceleration or deceleration,
    // cause that can affect the force that we add on them,
    // if one motor has the force (accel or decel) is too large, other motors can't push them
    [SerializeField] private float accelerationForward = 30f;
    [SerializeField] private float accelerationRight = 30f;
    [SerializeField] private float decelerationForward = 30f;
    [SerializeField] private float decelerationRight = 250f;
    private float decelerationOnSky = 10f;



    [Header("TrackPoint")]


    private TrackPoint furthestTrackPoint = new TrackPoint();
    public TrackPoint FurthestTrackPoint => furthestTrackPoint;

    private TrackPoint trackPointBehind = new TrackPoint();
    public TrackPoint TrackPointBehind => trackPointBehind;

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

        PhysicsScene physicsScene = transform.gameObject.scene.GetPhysicsScene();
        if (physicsScene.Raycast(origin, Vector3.down, out RaycastHit hit, raycastDistance, groundLayer))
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
        // we will have to set the trackPointBehind again by another method manually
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
                //Debug.Log($"trackPointBehind index: {trackPointBehind.index}");
            }
        }
        if (trackPointBehind.index > furthestTrackPoint.index && isGrounded)
        {
            furthestTrackPoint = trackPointBehind;
            //Debug.Log($"furthestTrackPoint index: {furthestTrackPoint.index}");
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
                forceWithoutRight = speedErrorWithoutRight * accelerationForward;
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
            forceRight = speedErrorRight * accelerationRight;
            //Debug.Log($"forceRight = {forceRight}");
        }



        rb.AddForce(forceWithoutRight, ForceMode.Force);
        rb.AddForce(forceRight, ForceMode.Force);

        previousRotation = interpolatedRotation;

        Debug.Log($"rb.velocity:R = {rb.velocity:R}", transform);
        Debug.Log($"transform position = {transform.position:R}| predictRigidbody position = {rb.position:R}");
    }

    private void WorkingWithAcceleration()
    {
        if (!acchieveTargetSpeedInstantly)
        {
            // if acceleration or deceleration surpasses rb.mass / Time.fixedDeltaTime, the player will surpass the target speed in one frame
            // that's not what we want (and this can also cause jitter issue), we will need to reduce acceleration or deceleration
            if (accelerationForward > rb.mass / Time.fixedDeltaTime || accelerationRight > rb.mass / Time.fixedDeltaTime || decelerationForward > rb.mass / Time.fixedDeltaTime || decelerationRight > rb.mass / Time.fixedDeltaTime)
            {
                Debug.LogWarning("Acceleration or deceleration is too high, it may cause jitter issue");
            }

            // if acceleration or deceleration == 0, Debug.Log
            if (accelerationForward == 0 || accelerationRight == 0 || decelerationForward == 0 || decelerationRight == 0)
            {
                Debug.Log($"haven't set accerleration or deceleration");
            }
        }
        else
        {
            accelerationForward = rb.mass / Time.fixedDeltaTime;
            accelerationRight = rb.mass / Time.fixedDeltaTime;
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
    public void ReverseSignedHorizontalForAI(ref float horizontalInput, float haftHorizontalRange)
    {
        if (horizontalInput == 0)
        {
            return;
        }

        float signedDistance = DistanceToTrackDirectionPlane(transform.position, trackPointBehind);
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
        float signedDistance = DistanceToTrackDirectionPlane(transform.position, trackPointBehind);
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
    private float DistanceToTrackDirectionPlane(Vector3 targetObjectPosition, TrackPoint trackPointBehindNearTarget)
    {
        float signedDistance = 0f;
        TrackPoint trackPointAheadNearTarget = mapController.TrackPoints[trackPointBehindNearTarget.index + 1];
        Vector3 direction = trackPointAheadNearTarget.position - trackPointBehindNearTarget.position;

        // create a plane that contains the track direction and the up vector,
        // we get its normal
        Vector3 normal = Vector3.Cross(Vector3.up, direction).normalized;

        // offset between the targetObject position and the track point behind
        Vector3 offset = targetObjectPosition - trackPointBehindNearTarget.position;

        signedDistance = Vector3.Dot(offset, normal);
        return signedDistance;
    }

    // no need to use this method
    //public float HorizontalInputToTargetPoint(Vector3 targetPoint)
    //{
    //    Vector3 currentVelocityForward = Vector3.Dot(rb.velocity, interpolatedRotation * Vector3.forward) * (interpolatedRotation * Vector3.forward);

    //    Vector3 directToTarget = targetPoint - transform.position;
    //    // project the directToTarget onto the plane that has normal is interpolatedRotation * Vector3.up
    //    Vector3 directToTargetOnPlane = Vector3.ProjectOnPlane(directToTarget, interpolatedRotation * Vector3.up);


    //    // calculate demandedCurrentVelocityRight based on the directToTargetOnPlane and currentVelocityForward,
    //    // so that when we plus currentVelocityForward and demandedCurrentVelocityRight, we will get a velocity that points to the targetPoint
    //    Vector3 forwardAxis = (interpolatedRotation * Vector3.forward).normalized;
    //    Vector3 directAxis = directToTargetOnPlane.normalized;
    //    // make sure this Dot product is higher than 0, otherwise the target point is behind the vehicle, just log and return 0
    //    float dot = Vector3.Dot(directAxis, forwardAxis);
    //    if (dot < 0)
    //    {
    //        //Debug.Log("Target point is behind the vehicle, horizontalInput may not be accurate");
    //        return 0f;
    //    }
    //        // project directAxis onto forwardAxis
    //    Vector3 directNormalizedOnForward = Vector3.Dot(directAxis, forwardAxis) * forwardAxis;
    //        // now, applying minus-Vector formula to get the rightValue
    //    Vector3 rightValue = directAxis - directNormalizedOnForward; // or we can project directAxis onto interpolatedRotation Right
    //    // in order to add magnitude, we will multiply it with the zoom ratio of currentVelocityForward and directNormalizedOnForward
    //    Vector3 demandedCurrentVelocityRight = rightValue * currentVelocityForward.magnitude / directNormalizedOnForward.magnitude;
    //    // this demandedCurrentVelocityRight is the right velocity we need to have at the current moment so that the total velocity right and forward can point to the targetPoint,
    //    // but the below will consider it as the right velocity after the current frame one frame,
    //    // we will not assign the demandedCurrentVelocityRight to the real currentVelocityRight (we don't want to assign the velocity, cause we have already used Force to move the Vehicle),
    //    // instead, we can consider it as the demandedTargetVelocityRight, cause BaseMoveOnSpline.Move() method's force will gradually push the vehicle to that targetVelocityRight, even though this way is not exactly as the real result of physics, but we can accept, cause it's only different for one frame 

    //    // now calculate the physics force based on demandedTargetVelocityRight
    //    // force.deltaT = mass * deltaV
    //    Vector3 demandedTargetVelocityRight = demandedCurrentVelocityRight;
    //    Vector3 currentVelocityRight = Vector3.Dot(rb.velocity, interpolatedRotation * Vector3.right) * (interpolatedRotation * Vector3.right);
    //    Vector3 demandedHorizontalForce = rb.mass * (demandedTargetVelocityRight - currentVelocityRight) / Time.fixedDeltaTime;

        
    //    float horizontalInput = HorizontalBasedOnForce(demandedHorizontalForce);

    //    // discard the below comment
    //    //when playing with the above horizontalInput, i realize that
    //    // with current horizontalInput, acceleration is not a max value so it can't reach even approximate demandedCurrentVelocityRight
    //    // to solve this problem, i try to add an multiplier for it like below, it still goes to the target point

    //    //horizontalInput *= directToTargetOnPlane.magnitude / 3; // multiplier decrease gradually
    //    //horizontalInput *= 2.5f;
    //    Debug.Log($"HorizontalInput = {horizontalInput}, demandedCurrentVelocityRight = {demandedCurrentVelocityRight}, currentVelocityRight = {currentVelocityRight}");

    //    return horizontalInput;
        

    //}

    public float HorizontalInputToLateralPlane(Vector3 targetPointPosition, TrackPoint trackPointBehindNearTarget)
    {
        // distance of the targetPoint to the middle plane of the track direction nearest to the targetPoint
        float signedDistanceTarget = DistanceToTrackDirectionPlane(targetPointPosition, trackPointBehindNearTarget);
        // distance of the vehicle to the middle plane of the track direction nearest to the player
        float signedDistanceVehicle = DistanceToTrackDirectionPlane(transform.position, trackPointBehind);

        // imagine we move the targetPoint to the trackPointBehind near the vehicle,
        // keep the same signedDistanceTarget,
        // lateral plane is the plane that has normal is interpolatedRotation * Vector3.right and contains that targetPoint after we move it,
        // distance of vehicle to the lateral plane
        float offsetDistance = signedDistanceVehicle - signedDistanceTarget;

        float horizontalInput = 0f;
        // stop the horizontalInput sooner so that the vehicle can decelerate gradually before it reaches the lateral plane
        if (Mathf.Abs(offsetDistance) < 0.4f)
        {
            return horizontalInput;
        }

        horizontalInput = -offsetDistance * 1.3f; // multiplier can be adjusted
        return horizontalInput;

        // TODO: if velocityForward is too high (like going down a slope),
        // signedDistanceVehicle will be larger, 
        // and maybe horizontalInput can't be enough to move the vehicle to the lateral plane,
        // and so the AI vehicle can die
        // maybe we have to slow the vehicle down



        // discard the below comment
        //// we want demandedCurrentVelocityRight is proportional to the offsetDistance and has opposite direction, we can use a multiplier to adjust the sensitivity
        //Vector3 demandedCurrentVelocityRight = -offsetDistance * (interpolatedRotation * Vector3.right) * 2f;
        //// debug offsetDistance
        //Debug.Log($"offsetDistance = {offsetDistance}");
        //// multiplier can be adjusted

        //// this demandedCurrentVelocityRight is the right velocity we need to have at the current moment so that the total velocity right and forward can point to the targetPoint,                                                                                                                
        //// but the below will consider it as the right velocity after the current frame one frame,                                                                                                                
        //// we will not assign the demandedCurrentVelocityRight to the real currentVelocityRight (we don't want to assign the velocity, cause we have already used Force to move the Vehicle),                                                                                                                
        //// instead, we can consider it as the demandedTargetVelocityRight, cause BaseMoveOnSpline.Move() method's force will gradually push the vehicle to that targetVelocityRight, even though this way is not exactly as the real result of physics, but we can accept, cause it's only different for one frame 

        //// now calculate the physics force based on demandedTargetVelocityRight
        //// force.deltaT = mass * deltaV
        //Vector3 demandedTargetVelocityRight = demandedCurrentVelocityRight;
        //Vector3 currentVelocityRight = Vector3.Dot(rb.velocity, interpolatedRotation * Vector3.right) * (interpolatedRotation * Vector3.right);
        //Vector3 demandedHorizontalForce = rb.mass * (demandedTargetVelocityRight - currentVelocityRight) / Time.fixedDeltaTime;


        //horizontalInput = HorizontalBasedOnForce(demandedHorizontalForce);

        ////float horizontalInput = -offsetDistance / 1.5f; // multiplier can be adjusted
        ////Debug.Log($"HorizontalInput = {horizontalInput}, OffsetDistance = {offsetDistance}");

    }

    // discard the below comment
    //public float VerticalInputToWaitMiddleHazard(HazardMotion middleHazardMotion, TrackPoint hazardTrackPoint)
    //{
    //    float verticalInput = 0.8f;
    //    //// In Unity, I'm gonna need to calculate the middle distance between the vehicle and the hazardTrackpoint. So with the current velocity forward (suppose that velocity forward have the same trackDirection of two trackPoints),
    //    //// I can calculate the time to reach the hazard.
    //    //// I will calculate it. First, the distance between the hazard trackPoint and the trackPoint behind where I have an offset index. Then I will multiply it with ten because ten is the distance between two trackPoints.
    //    //// Then I will minus the distance from the vehicle to the checkpoint behind
    //    //float distanceTrackPointToHazard = (hazardTrackPoint.index - trackPointBehind.index) * 10f; // distance between two checkpoints is 10
    //    //// trackPointAhead
    //    //TrackPoint trackPointAhead = mapController.TrackPoints[trackPointBehind.index + 1];
    //    //Vector3 twoTrackPointDirection = trackPointAhead.position - trackPointBehind.position;
    //    //float distannceVehicleToTrackPointBehind = Vector3.Dot(transform.position - trackPointBehind.position, twoTrackPointDirection.normalized);
    //    //float distanceVehicleToHazard = distanceTrackPointToHazard - distannceVehicleToTrackPointBehind;

    //    //float velocityForward = Vector3.Dot(rb.velocity, interpolatedRotation * Vector3.forward);
    //    //if (velocityForward <= 0)
    //    //{
    //    //    // if the vehicle is not moving forward, we can't calculate the time to reach the hazard, so we just return a positive verticalInput to move forward
    //    //    return velocityForward = 0.8f;
    //    //}

    //    //float timeToReachHazard = distanceVehicleToHazard / velocityForward;

    //    float timeToReachHazard = PredictTimeToReachHazard(hazardTrackPoint, verticalInput);
    //    //Debug.Log($"timeToReachHazard = {timeToReachHazard}");

    //    // we want to know at after that timeToReachHazard, the middleHazardMotion will be at what position or rotation
    //    if (middleHazardMotion == null)
    //    {
    //        Debug.LogWarning($"middleHazardMotion is null");
    //        return verticalInput;
    //    }
    //    Quaternion predictedHazardRotation = middleHazardMotion.PredictRotation(timeToReachHazard);
    //    // turn this into euler and debug.log
    //    Debug.Log($"Predicted Hazard Rotation: {predictedHazardRotation.eulerAngles}");

    //    return verticalInput;
    //}

    //private float PredictTimeToReachHazard(TrackPoint hazardTrackPoint, float verticalInput)
    //{
    //    // we will assume that the vehicle velocity forward has the same direction of two trackPoints
    //    // we can't assume this velocity constant, cause some parts of the road are slope
    //    // we also assume that the vehicle won't change its acceleration and
    //    // not on sky (not different from isGrounded)
    //    // and we assume friction force is so small that we can ignore it

    //    float timeToReachHazard = 0f;

    //    float currentVelocityForward = Vector3.Dot(rb.velocity, interpolatedRotation * Vector3.forward);
    //    float nextFrameVelocityForward = 0f;

    //    int proceedIndex = trackPointBehind.index;
    //    float targetVelocityForwardBasedOnInput = verticalInput * moveSpeed;

    //    Vector3 middleTrack = mapController.TrackPoints[proceedIndex + 1].position - mapController.TrackPoints[proceedIndex].position;
    //    // travelDistance is calculated based on the future trackPointBehind
    //    float traveledDistance = Vector3.Dot(transform.position - trackPointBehind.position, middleTrack.normalized);

    //    while (proceedIndex < hazardTrackPoint.index)
    //    {

    //        // the force we add like in Move() method
    //        float forceForwardAdd = (targetVelocityForwardBasedOnInput - currentVelocityForward) * accelerationForward;
    //        // gravity force on middleTrack
    //        float gravityForceOnMiddleTrack = Vector3.Dot(Physics.gravity, middleTrack.normalized) * rb.mass;
    //        // F.DeltaT = m.DeltaV
    //        nextFrameVelocityForward = currentVelocityForward + (forceForwardAdd + gravityForceOnMiddleTrack) * Time.fixedDeltaTime / rb.mass;
    //        // distance = (v1 + v2) / 2 * t
    //        float deltaDistance = (currentVelocityForward + nextFrameVelocityForward) / 2f * Time.fixedDeltaTime;
    //        traveledDistance += deltaDistance;
    //        currentVelocityForward = nextFrameVelocityForward;

    //        timeToReachHazard += Time.fixedDeltaTime;
    //        if (traveledDistance >= middleTrack.magnitude)
    //        {
    //            proceedIndex++;
    //            traveledDistance = 0f;
    //        }
    //    }

    //    return timeToReachHazard;
    //}

    // no need to use this method
    //private float HorizontalBasedOnForce(Vector3 demandedHorizontalForce)
    //{
    //    // forceRight = speedErrorRight * accelerationRight;,
    //    // we do this on Move() method, so we can reverse the formula to get the horizontalInput based on the demandedHorizontalForce
    //    Vector3 speedErrorRight = demandedHorizontalForce / accelerationRight;
    //    Vector3 currentVelocityRight = Vector3.Dot(rb.velocity, interpolatedRotation * Vector3.right) * (interpolatedRotation * Vector3.right);
    //    Vector3 assumptionTargetVelocityRight = speedErrorRight + currentVelocityRight;
    //    float horizontalInput = Vector3.Dot(assumptionTargetVelocityRight, interpolatedRotation * Vector3.right) / moveSpeed; // use dot to retain the sign of the vector

    //    return horizontalInput;
    //}
}
