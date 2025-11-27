using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RandomTimeStart : MonoBehaviour
{
    public new Animation animation;

    // Start is called before the first frame update
    void Start()
    {
        if (animation == null)
            animation = GetComponent<Animation>();
        float randomTime = Random.Range(0f, animation.clip.length);
        animation[animation.clip.name].time = randomTime;
        animation.Play();
    }

}
