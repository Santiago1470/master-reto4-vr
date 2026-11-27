using UnityEngine;

namespace VirooForge
{
    public sealed class DesktopFirstPersonController : MonoBehaviour
    {
        public float moveSpeed = 3.5f;
        public float mouseSensitivity = 2f;
        public float eyeHeight = 1.65f;
        CharacterController controller;
        float pitch;
        Camera viewCamera;
        void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (!controller) controller = gameObject.AddComponent<CharacterController>();
            viewCamera = GetComponentInChildren<Camera>();
            if (!viewCamera) { var cameraObject = new GameObject("DesktopCamera"); cameraObject.transform.SetParent(transform, false); viewCamera = cameraObject.AddComponent<Camera>(); }
            viewCamera.transform.localPosition = new Vector3(0, eyeHeight, 0);
            Cursor.lockState = CursorLockMode.None;
        }
        void Update()
        {
            if (Input.GetMouseButton(1))
            {
                transform.Rotate(Vector3.up, Input.GetAxis("Mouse X") * mouseSensitivity, Space.World);
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * mouseSensitivity, -85f, 85f);
                viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            }
            var input = new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical"));
            input = Vector3.ClampMagnitude(input, 1f);
            controller.SimpleMove(transform.TransformDirection(input) * moveSpeed);
        }
    }
}
