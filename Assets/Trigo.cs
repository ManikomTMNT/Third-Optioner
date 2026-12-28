using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class Trigo : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private string targetTag = "Player";
    [SerializeField] private bool triggerOnce = false;

    public UnityEvent onPlayerEnter;
    public UnityEvent onPlayerExit;

    private bool hasTriggered = false;

    // For 3D Colliders
    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered && triggerOnce) return;

        if (other.CompareTag(targetTag))
        {
            hasTriggered = true;
            onPlayerEnter?.Invoke();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(targetTag))
        {
            onPlayerExit?.Invoke();
        }
    }
}
