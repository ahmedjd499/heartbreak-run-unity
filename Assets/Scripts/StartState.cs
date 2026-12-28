using UnityEngine;

/// <summary>Starts a cutscene actor in a given animator state.</summary>
[RequireComponent(typeof(Animator))]
public class StartState : MonoBehaviour
{
    public string state;
    void Start() { GetComponent<Animator>().Play(state); }
}
