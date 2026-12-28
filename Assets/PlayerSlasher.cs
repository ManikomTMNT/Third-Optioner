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

    void Update() {

        if (slashy) {
            BoxCollider box = GetComponent<BoxCollider>();

            Vector3 worldCenter = transform.TransformPoint(box.center);
            Vector3 worldHalfExtents = Vector3.Scale(box.size, transform.lossyScale) * 0.5f;
            Collider[] objs = Physics.OverlapBox(worldCenter, worldHalfExtents, transform.rotation);

            foreach (Collider obj in objs) {
                if (obj.CompareTag("Enem")) {
                    obj.GetComponent<BaseEnemy>().GetHit();
                }
            }
        }
    }

    public void Slash() {
        slashy = true;
        showbj.enabled = true;
        AnimationPlayableUtilities.PlayClip(GetComponent<Animator>(), clipper, out graph);
        StartCoroutine(slsh());
    }

    IEnumerator slsh() {
        yield return new WaitForSeconds((9f/60f/2f)); // 120fps?
        slashy = false;
        showbj.enabled = false;
    }
}
