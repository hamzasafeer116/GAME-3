using Unity.AI.Navigation;
using UnityEngine;

/// <summary>
/// Safety net: if the NavMesh was not baked/saved with the scene, bake it
/// when Play starts so the enemy never begins "off the NavMesh".
/// Put on the same object as the NavMeshSurface (the Environment object).
/// </summary>
[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(NavMeshSurface))]
public class RuntimeNavMeshFallback : MonoBehaviour
{
    private void Awake()
    {
        NavMeshSurface surface = GetComponent<NavMeshSurface>();
        if (surface.navMeshData == null)
        {
            surface.BuildNavMesh();
            Debug.Log("NavMesh was not baked in the scene - baked at runtime.");
        }
    }
}
