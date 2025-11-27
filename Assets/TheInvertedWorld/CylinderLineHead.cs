using System.Collections;
using System.Collections.Generic;
using DLFC;
using UnityEngine;

public class CylinderLineHead : MonoBehaviour
{
    public Material colorLineMaterial;

    private static List<GameObject> allHeads = new List<GameObject>();

    public void ChangeMaterial(Material newMaterial)
    {
        var renderer = GetComponent<Renderer>();
        if (renderer)
        {
            renderer.sharedMaterial = newMaterial;
        }
    }

    public void DuplicateThis(bool rotate180 = true)
    {
        var duplicate = Instantiate(this.gameObject);
        duplicate.transform.position = this.transform.position;
        duplicate.transform.rotation = this.transform.rotation;
        duplicate.transform.localScale = this.transform.lossyScale;

        Destroy(duplicate.GetComponent<CylinderLineHead>());

        allHeads.Add(duplicate);

        if (rotate180)
        {
            // rotate by 180 degrees around local Y axis
            duplicate.transform.Rotate(Vector3.up, 180f, Space.Self);
        }   
    }

    public void Update()
    {
        var pos = transform.position;

        colorLineMaterial.SetVector("_RefPos", new Vector4(pos.x, pos.y, pos.z, 1f));
    }

    public void ClearHeads()
    {
        foreach (var head in allHeads)
        {
            Destroy(head);
        }
        allHeads.Clear();
    }
}
