using UnityEngine;

public class BreathingSimple2D : MonoBehaviour
{
    [Header("Config")]
    public float amplitude = 0.05f;   // intensidade da "respiração"
    public float speed = 1.5f;        // velocidade da respiração

    Vector3 baseScale;

    void Start()
    {
        baseScale = transform.localScale;
    }

    void Update()
    {
        float s = 1f + Mathf.Sin(Time.time * speed) * amplitude;
        transform.localScale = new Vector3(baseScale.x, baseScale.y * s, baseScale.z);
    }
}
