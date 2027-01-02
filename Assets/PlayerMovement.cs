using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    float speed = 13f;
    float thirdOpSpeed = 16f;
    float jmp = 27f;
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

    private float coyoteTime = 0.3f;
    private float coyoteTimeCounter;

    private PlayerSlasher slasher;

    private GameObject postproc;
    private GameObject postproc2;

    bool canMove = true;

    public void CanMove()
    {
        canMove = true;
    }
    public void NCanMove()
    {
        canMove = false;
    }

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

        postproc = GameObject.FindGameObjectWithTag("MainPP");
        postproc.SetActive(false);

        postproc2 = GameObject.FindGameObjectWithTag("PP2");
        postproc2.SetActive(true);

        slasher = transform.Find("PlayerSlasher").GetComponent<PlayerSlasher>();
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

        mvmt = cameraForward * Input.GetAxisRaw("Vertical") + cameraRight * Input.GetAxisRaw("Horizontal");

        if (!canMove)
        {
            mvmt = Vector2.zero;
        }

        // coyote stuff
        if (grounder.groundt) {
            coyoteTimeCounter = coyoteTime;
        } else {
            coyoteTimeCounter -= Time.deltaTime;
        }

        if (coyoteTimeCounter > 0f && Input.GetButtonDown("Jump") && canMove) {
            float f = jmp;
            if (isThirdOptions) {
                f = jmp * 1.3f;
            }
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            rb.AddForce(Vector3.up * f, ForceMode.Impulse);

            coyoteTimeCounter = 0f;
        }

        if (Input.GetButtonDown("ThirdOptionsTog") && canMove) {
            isThirdOptions = !isThirdOptions;

            if (isThirdOptions) {
                normalWorld.SetActive(false);
                thirdOptionsWorld.SetActive(true);
                postproc.SetActive(true);
                postproc2.SetActive(false);
            } else {
                normalWorld.SetActive(true);
                thirdOptionsWorld.SetActive(false);
                postproc.SetActive(false);
                postproc2.SetActive(true);
            }

            RenderSettings.skybox = isThirdOptions ? thirdOptionSkybox : normalSkybox;
        }


        anim.SetBool("groud", grounder.groundt);
        
        float vy = rb.linearVelocity.y;

        if (Mathf.Approximately(vy, 0f)) { vy = 0.01f; };

        anim.SetFloat("vely", vy);

        if (Input.GetButtonDown("Atk") && canMove)
        {
            slasher.Slash();
        }
    }

    void FixedUpdate() {
        Vector3 targ;
        if (isThirdOptions) {
            targ = mvmt * thirdOpSpeed;
        } else {
            targ = mvmt * speed;
        }
        rb.linearVelocity = new Vector3(targ.x, rb.linearVelocity.y, targ.z);

        // gravi 'y'
        rb.AddForce(Physics.gravity * grav, ForceMode.Acceleration);

        // rotato

        if (mvmt.sqrMagnitude > 0.06f   ) {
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

    public void ZRestore(float z)
    {
        Vector3 v = transform.position;
        v.y = z;
        transform.position = v;
        rb.linearVelocity = new Vector3(0,0,0);
    }
}
