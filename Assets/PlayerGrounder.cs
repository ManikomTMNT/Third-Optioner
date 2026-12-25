using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerGrounder : MonoBehaviour
{
    [SerializeField] LayerMask groundMask = 0;
    public bool groundt;

    BoxCollider box;

    void Awake() {
        box = GetComponent<BoxCollider>();
        box.isTrigger = true;
    }

    private void FixedUpdate() {
        Vector3 worldCenter = transform.TransformPoint(box.center);
        Vector3 halfExtents = Vector3.Scale(box.size * 0.5f, transform.lossyScale);

        Collider[] hits = Physics.OverlapBox(
            worldCenter,
            halfExtents,
            transform.rotation,
            groundMask,
            QueryTriggerInteraction.Ignore
        );

        groundt = hits.Length > 0;
    }
}
