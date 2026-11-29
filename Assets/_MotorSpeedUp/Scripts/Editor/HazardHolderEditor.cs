using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(HazardHolder))]
public class HazardHolderEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        HazardHolder hazardHolder = (HazardHolder)target;

        if (GUILayout.Button("Sort TrackPointFollowers"))
        {
            hazardHolder.SortArrayBasedOnTrackPointIndex();

            EditorUtility.SetDirty(hazardHolder);
        }
    }
}
