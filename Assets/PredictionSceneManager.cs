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

    public void Initialize(GameObject map, GameObject aiMotorGameplay, GameObject predictAIMotorGameplay)
    {
        // create a new scene
        CreatePredictionScene();

        this.map = map;
        this.aiMotorGameplay = aiMotorGameplay;
        this.predictAIMotorGameplay = predictAIMotorGameplay;

        // move essential predict gameObjects to the prediction scene
        SceneManager.MoveGameObjectToScene(predictAIMotorGameplay, predictionScene);

        StartSimulation();
    }

    private void CreatePredictionScene()
    {
        predictionScene = SceneManager.CreateScene(
            "PredictionScene",
            new CreateSceneParameters(LocalPhysicsMode.Physics3D)
        );

        predictionPhysics = predictionScene.GetPhysicsScene();
    }

    public void StartSimulation()
    {
        // create a copy map and move it to the prediction scene
        GameObject mapCopy = Instantiate(map);
        SceneManager.MoveGameObjectToScene(mapCopy, predictionScene);

        // register this mapCopy to the predictAIMotorGameplay
        MotorController predictAIMotorController = predictAIMotorGameplay.GetComponent<MotorController>();
        if (predictAIMotorController != null)
        {
            predictAIMotorController.Initialize(mapCopy);
        }
        else
        {
            Debug.LogError("MotorController not found on predictAIMotorGameplay.");
        }

        //// after simulation, we can destroy the mapCopy
        //Destroy(mapCopy);
    }

    // testing simulation in the prediction scene
    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        predictionPhysics.Simulate(dt);
    }
}
