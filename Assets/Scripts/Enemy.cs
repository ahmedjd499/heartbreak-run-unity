using UnityEngine;

/// <summary>Anything tagged Enemy that a shuriken or a stomp can hit.</summary>
public abstract class Enemy : MonoBehaviour
{
    public abstract void TakeHit(int points);
}
