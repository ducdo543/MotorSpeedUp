using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AIHazardSettings : MonoBehaviour
{
    [Header("Dodge type for AI vehicles")]
    [SerializeField] private DodgeType dodgeType;
    public DodgeType DodgeType => dodgeType;

    [SerializeField] private Transform safetyPoint;
    public Transform SafetyPoint => dodgeType == DodgeType.HasSafetyPoint ? safetyPoint : null;

    // a middle hazard motion that can collide with the vehicle, we will consider it
    [SerializeField] private HazardMotion middleHazardMotion; 
    public HazardMotion MiddleHazardMotion => middleHazardMotion;
}

public enum DodgeType
{
    None,
    HasSafetyPoint,
    NeedToWait,
}