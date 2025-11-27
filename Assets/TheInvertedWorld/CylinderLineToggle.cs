using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CylinderLineToggle : MonoBehaviour
{
    public CylinderLineGenerator cylinderLineGenerator;
    public CylinderLineHead cylinderLineHead;
    public bool engage = true;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (engage)
            {
                cylinderLineGenerator.Engage();
                cylinderLineHead.gameObject.SetActive(true);
            }
            else
            {
                cylinderLineGenerator.DisEngage();
                cylinderLineHead.gameObject.SetActive(false);
            }
        }
    }
}
