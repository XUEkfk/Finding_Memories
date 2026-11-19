using UnityEngine;

public enum CubeKey
{
    A,
    G,
    V
}

public class CubeName:MonoBehaviour
{
    public string name;
    public CubeKey key;
    
    public GameObject prefab;
}
