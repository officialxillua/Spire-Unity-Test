// The small line under the frame rate (Settings > Display > Show the frame rate): how the last ten seconds went, for comparing before and after (Otto, 30 December).
// Average: all pictures of the ten seconds. Worst: the one picture that took longest. The text is made twice a second only.
using UnityEngine;

namespace SpireTest
{
    public static class FrameLine
    {
        const int Most = 4096; const float Span = 10; static readonly float[] took = new float[Most]; static int first, count, seen = -1; static float sum, next; static string line = "";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Begin() { first = count = 0; seen = -1; sum = next = 0; line = ""; }
        /// asked while the screen texts are drawn, as often as one likes: each picture counts once
        public static string Says
        {
            get
            {
                if (seen == Time.frameCount) return line; bool gap = seen < Time.frameCount - 5; seen = Time.frameCount; float dt = Time.unscaledDeltaTime; if (dt <= 0) return line;
                if (gap) { first = count = 0; sum = next = 0; line = ""; return line; } // it was hidden for a while: begin anew
                if (count == Most) Drop(); took[(first + count++) % Most] = dt; sum += dt; while (count > 1 && sum > Span) Drop();
                if (Time.unscaledTime < next && next - Time.unscaledTime < 1) return line; next = Time.unscaledTime + .5f; float worst = 0, all = 0; for (int i = 0; i < count; i++) { float t = took[(first + i) % Most]; all += t; if (t > worst) worst = t; }
                sum = all; return line = Mathf.RoundToInt(count / all) + " average, " + Mathf.RoundToInt(1 / worst) + " worst (" + Mathf.RoundToInt(all) + " s)";
            }
        }
        static void Drop() { sum -= took[first]; first = (first + 1) % Most; count--; }
    }
}
