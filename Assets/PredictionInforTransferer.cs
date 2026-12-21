using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PredictionInforTransferer : MonoBehaviour
{
    // transfer data of HazardMotions to the predict ones
    public void InitializePredictHazards(Transform realHazardContainer, Transform predictHazardContainer)
    {
        for (int i = 0; i < realHazardContainer.childCount; i++)
        {
            HazardMotion realHazardMotion = realHazardContainer.GetChild(i).GetComponent<HazardMotion>();
            HazardMotion predictHazardMotion = predictHazardContainer.GetChild(i).GetComponent<HazardMotion>();

            if (realHazardMotion != null && predictHazardMotion != null)
            {
                predictHazardMotion.SetFields(realHazardMotion.GetFields());
                continue;
            }

            if (realHazardContainer.GetChild(i).childCount > 0 &&
                predictHazardContainer.GetChild(i).childCount > 0)
            {
                InitializePredictHazards(realHazardContainer.GetChild(i), predictHazardContainer.GetChild(i));
            }

            //for (int j = 0; j < realHazardContainer.GetChild(i).childCount; j++)
            //{
            //    realHazardMotion = realHazardContainer.GetChild(i).GetChild(j).GetComponent<HazardMotion>();
            //    predictHazardMotion = predictHazardContainer.GetChild(i).GetChild(j).GetComponent<HazardMotion>();

            //    if (realHazardMotion == null || predictHazardMotion == null)
            //    {
            //        Debug.Log($"Couldn't find hazardMotion", predictHazardContainer.GetChild(i).GetChild(j));
            //        continue;
            //    }

            //    predictHazardMotion.SetFields(realHazardMotion.GetFields());
            //}
        }
    }    
}
