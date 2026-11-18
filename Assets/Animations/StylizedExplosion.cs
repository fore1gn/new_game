using UnityEngine;
using UnityEngine.VFX;
using System.Collections;
using System.Collections.Generic;

public class StylizedExplosion : MonoBehaviour
{
    [SerializeField] private VisualEffect sparkParticles;

    private void Awake()
    {
        sparkParticles.Stop();
    }

    private void StartExplosion()
    {
        sparkParticles.Play();
    }
}
