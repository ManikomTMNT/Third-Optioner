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
