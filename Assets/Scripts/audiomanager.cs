using UnityEngine;

public class audiomanager : MonoBehaviour
{
    public static audiomanager instance;
    public AudioSource audPlayer;
    void Awake()
    {
        instance = this;
    }
}
