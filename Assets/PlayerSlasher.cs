using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;

public class PlayerSlasher : MonoBehaviour
{
    public bool slashy = false;

    SpriteRenderer showbj;
    public AnimationClip clipper;

    PlayableGraph graph;

    // Start is called before the first frame update
    void Start()
    {
        showbj = GetComponent<SpriteRenderer>(); // will cahnge to real sprite later
        showbj.enabled = false;
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void Slash() {
        slashy = true;
        showbj.enabled = true;
        AnimationPlayableUtilities.PlayClip(GetComponent<Animator>(), clipper, out graph);
        StartCoroutine(slsh());
    }

    IEnumerator slsh() {
        yield return new WaitForSeconds((9f/60f/2f));
        slashy = false;
        showbj.enabled = false;
    }
}
