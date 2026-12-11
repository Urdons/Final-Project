using UnityEngine;

public class PlayerMover : MonoBehaviour
{
    public CharacterController characterController;
    MovingPlatform currentPlatform;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        print("hello");
        if (hit.collider.TryGetComponent(out MovingPlatform p)) {
            currentPlatform = p;
            print("konnichiwhatsup");
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (currentPlatform != null) {
            characterController.Move(currentPlatform.Velocity * Time.deltaTime);
            print("hi");
        }

        if (!characterController.isGrounded) currentPlatform = null;
    }
}
