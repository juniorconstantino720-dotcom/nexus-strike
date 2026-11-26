using System;
using UnityEngine;

public static class NexusNoiseSystem
{
    public struct NoiseEvent
    {
        public Vector3 Position;
        public float Radius;
        public Transform Source;
        public string Kind;
        public float Time;
    }

    public static event Action<NoiseEvent> NoiseEmitted;

    public static void Emit(Vector3 position, float radius, Transform source, string kind)
    {
        NoiseEvent noise = new NoiseEvent
        {
            Position = position,
            Radius = Mathf.Max(0f, radius),
            Source = source,
            Kind = kind,
            Time = Time.time
        };
        NoiseEmitted?.Invoke(noise);
    }
}