using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    float speed = 13f;
    float jmp = 24f;
    float grav = 5f;

    Rigidbody rb;
    Vector3 mvmt;

    PlayerGrounder grounder;

    GameObject thirdOptionsWorld;
    GameObject normalWorld;

    Animator anim;

    public bool isThirdOptions;

    [SerializeField] private Material normalSkybox;
    [SerializeField] private Material thirdOptionSkybox;

    // Start is called before the first frame update
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        grounder = transform.Find("Grounder").GetComponent<PlayerGrounder>();
        anim = GetComponent<Animator>();

        thirdOptionsWorld = GameObject.Find("/ThirdOptionsWorld");
        normalWorld = GameObject.Find("/NormalWorld");

        thirdOptionsWorld.SetActive(false);
        isThirdOptions = false;
    }

    // Update is called once per frame
    void Update()
    {
        Transform cam = Camera.main.transform;

        Vector3 cameraForward = cam.forward;
        Vector3 cameraRight = cam.right;

        cameraForward.y = 0;
        cameraRight.y = 0;

        cameraForward.Normalize();
        cameraRight.Normalize();

        mvmt = cameraForward * Input.GetAxis("Vertical") + cameraRight * Input.GetAxis("Horizontal");

        if (grounder.groundt && Input.GetButton("Jump")) {
            rb.velocity = new Vector3(rb.velocity.x, 0f, rb.velocity.z);
            rb.AddForce(Vector3.up * jmp, ForceMode.Impulse);
        }

        if (Input.GetButtonDown("ThirdOptionsTog")) {
            isThirdOptions = !isThirdOptions;

            if (isThirdOptions) {
                normalWorld.SetActive(false);
                thirdOptionsWorld.SetActive(true);
            } else {
                normalWorld.SetActive(true);
                thirdOptionsWorld.SetActive(false);
            }

            RenderSettings.skybox = isThirdOptions ? thirdOptionSkybox : normalSkybox;
        }
    }

    void FixedUpdate() {
        Vector3 targ = mvmt * speed;
        rb.velocity = new Vector3(targ.x, rb.velocity.y, targ.z);

        // gravi 'y'
        rb.AddForce(Physics.gravity * grav, ForceMode.Acceleration);

        // rotato

        if (mvmt != Vector3.zero) {
            anim.SetBool("walkg", true);
            Quaternion targetRotation = Quaternion.LookRotation(mvmt.normalized, Vector3.up);
            Quaternion nextRotation = Quaternion.RotateTowards(
                rb.rotation,
                targetRotation,
                12f
            );
            rb.MoveRotation(nextRotation);
        } else
        {
            anim.SetBool("walkg", false);
        }

    }
}
