using UnityEngine;

[CreateAssetMenu]
public class gunStats : ScriptableObject
{
    public GameObject gunModel;
    public Sprite sprite;

    [Range(1, 10)] public int shootDamage;
    [Range(5, 1000)] public int shootDist;
    [Range(.1f, 2)] public int shootRate;

    public int ammoCur;
    [Range(5, 200)] public int ammoMax;
    [Range(.1f, 5)] public float reloadTime;
    public AudioClip reloadSound;

    public ParticleSystem hitEffect;
    public AudioClip[] shootSound;
    [Range(0, 1)] public float shootSoundVol;
}