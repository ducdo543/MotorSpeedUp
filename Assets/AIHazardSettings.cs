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
}

public enum DodgeType
{
    None,
    HasSafetyPoint,
    NeedToWait,
}