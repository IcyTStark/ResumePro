using UnityEngine;

public class UnityTimeProvider : IGameTimeProvider
{
    public float DeltaTime => Time.deltaTime;
}