// Puts a person into a scene: this on an empty object, with the name of a preset from Resources/SpirePeople/Presets. They stand there and breathe; send them somewhere with Goal.
using UnityEngine;

namespace SpireTest
{
    public class PersonNpc : MonoBehaviour
    {
        public string preset = ""; public float speed = 1.35f; public Figure Me; public Vector3? Goal;
        void Start() { Me = new Figure(People.Preset(preset)); Me.walk.Put(transform.position, transform.eulerAngles.y * Mathf.Deg2Rad); }
        void Update()
        {
            var d = Vector2.zero; if (Goal.HasValue) { var g = Goal.Value - Me.walk.p; d = new Vector2(g.x, g.z); if (d.magnitude < .25f) { Goal = null; d = Vector2.zero; } else d.Normalize(); }
            Me.walk.Drive(d, speed, Mathf.Min(Time.deltaTime, .05f)); transform.position = Me.walk.p;
        }
        void OnDestroy() { if (Me != null) Me.Destroy(); }
    }
}
