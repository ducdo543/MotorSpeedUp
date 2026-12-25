using MotorSpeedUp.Data;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(1000)]
public class PredictionSceneManager : MonoBehaviour
{

    Scene predictionScene;
    PhysicsScene predictionPhysics;

    private GameObject map;
    private GameObject aiMotorGameplay;
    private GameObject predictAIMotorGameplay;
    private GameObject predictMap;
    private Rigidbody rbAIMotor;
    private Rigidbody rbPredictAIMotor;

    [SerializeField] private PredictionInforTransferer predictionInforTransferer;

    private RaceInitializer raceInitializer;
    // spawn time to recreate predictAIMotorGameplay
    private float spawnTime = 2f;
    private float recreateTime = 0f;

    public void Initialize(GameObject map, GameObject aiMotorGameplay, GameObject aiMotorGameplayPrefab, RaceInitializer raceInitializer)
    {
        // create a new scene
        CreatePredictionScene();

        this.map = map;
        this.aiMotorGameplay = aiMotorGameplay;

        this.raceInitializer = raceInitializer;

        // Create predictMap
        predictMap = Instantiate(map); // no need Initialize mapController to call its children initialize(), we need the current hazard (in current map) delay



        // Create predictAIMotor
        predictAIMotorGameplay = Instantiate(aiMotorGameplayPrefab); // making predictAIMotorGameplay a root so that we can move it to another scene later
        MotorType predictionAIMotorType = GameManager.Instance.DataManager.MotorSpeedUpData.MotorType;
        BikerType predictionAIBikerType = GameManager.Instance.DataManager.MotorSpeedUpData.BikerType;

        // move essential predict gameObjects to the prediction scene
        SceneManager.MoveGameObjectToScene(predictMap, predictionScene);
        SceneManager.MoveGameObjectToScene(predictAIMotorGameplay, predictionScene);

        // WARNING: only after moving predictAIMotorGameplay to the new scene can we spawn its children
        // cause moving object with too many children (or colliders) can cause fetching data asynchronously
        raceInitializer.MotorBikerSpawner.SpawnMotorBiker(predictAIMotorGameplay.transform, predictionAIMotorType, predictionAIBikerType);

        // register the predictMap to the predictAIMotorGameplay
        MotorController predictAIMotorController = predictAIMotorGameplay.GetComponent<MotorController>();
        raceInitializer.RegisterForMotorGameplay(predictAIMotorController);



        // Initialize fields for predict hazards
        Transform realHazardContainer = map.GetComponent<MapController>().HazardHolder;
        Transform predictHazardContainer = predictMap.GetComponent<MapController>().HazardHolder;

        predictionInforTransferer.InitializePredictHazards(realHazardContainer, predictHazardContainer);

    }

    private void CreatePredictionScene()
    {
        predictionScene = SceneManager.CreateScene(
            "PredictionScene",
            new CreateSceneParameters(LocalPhysicsMode.Physics3D)
        );

        predictionPhysics = predictionScene.GetPhysicsScene();
    }

    // discard
    //private void RecreatePredictAIMotor()
    //{
    //    Debug.Log($"Recreate PredictAIMotor");

    //    if (predictAIMotorGameplay != null)
    //    {
    //        Destroy(predictAIMotorGameplay);
    //    }

    //    predictAIMotorGameplay = Instantiate(aiMotorGameplay);
    //    //manually set active true for biker
    //    BikerInformation bikerInformation = predictAIMotorGameplay.GetComponentInChildren<BikerInformation>(true);
    //    if (bikerInformation == null )
    //    {
    //        Debug.LogWarning($"Couldn't find bikerInformation");
    //        return;
    //    }
    //    GameObject biker = bikerInformation.gameObject;
    //    biker.SetActive(true);

    //    // register the predictMap to the predictAIMotorGameplay
    //    MotorController predictAIMotorController = predictAIMotorGameplay.GetComponent<MotorController>();
    //    if (predictAIMotorController != null)
    //    {
    //        predictAIMotorController.Initialize(predictMap);
    //    }
    //    else
    //    {
    //        Debug.LogError("MotorController not found on predictAIMotorGameplay.");
    //    }

    //    //check whether rigidbody position is different from transform position
    //    Rigidbody predictRigidbody = predictAIMotorGameplay.GetComponent<Rigidbody>();
    //    Debug.Log($"transform position = {predictAIMotorGameplay.transform.position:R}| predictRigidbody position = {predictRigidbody.position:R}");

    //    // move essential predict gameObjects to the prediction scene
    //    SceneManager.MoveGameObjectToScene(predictAIMotorGameplay, predictionScene);
    //    SceneManager.MoveGameObjectToScene(predictMap, predictionScene);

    //    Debug.Log($"transform position = {predictAIMotorGameplay.transform.position:R}| predictRigidbody position = {predictRigidbody.position:R}");
    //}

    // testing simulation in the prediction scene
    private void FixedUpdate()
    {
        predictAIMotorGameplay.GetComponent<MotorController>().CustomFixedUpdate();

        float dt = Time.fixedDeltaTime;
        predictionPhysics.Simulate(dt);
    }

    public void TryTransferValues()
    {
        if (recreateTime >= spawnTime)
        {
            recreateTime = 0;

            Debug.LogWarning($"recreate");
            TransferTransformValues(aiMotorGameplay.transform, predictAIMotorGameplay.transform);
            TransferRigidbodyValues(rbAIMotor, rbPredictAIMotor);
        }

        recreateTime += Time.fixedDeltaTime;
    }    

    private void TransferRigidbodyValues(
    Rigidbody source,
    Rigidbody destination)
    {
        if (source == null || destination == null)
        {
            Debug.LogWarning($"don't have rigidbody");
        }
        destination.mass = source.mass;
        destination.drag = source.drag;
        destination.angularDrag = source.angularDrag;

        destination.useGravity = source.useGravity;
        destination.isKinematic = source.isKinematic;

        destination.constraints = source.constraints;
        destination.interpolation = source.interpolation;
        destination.collisionDetectionMode = source.collisionDetectionMode;

        destination.position = source.position;
        destination.rotation = source.rotation;

        if (!source.isKinematic)
        {
            destination.velocity = source.velocity;
            destination.angularVelocity = source.angularVelocity;
        }

        Debug.Log(
            $"Velocity:\n" +
            $"Source      = {source.velocity:R}\n" +
            $"Destination = {destination.velocity:R}\n" +
            $"Equal       = {source.velocity == destination.velocity}\n" +
            $"Difference  = {(destination.velocity - source.velocity):R}\n\n");
    }
    private void TransferTransformValues(
        Transform source,
        Transform destination)
    {
        destination.localScale = source.localScale;

        destination.SetPositionAndRotation(
            source.position,
            source.rotation
        );

        Debug.Log(
            $"Local Position:\n" +
            $"Source      = {source.transform.localPosition:R}\n" +
            $"Destination = {destination.transform.localPosition:R}\n" +
            $"Equal       = {source.transform.localPosition == destination.transform.localPosition}\n" +
            $"Difference  = {(destination.transform.localPosition - source.transform.localPosition):R}");
    }
}
