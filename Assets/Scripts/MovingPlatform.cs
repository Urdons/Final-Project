using System;
using UnityEngine;

public class MovingPlatform : MonoBehaviour
{
    public Rigidbody rigidbody;
    public Vector2 direction;
    public float distance;
    public float speed;

    public Vector3 Delta;
    public Vector3 Velocity;

    private Vector3 position;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        position = transform.position;
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        Vector3 offset = new Vector3(direction.x, 0, direction.y) * MathF.Sin(Time.realtimeSinceStartup * speed) * distance;

        Delta = offset;
        Velocity = Delta/Time.fixedDeltaTime;
        rigidbody.MovePosition(position + offset);
        //transform.position = position + offset;
    }
}
