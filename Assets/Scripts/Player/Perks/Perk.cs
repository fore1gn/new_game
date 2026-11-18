using UnityEngine;

public abstract class Perk : MonoBehaviour
{
    public abstract void HandleInput(Transform playerTransform);
    public virtual void ClearPerk() { }
}