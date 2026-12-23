using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PredictionSceneManager : MonoBehaviour
{

    Scene predictionScene;
    PhysicsScene predictionPhysics;

    private GameObject map;
    private GameObject aiMotorGameplay;
    private GameObject predictAIMotorGameplay;
    private GameObject predictMap;

    [SerializeField] private PredictionInforTransferer predictionInforTransferer;

    public void Initialize(GameObject map, GameObject predictMap, GameObject aiMotorGameplay)
    {
        // create a new scene
        CreatePredictionScene();

        this.map = map;
        this.aiMotorGameplay = aiMotorGameplay;
        this.predictMap = predictMap;

        // create predictAIMotor
        RecreatePredictAIMotor();

        //check whether rigidbody position is different from transform position
        Rigidbody predictRigidbody = predictAIMotorGameplay.GetComponent<Rigidbody>();
        Debug.Log($"transform position = {predictAIMotorGameplay.transform.position:R}| predictRigidbody position = {predictRigidbody.position:R}");

        // move essential predict gameObjects to the prediction scene
        SceneManager.MoveGameObjectToScene(predictAIMotorGameplay, predictionScene);
        SceneManager.MoveGameObjectToScene(predictMap, predictionScene);

        Debug.Log($"transform position = {predictAIMotorGameplay.transform.position:R}| predictRigidbody position = {predictRigidbody.position:R}");


        // initialize fields for predict hazards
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

    private void RecreatePredictAIMotor()
    {
        predictAIMotorGameplay = Instantiate(aiMotorGameplay);
        //manually set active true for all children
        foreach (Transform child in predictAIMotorGameplay.GetComponentsInChildren<Transform>(true))
        {
            if (child == transform) continue;

            child.gameObject.SetActive(true);
        }

        // register the predictMap to the predictAIMotorGameplay
        MotorController predictAIMotorController = predictAIMotorGameplay.GetComponent<MotorController>();
        if (predictAIMotorController != null)
        {
            predictAIMotorController.Initialize(predictMap);
        }
        else
        {
            Debug.LogError("MotorController not found on predictAIMotorGameplay.");
        }
    }

    // testing simulation in the prediction scene
    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        predictionPhysics.Simulate(dt);
    }
}
