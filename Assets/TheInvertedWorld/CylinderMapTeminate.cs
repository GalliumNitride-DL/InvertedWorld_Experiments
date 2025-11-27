using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CylinderMapTeminate : MonoBehaviour
{
    // prepare for temination of cylinder
    [SerializeField] private CylinderLineMapper cylinderLineMapper;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            cylinderLineMapper.PrepareTermination();
        }
    }
}
