using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MotorSpeedUp.Data;

public class RaceInitializer : MonoBehaviour
{
    [SerializeField] private CameraTargetController cameraTargetController;

    [Header("Prefabs")]
    [SerializeField] private GameObject motorGameplayPrefab;
    [SerializeField] private GameObject aiMotorGameplayPrefab;

    [Header("Fields For Registration")]
    [SerializeField] private UIRaceManager uiRaceManager;

    [Header("Other SerializeFields")]
    [SerializeField] private MotorBikerSpawner motorBikerSpawner;

    [SerializeField] private PredictionSceneManager predictionSceneManager;

    private GameObject motorGameplay;
    private GameObject aiMotorGameplay;
    private GameObject predictionAIMotorGameplay;
    private GameObject map;
    private GameObject predictionMap;

    private void Awake()
    {
        map = SpawnMap();
        // Initialize for mapController
        MapController mapController = map.GetComponent<MapController>();
        mapController.Initialize();
        // create predictMap
        predictionMap = Instantiate(map); // no need to call its children initialize()

        // spawn the main motor and biker
        motorGameplay = Instantiate(motorGameplayPrefab, transform);
        MotorType motorType = GameManager.Instance.DataManager.MotorSpeedUpData.MotorType;
        BikerType bikerType = GameManager.Instance.DataManager.MotorSpeedUpData.BikerType;
        motorBikerSpawner.SpawnMotorBiker(motorGameplay.transform, motorType, bikerType);
        // set active false for motorGameplay for testing
        motorGameplay.SetActive(false);

        // spawn the AI motor and biker, test with the same motor as the main motor first
        aiMotorGameplay = Instantiate(aiMotorGameplayPrefab, transform);
        MotorType aiMotorType = GameManager.Instance.DataManager.MotorSpeedUpData.MotorType;
        BikerType aiBikerType = GameManager.Instance.DataManager.MotorSpeedUpData.BikerType;
        motorBikerSpawner.SpawnMotorBiker(aiMotorGameplay.transform, aiMotorType, aiBikerType);


        // discard
        //predictionAIMotorGameplay = Instantiate(aiMotorGameplayPrefab); // making this a root so that we can move it to another scene later
        //MotorType predictionAIMotorType = GameManager.Instance.DataManager.MotorSpeedUpData.MotorType;
        //BikerType predictionAIBikerType = GameManager.Instance.DataManager.MotorSpeedUpData.BikerType;
        //motorBikerSpawner.SpawnMotorBiker(predictionAIMotorGameplay.transform, predictionAIMotorType, predictionAIBikerType);


        RegisterForCameraTarget();

        // register for motor and ai motor
        MotorController motorController = motorGameplay.GetComponent<MotorController>();
        MotorController aiMotorController = aiMotorGameplay.GetComponent<MotorController>();
        RegisterForMotorGameplay(motorController);
        RegisterForMotorGameplay(aiMotorController);
        
        
        // create a physics scene
        predictionSceneManager.Initialize(map, predictionMap, aiMotorGameplay);


        RegisterForMapGoalGate();


    }

    private void FixedUpdate()
    {
      //  predictionSceneManager.TryTransferValues();


        MotorController motorController = motorGameplay.GetComponent<MotorController>();
        MotorController aiMotorController = aiMotorGameplay.GetComponent<MotorController>();

        motorController.CustomFixedUpdate();
        aiMotorController.CustomFixedUpdate();
    }

    private GameObject SpawnMap()
    {
        // note that GameManager need to be initialized first before getting the current level
        int currentLevel = GameManager.Instance.DataManager.MotorSpeedUpData.Level;
        GameObject mapPrefab = DataReader.Instance.GetMapPrefab(currentLevel);

        if (mapPrefab == null)
        {
            Debug.LogError("Can't instantiate map prefab, Map prefab not found for level: " + currentLevel);
            return null;
        }

        return Instantiate(mapPrefab, transform);
    }    



    private void RegisterForCameraTarget()
    {
        if (aiMotorGameplay != null)
        {
            cameraTargetController.RegisterVehicle(aiMotorGameplay.transform);
        }
        //if (motorGameplay != null)
        //{
        //    cameraTargetController.RegisterVehicle(motorGameplay.transform);
        //}
        else
        {
            Debug.LogError("aiMotorGameplay is not instantiated, cannot register vehicle.");
        }
    }    

    private void RegisterForMotorGameplay(MotorController targetMotorController)
    {
        
        if (targetMotorController != null)
        {
            targetMotorController.Initialize(map);
        }
        else
        {
            Debug.LogError("targetMotorGameplay prefab does not have a MotorController component.");
        }
    }    

    private void RegisterForMapGoalGate()
    {
        GoalGateCollide goalGateCollide = map.GetComponentInChildren<GoalGateCollide>();
        if (goalGateCollide != null)
        {
            MotorController mainMotorController = motorGameplay.GetComponent<MotorController>();
            MotorController aiMotorController = aiMotorGameplay.GetComponent<MotorController>();
            goalGateCollide.Initialize(mainMotorController, aiMotorController, uiRaceManager);
        }
        else
        {
            Debug.LogError("Map prefab does not have a GoalGateCollide component.");
        }
    }
}
