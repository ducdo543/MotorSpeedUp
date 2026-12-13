using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class HazardMotion : MonoBehaviour
{
    [SerializeField] private bool canDead = false;
    public bool CanDead => canDead;
    [SerializeField] private bool isMotion = false;

    [Header("Hazard Properties")]
    private float delay = 0f;
    [SerializeField] private Transform theHolder; // the gameObject itself rotating, so we lose the original axes, use this instead
    [SerializeField] private HazardProperties hazardProperties;

    private Vector3 startPosition;
    private Vector3 endPosition;
    private Quaternion startRotation;
    private Quaternion endRotation;

    // testing
    public Quaternion StartRotation => startRotation;

    private float currentTime = 0f;

    public void StartMotion()
    {
        Move();
        Rotate();

        currentTime += Time.fixedDeltaTime;
    }
    public void Initialize(float delay = 0f)
    {
        this.delay = delay;
        startPosition = theHolder.localPosition + hazardProperties.offsetFromOriginPosition;
        startRotation = theHolder.localRotation * Quaternion.Euler(hazardProperties.offsetFromOriginAngle);
        endPosition = startPosition + hazardProperties.moveDistance;
        endRotation = startRotation * Quaternion.Euler(hazardProperties.rotateAngle);

        theHolder.localPosition = startPosition;
        theHolder.localRotation = startRotation;
    }


    #region Move
    private void Move()
    {
        float elapsedTime = currentTime - delay;
        float cycleTime = 0f;
        float duration = hazardProperties.moveDuration;

        if (elapsedTime < 0)
        {
            return;
        }

        if (!isMotion || hazardProperties.moveDistance == Vector3.zero)
        {
            return;
        }

        switch (hazardProperties.moveType)
        {
            case LoopType.None:
                if (elapsedTime <= duration)
                {
                    cycleTime = elapsedTime;
                    MoveEase(startPosition, endPosition, cycleTime);
                }
                break; // break the switch
            case LoopType.Loop:
                // we want this case go from start to end then end to start
                float residual = elapsedTime % (duration * 2f);
                if (residual <= duration)
                {
                    cycleTime = residual;
                    MoveEase(startPosition, endPosition, cycleTime);
                }
                else
                {
                    cycleTime = residual - duration;
                    MoveEase(endPosition, startPosition, cycleTime);
                }

                break;
            case LoopType.Yoyo:
                // we want this case go from start to end then start to end
                cycleTime = elapsedTime % duration;
                MoveEase(startPosition, endPosition, cycleTime);
                break;

        }
    }

    private void MoveEase(Vector3 from, Vector3 to, float cycleTime)
    {
        float t = cycleTime / hazardProperties.moveDuration;
        float easedT = DOVirtual.EasedValue(0f, 1f, t, hazardProperties.moveEase);
        theHolder.localPosition = Vector3.Lerp(from, to, easedT);
    }    


    //IEnumerator Move()
    //{
    //    while (isMotion && hazardProperties.moveDistance != Vector3.zero)
    //    {
    //        switch (hazardProperties.moveType)
    //        {
    //            case LoopType.None:
    //                yield return MoveTo(endPosition);
    //                yield break; // exit the while loop
    //            case LoopType.Loop:
    //                yield return MoveTo(endPosition);
    //                yield return MoveTo(startPosition);
    //                break; // break the switch, not the while loop
    //            case LoopType.Yoyo:
    //                yield return MoveTo(endPosition);
    //                theHolder.position = startPosition; // reset position to start
    //                break;
    //        }
    //    }
    //}

    //IEnumerator MoveTo(Vector3 targetPosition)
    //{
    //    float elapsedTime = 0f;
    //    Vector3 beginPosition = theHolder.localPosition;
    //    while (elapsedTime < hazardProperties.moveDuration)
    //    {
    //        float t = elapsedTime / hazardProperties.moveDuration;
    //        float easedT = DOVirtual.EasedValue(0f, 1f, t, hazardProperties.moveEase);
    //        theHolder.localPosition = Vector3.Lerp(beginPosition, targetPosition, easedT);
    //        elapsedTime += Time.deltaTime;
    //        yield return null;
    //    }
    //    theHolder.localPosition = targetPosition;
    //}

    #endregion

    #region Rotate

    private void Rotate()
    {
        // we work with angle instead of quaternion to control the direction of rotation
        // cause slerp of quaternion guess the shortest path
        // but in this project, no need to


        float elapsedTime = currentTime - delay;
        float cycleTime = 0f;
        float duration = hazardProperties.rotateDuration;

        if (elapsedTime < 0)
        {
            return;
        }

        if (!isMotion || hazardProperties.rotateAngle == Vector3.zero)
        {
            return;
        }

        switch (hazardProperties.rotateType)
        {
            case LoopType.None:
                if (elapsedTime <= duration)
                {
                    cycleTime = elapsedTime;
                    RotateEase(startRotation, endRotation, cycleTime);
                }
                break; // break the switch
            case LoopType.Loop:
                // we want this case go from start to end then end to start
                float residual = elapsedTime % (duration * 2f);
                if (residual <= duration)
                {
                    cycleTime = residual;
                    RotateEase(startRotation, endRotation, cycleTime);
                }
                else
                {
                    cycleTime = residual - duration;
                    RotateEase(endRotation, startRotation, cycleTime);
                }
                
                break;
            case LoopType.Yoyo:
                // we want this case go from start to end then start to end
                cycleTime = elapsedTime % duration;
                RotateEase(startRotation, endRotation, cycleTime);
                break;

        }
    }

    private void RotateEase(Quaternion from, Quaternion to, float cycleTime)
    {
        float t = cycleTime / hazardProperties.rotateDuration;
        float easedT = DOVirtual.EasedValue(0f, 1f, t, hazardProperties.rotateEase);
        theHolder.localRotation = Quaternion.Lerp(from, to, easedT);
    }

    //IEnumerator Rotate()
    //{
    //    // we work with angle instead of quaternion to control the direction of rotation
    //    // cause slerp of quaternion guess the shortest path
    //    // but in this project, no need to
    //    while (isMotion && hazardProperties.rotateAngle != Vector3.zero)
    //    {
    //        switch (hazardProperties.rotateType)
    //        {
    //            case LoopType.None:
    //                yield return RotateTo(endRotation);
    //                yield break; // exit the while loop
    //            case LoopType.Loop:
    //                yield return RotateTo(endRotation);
    //                yield return RotateTo(startRotation);
    //                break; // break the switch, not the while loop
    //            case LoopType.Yoyo:
    //                yield return RotateTo(endRotation);
    //                theHolder.localRotation = startRotation; // reset rotation to start
    //                break;
    //        }
    //    }
    //}

    //IEnumerator RotateTo(Quaternion targetRotation)
    //{
    //    float elapsedTime = 0f;
    //    Quaternion beginRotation = theHolder.localRotation;
    //    while (elapsedTime < hazardProperties.rotateDuration)
    //    {
    //        float t = elapsedTime / hazardProperties.rotateDuration;
    //        float easedT = DOVirtual.EasedValue(0f, 1f, t, hazardProperties.rotateEase);
    //        // debug t and easedT
    //        //Debug.Log($"RotateTo: t={t}, easedT={easedT}");
    //        theHolder.localRotation = Quaternion.Lerp(beginRotation, targetRotation, easedT);
    //        elapsedTime += Time.deltaTime;
    //        yield return null;
    //    }
    //    theHolder.localRotation = targetRotation;
    //}

    // discard the comment below
    //    public Quaternion PredictRotation(float additionalTime)
    //    {
    //        Quaternion predictedRotation = startRotation;

    //        float futureTimeFromStart = currentTime + additionalTime;

    //        float futureTimeAfterDelay = futureTimeFromStart - delay;

    //        if (futureTimeAfterDelay < 0f)
    //        {
    //            Debug.Log($"PredictRotation: futureTimeAfterDelay < 0, returning startRotation={startRotation}");
    //            return startRotation; // no change yet
    //        }

    //        float timeAfterDelay = 0f;

    //        while (timeAfterDelay < futureTimeAfterDelay)
    //        {
    //            switch (hazardProperties.rotateType)
    //            {
    //                case LoopType.None:
    //                    return predictedRotation;

    //                case LoopType.Loop:
    //                    predictedRotation = PredictRotationTo(startRotation, endRotation, ref timeAfterDelay, futureTimeAfterDelay);
    //                    if (timeAfterDelay >= futureTimeAfterDelay)
    //                    {
    //                        return predictedRotation;
    //                    }
    //                    predictedRotation = PredictRotationTo(endRotation, startRotation, ref timeAfterDelay, futureTimeAfterDelay);
    //                    break;
    //                case LoopType.Yoyo:
    //                    return predictedRotation;
    //            }
    //        }

    //        return predictedRotation;
    //    }

    //    private Quaternion PredictRotationTo(Quaternion beginRotation, Quaternion targetRotation, ref float timeAfterDelay, float futureTimeAfterDelay)
    //    {
    //        Quaternion predictedRotation = beginRotation;
    //        float elapsedTime = 0f;
    //        while (elapsedTime < hazardProperties.rotateDuration
    //            && timeAfterDelay < futureTimeAfterDelay)

    //        {
    //            float t = elapsedTime / hazardProperties.rotateDuration;
    //            float easedT = DOVirtual.EasedValue(0f, 1f, t, hazardProperties.rotateEase);
    //            // debug t and easedT
    //            //Debug.Log($"RotateTo: t={t}, easedT={easedT}");
    //            predictedRotation = Quaternion.Lerp(beginRotation, targetRotation, easedT);
    //            elapsedTime += Time.deltaTime;
    //            timeAfterDelay += Time.deltaTime;
    //        }

    //        return predictedRotation;
    //    }
#endregion

    public HazardFields GetFields()
    {
        return new HazardFields
        {
            delay = this.delay,
            startPosition = this.startPosition,
            endPosition = this.endPosition,
            startRotation = this.startRotation,
            endRotation = this.endRotation,
        };
    }    

    public void SetFields(HazardFields fields)
    {
        delay = fields.delay;
        startPosition = fields.startPosition;
        endPosition = fields.endPosition;
        startRotation = fields.startRotation;
        endRotation = fields.endRotation;
    }    
}



[Serializable]
public struct HazardProperties
{
    [Header("Move")]
    public LoopType moveType;
    public Vector3 offsetFromOriginPosition;
    public Vector3 moveDistance;
    public float moveDuration;
    public Ease moveEase;

    [Header("Rotate")]
    public LoopType rotateType;
    public Vector3 offsetFromOriginAngle;
    public Vector3 rotateAngle;
    public float rotateDuration;
    public Ease rotateEase;
}

public enum LoopType
{
    None, // none can be means linearly move from start to end and stop
    Yoyo,
    Loop
}

// use this so that we can assign fields of hazards in RaceScene to hazards in PredictionScene
public struct HazardFields
{
    public float delay;
    public Vector3 startPosition;
    public Vector3 endPosition;
    public Quaternion startRotation;
    public Quaternion endRotation;
}
