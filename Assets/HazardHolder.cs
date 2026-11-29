using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class HazardHolder : MonoBehaviour
{
    [SerializeField] private TrackPointFollower[] sortedTrackPointFollowers = new TrackPointFollower[0];
    public TrackPointFollower[] SortedTrackPointFollowers => sortedTrackPointFollowers;

    private void Start()
    {
        if (sortedTrackPointFollowers.Length == 0)
        {
            Debug.LogWarning("haven't assigned sortedTrackPointFollowers", this);
        }

        if (transform.childCount != sortedTrackPointFollowers.Length)
        {
            Debug.LogWarning("need to reset the array", this);
        }

        if (!IsArraySorted())
        {
            Debug.LogWarning("TrackPointFollowers array is not sorted!", this);
        }
    }

    private bool IsArraySorted()
    {
        for (int i = 1; i < sortedTrackPointFollowers.Length; i++)
        {
            int previousIndex = sortedTrackPointFollowers[i - 1].TrackPoint.index;
            int currentIndex = sortedTrackPointFollowers[i].TrackPoint.index;

            if (previousIndex > currentIndex)
                return false;
        }

        return true;
    }

#if UNITY_EDITOR
    public void SortArrayBasedOnTrackPointIndex()
    {
        Array.Sort(sortedTrackPointFollowers,
            (a, b) => a.TrackPoint.index.CompareTo(b.TrackPoint.index));
    }

    public void AddTrackPoint(TrackPointFollower trackPointFollower)
    {
        List<TrackPointFollower> followers = new(sortedTrackPointFollowers);

        followers.Add(trackPointFollower);

        sortedTrackPointFollowers = followers.ToArray();
    }    
#endif
}
