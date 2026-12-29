using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpireTest
{
    // does something a few pictures from now: what the graphics card still works with (ray tracing) must not be thrown away under its hands
    public class Later : MonoBehaviour
    {
        class Job { public int at; public Action what; }
        static readonly List<Job> jobs = new List<Job>(); static Later me;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Begin() { jobs.Clear(); me = null; }
        public static void Do(int pictures, Action what)
        {
            if (!Application.isPlaying) { what(); return; }
            if (!me) { var g = new GameObject("Later"); DontDestroyOnLoad(g); me = g.AddComponent<Later>(); }
            jobs.Add(new Job { at = Time.frameCount + pictures, what = what });
        }
        void Update() { Run(false); }
        void OnDestroy() { Run(true); }
        static void Run(bool all)
        {
            for (int i = 0; i < jobs.Count; i++) { var j = jobs[i]; if (!all && j.at > Time.frameCount) continue; jobs.RemoveAt(i--); try { j.what(); } catch (Exception e) { Debug.LogException(e); } }
        }
    }
}
