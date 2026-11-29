using UnityEngine;


[CreateAssetMenu(fileName = "NewArrowData", menuName = "Weapons/Arrow Data")]
public class ArrowData : ScriptableObject
{
    public ArrowProjectile arrowPrefab;

    public float damage;
    public float minArrowSpeed;
    public float maxArrowSpeed;
}
