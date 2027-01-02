using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class BaseEnemy : MonoBehaviour
{
    public float hp = 20;
    public Material[] flashMaterial;

    MeshRenderer meshy;
    Material[] ogMat;

    float jumpHeightThreshold = 2f;
    float jumpForce = 30f;
    private Rigidbody rb;

    private NavMeshAgent agent;
    public float chaseRange = 15f;
    Transform targ;

    // Start is called before the first frame update
    void Start()
    {
        meshy = GetComponent<MeshRenderer>();
        ogMat = meshy.materials;
        agent = GetComponent<NavMeshAgent>();
        targ = GameObject.FindGameObjectWithTag("Player").transform;
        rb = GetComponent<Rigidbody>();
    }

    // Update is called once per frame
    void Update()
    {
        float distanceToPlayer = Vector3.Distance(transform.position, targ.position);

        if (distanceToPlayer <= chaseRange)
        {
            agent.SetDestination(targ.position);
        }
        else
        {
            agent.ResetPath();
        }

        if (targ.position.y > transform.position.y + jumpHeightThreshold)
        {
            if (Mathf.Abs(rb.linearVelocity.y) < 0.3f)
            {
                rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            }
        }
    }

    public void GetHit() {
        hp -= 1;
        StartCoroutine(Flash());
        if (hp <= 0) {
            Destroy(gameObject);
        }
    }

    IEnumerator Flash()
    {
        meshy.materials = flashMaterial;
        yield return new WaitForSeconds(0.08f);
        meshy.materials = ogMat;
    }
}
