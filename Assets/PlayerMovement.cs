using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    float speed = 6f;
    float grav = 2f;

    Rigidbody rb;
    Vector3 mvmt;

    GameObject grounder;

    // Start is called before the first frame update
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        grounder = GetComponent<PlayerGrounder>();
    }

    // Update is called once per frame
    void Update()
    {
        mvmt = new Vector3(Input.GetAxis("Horizontal"), 0f, Input.GetAxis("Vertical"));


    }

    void FixedUpdate() {
        Vector3 targ = mvmt * speed;
        rb.velocity = new Vector3(targ.x, rb.velocity.y, targ.z);

        // gravi 'y'
        rb.AddForce(Physics.gravity * grav, ForceMode.Acceleration);
    }
}
