using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

public class MapController : MonoBehaviour
{
    [SerializeField] private int mapID;
    public int MapID => mapID;

    [SerializeField] private Transform hazardHolder;
    public Transform HazardHolder => hazardHolder;

    [SerializeField] private Transform respawnPointHolder;
    public Transform RespawnPointHolder => respawnPointHolder;

    [SerializeField] private List<TrackPoint> trackPoints = new List<TrackPoint>();
    public List<TrackPoint> TrackPoints => trackPoints;

    public void Initialize()
    {
        // initialize children hazardController of hazardHolder
        if (hazardHolder == null)
        {
            Debug.LogWarning($"haven't assign hazardHolder");
        }
        foreach (Transform child in hazardHolder)
        {
            HazardController hazardController = child.GetComponent<HazardController>();
            if (hazardController == null)
            {
                Debug.Log($"missing hazardController");
            }
            hazardController.Initialize();
        }
    }

#if UNITY_EDITOR
    public void SetMap(int mapID, List<TrackPoint> trackPoints)
    {
        this.mapID = mapID;
        this.trackPoints = trackPoints;
    }

    public void SetRespawnPointHolder(Transform respawnPointHolder)
    {
        this.respawnPointHolder = respawnPointHolder;
    }

    public void SetHazardContainer(Transform hazardContainer)
    {
        this.hazardHolder = hazardContainer;
    } 
        
#endif

}

[Serializable]
public struct TrackPoint
{
    public int index;
    public Vector3 position;
    public float percentage;
    public Quaternion rotation;

    public TrackPoint(int index, Vector3 position, float percentage, Quaternion rotation)
    {
            this.index = index;
            this.position = position;
            this.percentage = percentage;
            this.rotation = rotation;
    }
}
