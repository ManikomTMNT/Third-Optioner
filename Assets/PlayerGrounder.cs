using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerGrounder : MonoBehaviour
{
    public bool groundt;
    // Start is called before the first frame update
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    void OnTriggerEnter() {
        groundt = true;
    }

    void OnTriggerExit() {
        groundt = false;
    }
}
