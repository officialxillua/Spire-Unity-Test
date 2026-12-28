using UnityEngine;

namespace SpireTest
{
    // turns or floats, for things that are never quite still
    public class Drift : MonoBehaviour { public Vector3 spin; public float bob, speed = 1, off; Vector3 at; bool set; void OnEnable() { if (!set) { at = transform.localPosition; set = true; } } void Update() { transform.Rotate(spin * Time.deltaTime, Space.Self); if (bob > 0) transform.localPosition = at + Vector3.up * Mathf.Sin(Time.time * speed + off) * bob; } }
}
