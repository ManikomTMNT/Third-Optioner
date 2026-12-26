using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerSlasher : MonoBehaviour
{
    public bool slashy = false;

    MeshRenderer showbj;

    // Start is called before the first frame update
    void Start()
    {
        showbj = GetComponent<MeshRenderer>(); // will cahnge to real sprite later
        showbj.enabled = false;
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void Slash() {
        slashy = true;
        showbj.enabled = true;
        StartCoroutine(slsh());
    }

    IEnumerator slsh() {
        yield return new WaitForSeconds(0.1f);
        slashy = false;
        showbj.enabled = false;
    }
}
