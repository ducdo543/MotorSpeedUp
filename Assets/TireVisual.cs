using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TireVisual : MonoBehaviour
{
    [SerializeField] private WheelCollider[] wheelColliders;
    [SerializeField] private TireSpinner tireSpinner;

    // debug
    public WheelCollider[] WheelColliders => wheelColliders;

    private void Start()
    {
        wheelColliders = GetComponentsInChildren<WheelCollider>();
        tireSpinner = GetComponentInChildren<TireSpinner>();
    }

    private void Update()
    {
        wheelColliders[0].GetWorldPose(out Vector3 frontPos, out Quaternion frontRot);
        wheelColliders[1].GetWorldPose(out Vector3 backPos, out Quaternion backRot);

        tireSpinner.RotateTires(frontRot, backRot);
    }

    // debug
    private void FixedUpdate()
    {
        DebugWheelHit(wheelColliders[0]);
        DebugWheelHit(wheelColliders[1]);
    }

    private void DebugWheelHit(WheelCollider wheel)
    {
        if (!wheel.GetGroundHit(out WheelHit hit))
        {
            Debug.Log($"{wheel.name}: Not grounded");
            return;
        }

        Debug.Log(
            $"{wheel.name}\n" +
                $"Hit Point         = {hit.point:R}\n" +
    $"Normal            = {hit.normal:R}\n" +
    $"Force             = {hit.force:R}\n" +
    $"ForwardSlip       = {hit.forwardSlip:R}\n" +
    $"SideSlip          = {hit.sidewaysSlip:R}\n" +
    $"Collider          = {hit.collider.name}\n" +

    $"ForwardDir        = {hit.forwardDir:R}\n" +
    $"SidewaysDir       = {hit.sidewaysDir:R}\n" +

    $"RPM               = {wheel.rpm:R}\n" +
    $"Rotation Speed    = {wheel.rotationSpeed:R}\n" +
    $"Motor Torque      = {wheel.motorTorque:R}\n" +
    $"Brake Torque      = {wheel.brakeTorque:R}\n" +
    $"Steer Angle       = {wheel.steerAngle:R}\n"
        );
    }
}
