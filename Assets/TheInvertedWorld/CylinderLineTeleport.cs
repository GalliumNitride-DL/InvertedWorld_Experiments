using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using DLFC;
using UnityEngine;

public class CylinderLineTeleport : MonoBehaviour
{
    public bool changeMaterial = false;
    public Material newMaterial;
    public CylinderLineGenerator cylinderLineGenerator;
    public CylinderLineMapper cylinderLineMapper;
    public CylinderLineHead cylinderLineHead;

    private async void OnTriggerEnter(Collider other)
    {
        var line = other.GetComponent<Line>();
        if (line)
        {
            cylinderLineHead.DuplicateThis(false);

            if (changeMaterial)
            {
                cylinderLineHead.ChangeMaterial(newMaterial);
                cylinderLineGenerator.trailMaterial = newMaterial;
            }

            cylinderLineMapper.playerAngleDegreesOffset += 180f;

            line.Turn(false);

            await UniTask.Yield();
            await UniTask.Yield(PlayerLoopTiming.LastUpdate);

            cylinderLineHead.DuplicateThis(true);
        }
    }
}
