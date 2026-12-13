using Dreamteck.Splines;
using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEditor;
using Random = UnityEngine.Random;

#if UNITY_EDITOR
namespace Map
{
    public class MapCreator : MonoBehaviour
    {
        [Header("Spline Properties")]
        [SerializeField] private MapSplineProperties mapSplineProperties;

        [Header("References")]
        [SerializeField] private SplineComputer splineComputer;

        [Header("Number of Map Parts")]
        [SerializeField] private int numberOfMapParts;
        private int lastUsedMapPartIndex = 0;
        [SerializeField] private MapPart mapPartPrefab;
        [SerializeField] private Transform mapPartsParent;

        [Header("MapInfo")]
        public string baseFolderPath;

        [Header("Track Points")]
        [SerializeField] private int trackPointInterval;
        [SerializeField] private int minHazardDistance = 2; // calculated in track point index
        private List<TrackPoint> trackPoints;
        private HashSet<int> abyssTrackPointIndexes = new HashSet<int>();
        private HashSet<int> nearRespawnPointTrackPointIndexes = new HashSet<int>();
        private int numberOfTrackPointsBehindGoalGate = 0; 
        private HashSet<int> nearHazardTrackPointIndexes = new HashSet<int>();

        [Header("Goal Point")]
        [SerializeField] private GameObject goalPointPrefab;

        [Header("Hazard Properties")]
        [SerializeField] private List<HazardProperties> hazardPropertiesList;

        [Header("Debug")]
        [SerializeField] private MapController mapControllerForDebug;
        private void OnValidate()
        {

            // if the number of map parts is changed in the inspector, we need to create or remove map parts accordingly
            if (lastUsedMapPartIndex != numberOfMapParts)
            {
                lastUsedMapPartIndex = numberOfMapParts;
                CreateGameObjectMapParts();
            }
        }

        // create map parts and assign the same spline computer to them
        private void CreateGameObjectMapParts()
        {
            if (mapPartsParent.childCount < numberOfMapParts)
            {
                for (int i = mapPartsParent.childCount; i < numberOfMapParts; i++)
                {
                    MapPart newMapPart = Instantiate(mapPartPrefab, mapPartsParent);
                    newMapPart.AssignSplineComputer(splineComputer);
                }
            }
            else if (mapPartsParent.childCount > numberOfMapParts)
            {
                numberOfMapParts = mapPartsParent.childCount;
            }

        }

        // adjust map part clip range automatic according to the number of map parts
        public void AutoAdjustClipRange()
        {
            float totalLength = splineComputer.CalculateLength();
            float clipRange = totalLength / mapPartsParent.childCount;
            float clipRangePercentage = clipRange / totalLength;

            float startClip = 0f;
            float endClip = 0f;
            for (int i = 0; i < mapPartsParent.childCount; i++)
            {
                MapPart mapPart = mapPartsParent.GetChild(i).GetComponent<MapPart>();
                if (mapPart != null)
                {
                    endClip = startClip + clipRangePercentage;
                    mapPart.SetClipRange(startClip, endClip);
                    startClip = endClip;

                }
            }
        }


        // create spline points 
        public void AutoCreateSplinePoints()
        {
            var points = mapSplineProperties.GenerateRandomPoints();

            SplinePoint[] splinePoints = new SplinePoint[points.Count];

            for (int i = 0; i < points.Count; i++)
            {
                splinePoints[i] = new SplinePoint(points[i]);
                splinePoints[i].size = 1f;
                splinePoints[i].color = Color.white;
                splinePoints[i].normal = Vector3.up;
            }

            splineComputer.SetPoints(splinePoints);
            splineComputer.RebuildImmediate();


        }

        public void SaveMeshAndMapPrefab(int mapID, string prefabFolderPath)
        {
            // save meshes
            for (int i = 0; i < mapPartsParent.childCount; i++)
            {
                MapPart mapPart = mapPartsParent.GetChild(i).GetComponent<MapPart>();
                if (mapPart != null)
                {
                    mapPart.BakeAndSaveMeshes(baseFolderPath, mapID, i);
                }
            }

            // save map prefab
            GameObject mapPrefab = CreatingMapPrefab(mapID);

            string prefabPath = $"{prefabFolderPath}/Map_{mapID.ToString("D2")}.prefab";

            UnityEditor.PrefabUtility.SaveAsPrefabAsset(
                mapPrefab,
                prefabPath
            );

            // after saving the prefab, we can destroy the generated map prefab in the scene
            DestroyImmediate(mapPrefab);

            // unbake the meshes to free up memory
            for (int i = 0; i < mapPartsParent.childCount; i++)
            {
                MapPart mapPart = mapPartsParent.GetChild(i).GetComponent<MapPart>();
                if (mapPart != null)
                {
                    mapPart.UnbakeSplineMeshes();
                }
            }

            // add track points to mapController for debug
            mapControllerForDebug.SetMap(mapID, trackPoints);

        }

        private GameObject CreatingMapPrefab(int mapID)
        {
            AutoCreateTrackPoints();

            GameObject mapParent = new GameObject($"Map_{mapID.ToString("D2")}");
            MapController mapParentController = mapParent.AddComponent<MapController>();
            mapParentController.SetMap(mapID, trackPoints);
            List<TrackPoint> mapParentTrackPoints = mapParentController.TrackPoints;

            // creating map parts gameObjects without spline mesh components
            for (int i = 0; i < mapPartsParent.childCount; i++)
            {
                GameObject mapPartGenerated = new GameObject($"MapPart_{i.ToString("D2")}");
                mapPartGenerated.transform.SetParent(mapParent.transform);


                GameObject roadMesh = new GameObject($"RoadMesh");
                roadMesh.transform.SetParent(mapPartGenerated.transform);

                roadMesh.layer = LayerMask.NameToLayer("Ground");

                Mesh roadMeshAsset = mapPartsParent.GetChild(i).GetComponent<MapPart>().LoadRoadMeshAsset();
                roadMesh.AddComponent<MeshFilter>();
                roadMesh.GetComponent<MeshFilter>().sharedMesh = roadMeshAsset;
                roadMesh.AddComponent<MeshRenderer>();
                roadMesh.GetComponent<MeshRenderer>().sharedMaterial = mapPartsParent.GetChild(i).GetComponent<MapPart>().GetRoadMaterial();
                roadMesh.AddComponent<MeshCollider>();
                roadMesh.GetComponent<MeshCollider>().sharedMesh = roadMeshAsset;



                GameObject wallMesh = new GameObject($"WallMesh");
                wallMesh.transform.SetParent(mapPartGenerated.transform);

                Mesh wallMeshAsset = mapPartsParent.GetChild(i).GetComponent<MapPart>().LoadWallMeshAsset();
                wallMesh.AddComponent<MeshFilter>();
                wallMesh.GetComponent<MeshFilter>().sharedMesh = wallMeshAsset;
                wallMesh.AddComponent<MeshRenderer>();
                wallMesh.GetComponent<MeshRenderer>().sharedMaterial = mapPartsParent.GetChild(i).GetComponent<MapPart>().GetWallMaterial();
                wallMesh.AddComponent<MeshCollider>();
                wallMesh.GetComponent<MeshCollider>().sharedMesh = wallMeshAsset;

            }

            // creating goal gameObject
            GameObject goalPoint = (GameObject) PrefabUtility.InstantiatePrefab(goalPointPrefab, mapParent.transform);

            float length = splineComputer.CalculateLength();
            SplineSample goalPointSample = splineComputer.Evaluate((length - 100f) / length); // set the goal point at the end of the track, with an offset of 100 units

            goalPoint.transform.position = goalPointSample.position;
            goalPoint.transform.rotation = goalPointSample.rotation;

            // adding some trackPointIndexes to afterGoalGateTrackPointIndexes,
            // so that we don't create hazards too close to or after the goal gate
            numberOfTrackPointsBehindGoalGate = Mathf.CeilToInt(100f / trackPointInterval); // 100 units after the goal point and ceil means we will include the track point that is beyond the goal point 1 track point
            

            // creating respawn points
            CreatingRespawnPoints(mapParent, mapParentTrackPoints);

            // creating hazards
            CreatingHazards(mapParent, mapParentTrackPoints);

            return mapParent;
        }

        public void AutoCreateTrackPoints()
        {
            //reset abyss track point indexes
            abyssTrackPointIndexes = new HashSet<int>();

            trackPoints = new List<TrackPoint>();
            //Debug.Log($"Spline length: {splineComputer.CalculateLength()}");
            float totalLength = splineComputer.CalculateLength();
            
            int numberOfTrackPoints = Mathf.FloorToInt(totalLength / trackPointInterval) + 1;
            //Debug.Log($"Total length: {totalLength}, number of track points: {numberOfTrackPoints}");

            int mapPartIndex = -1;
            // startClip and endClip will be from infinite negative
            double startClip = double.NegativeInfinity;
            double endClip = double.NegativeInfinity;

            if (numberOfTrackPoints < 2)
            {
                Debug.LogWarning("Not enough track points to do anything. Please check the trackPointInterval and the length of the spline.");
                return;
            }

            for (int i = 0; i < numberOfTrackPoints; i++)
            {
                float percent = (float)i * trackPointInterval / totalLength;
                //Debug.Log($"Track point {i}: percent = {percent}");
                //Debug.Log("1 is working");
                SplineSample sample = splineComputer.Evaluate(percent);
                // see whether the track point is in the abyss, if the track point is out of clip range of all map parts, then it is in the abyss
                bool isInAbyss = false;
                //Debug.Log("2 is working");

                while (mapPartIndex < mapPartsParent.childCount)
                {

                    if (sample.percent >= startClip && sample.percent <= endClip)
                    {
                        break;
                    }
                    else if (sample.percent < startClip)
                    {
                        isInAbyss = true;
                        break;
                    }
                    else if (sample.percent > endClip)
                    {
                        mapPartIndex++;
                        MapPart mapPart = mapPartsParent.GetChild(mapPartIndex).GetComponent<MapPart>();
                        mapPart.GetClipRange(out startClip, out endClip);
                    }


                }

                // modify the track point according to the SampleModifier of the spline user
                if (mapPartIndex == 0)
                {
                    //Debug.Log($"sample position first: {sample.position}");
                    mapPartsParent.GetChild(mapPartIndex).GetComponent<MapPart>().ApplySampleModifiers(ref sample);
                    //Debug.Log($"sample position after: {sample.position}");
                }

                if (isInAbyss)
                {
                    abyssTrackPointIndexes.Add(i);
                }

                TrackPoint trackPoint = new TrackPoint(i, sample.position, (float)i / numberOfTrackPoints, sample.rotation);
                trackPoints.Add(trackPoint);

            }


        }

        private void CreatingRespawnPoints(GameObject mapParent, List<TrackPoint> mapParentTrackPoints)
        {
            // reset nearRespawnPointTrackPointIndexes
            nearRespawnPointTrackPointIndexes = new HashSet<int>();

            MapController mapController = mapParent.GetComponent<MapController>();

            GameObject respawnPointsContainer = new GameObject("RespawnPoints");
            respawnPointsContainer.transform.SetParent(mapParent.transform);
            mapController.SetRespawnPointHolder(respawnPointsContainer.transform);

            // respawn point interval is 9 track points, but if trackPoint is in the abyss, we need to check the next track point
            int index = 0;
            int mapTrackPointRemain = mapParentTrackPoints.Count - numberOfTrackPointsBehindGoalGate;
            while (index < mapTrackPointRemain)
            {

                if (!abyssTrackPointIndexes.Contains(index))
                {
                    // if after the respawn point there is an abyss in the range of 4 indexes, we can't create respawn point
                    for (int i = index + 1; i <= Mathf.Min(mapTrackPointRemain - 1, index + 4); i++)
                    {
                        if (abyssTrackPointIndexes.Contains(i))
                        {
                            goto NextCase;
                        }
                    }

                    GameObject respawnPoint = new GameObject($"RespawnPoint_{index.ToString("D2")}");
                    respawnPoint.transform.SetParent(respawnPointsContainer.transform);

                    TrackPointFollower trackPointFollower = respawnPoint.AddComponent<TrackPointFollower>();
                    trackPointFollower.trackPointIndexCorrespondingTo = index;
                    trackPointFollower.ChangeTransformBasedOnTrackPoint(mapController);
                    


                    // Around the respawn point, the index itself and the two indexes before and those of after are not allowed to generate hazard, we set a flag for them
                    for (int i = Mathf.Max(0, index - 2); i <= Mathf.Min(mapTrackPointRemain - 1, index + 2); i++)
                    {
                        nearRespawnPointTrackPointIndexes.Add(i);
                    }

                NextCase:
                    index += 9;
                }
                else
                {

                    index++;
                }
            }
        }

        private void CreatingHazards(GameObject mapParent, List<TrackPoint> mapParentTrackPoints)
        {
            // reset nearHazardTrackPointIndexes
            nearHazardTrackPointIndexes = new HashSet<int>();

            MapController mapController = mapParent.GetComponent<MapController>();


            Transform hazardsContainer = new GameObject("Hazards").transform;
            hazardsContainer.SetParent(mapParent.transform);
            mapController.SetHazardContainer(hazardsContainer);

            HazardHolder hazardHolder = hazardsContainer.AddComponent<HazardHolder>();

            
            List<int> availableIndexesRemain = new List<int>();
            for (int i = 0; i < mapParentTrackPoints.Count - numberOfTrackPointsBehindGoalGate; i++)
            {
                if (!abyssTrackPointIndexes.Contains(i) && !nearRespawnPointTrackPointIndexes.Contains(i))
                {
                    availableIndexesRemain.Add(i);
                }
            }

            Debug.Log($"available track points to create hazards: {availableIndexesRemain.Count}");

            foreach (var hazardProperties in hazardPropertiesList)
            {
                for (int i = 0; i < hazardProperties.numberOfHazard; i++)
                {
                    if (availableIndexesRemain.Count == 0)
                    {
                        Debug.LogWarning("No more available track points to place hazards.");
                        goto EndGeneratingHazards;
                    }

                    int trackPointIndex = -1;
                    while (true)
                    {
                        int randomListIndex = Random.Range(0, availableIndexesRemain.Count);
                        trackPointIndex = availableIndexesRemain[randomListIndex];
                        if (!nearHazardTrackPointIndexes.Contains(trackPointIndex))
                        {
                            break;
                        }
                        else
                        {
                            availableIndexesRemain.RemoveAt(randomListIndex);
                            if (availableIndexesRemain.Count == 0)
                            {
                                Debug.LogWarning("No more available track points to place hazards.");

                                goto EndGeneratingHazards;
                            }
                        }
                    }

                    // depends on minHazardsDistance, some indexes before and indexes after the hazard point are not allowed to generate hazard, we set a flag for them
                    for (int j = Mathf.Max(0, trackPointIndex - minHazardDistance); j <= Mathf.Min(mapParentTrackPoints.Count - 1, trackPointIndex + minHazardDistance); j++)
                    {
                        nearHazardTrackPointIndexes.Add(j);
                    }

                    
                    
                    GameObject hazard = (GameObject)PrefabUtility.InstantiatePrefab(hazardProperties.hazardPrefab, hazardsContainer);
                    
                    TrackPointFollower trackPointFollower = hazard.GetComponent<TrackPointFollower>();
                    trackPointFollower.trackPointIndexCorrespondingTo = trackPointIndex;
                    trackPointFollower.ChangeTransformBasedOnTrackPoint(mapController);

                    hazardHolder.AddTrackPoint(trackPointFollower);
                }
            }

            EndGeneratingHazards:;

            hazardHolder.SortArrayBasedOnTrackPointIndex();

        }

        [Serializable]
        private struct MapSplineProperties
        {
            public float mapLengthZ;
            public float mapWidthX;
            public float mapHeightY;

            public float startCurvePointZ; // we need the first roadPart to be straight 

            public float minDistanceZBetweenPoints;
            public float maxDistanceZBetweenPoints;

            // create random points 
            public List<Vector3> GenerateRandomPoints()
            {
                List<Vector3> points = new List<Vector3>();

                Vector3 startPoint = new Vector3(0f, 0f, 0f);
                Vector3 startCurvePoint = new Vector3(0f, 0f, startCurvePointZ);
                Vector3 endPoint = new Vector3(0f, 0f, mapLengthZ);

                points.Add(startPoint);
                points.Add(startCurvePoint);

                float currentZ = startCurvePointZ;
                while (true)
                {
                    float randomDistanceZ = Random.Range(minDistanceZBetweenPoints, maxDistanceZBetweenPoints);
                    currentZ += randomDistanceZ;

                    if (currentZ >= mapLengthZ - minDistanceZBetweenPoints)
                    {
                        break;
                    }

                    float randomX = Random.Range(-mapWidthX / 2f, mapWidthX / 2f);
                    float randomY = Random.Range(-mapHeightY / 2f, mapHeightY / 2f);
                    points.Add(new Vector3(randomX, randomY, currentZ));

                }

                points.Add(endPoint);

                return points;
            }
        }

        [Serializable]
        private struct HazardProperties
        {
            public GameObject hazardPrefab;
            public int numberOfHazard;
        }
    }
}
#endif