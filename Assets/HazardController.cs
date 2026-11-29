using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HazardController : MonoBehaviour
{
    private float delay = 0f;
    [SerializeField] private List<HazardMotion> hazardMotions = new List<HazardMotion>();

    [Header("Dodge type for AI vehicles")]
    [SerializeField] private DodgeType dodgeType;
    public DodgeType DodgeType => dodgeType;

    [SerializeField] private Transform safetyPoint;
    public Transform SafetyPoint => safetyPoint;

    private void Start()
    {
        // random delay
        delay = Random.Range(0f, 2f);

        foreach (var hazardMotion in hazardMotions)
        {
            hazardMotion.StartMotion(delay);
        }
    }
}

public enum DodgeType
{
    None,
    HasSafetyPoint,

}

