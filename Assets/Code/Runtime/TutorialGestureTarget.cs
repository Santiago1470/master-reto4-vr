using UnityEngine;

namespace VirooForge
{
    public sealed class TutorialGestureTarget : MonoBehaviour
    {
        public ExperienceFlowManager manager;
        bool held;
        float holdHeight;
        Vector3 grabOffset;
        Camera sceneCamera;
        void OnMouseDown()
        {
            if (!manager || manager.currentState != ExperienceState.Tutorial || held) return;
            held = true;
            sceneCamera = Camera.main;
            if (sceneCamera)
            {
                holdHeight = transform.position.y;
                var plane = new Plane(Vector3.up, new Vector3(0, holdHeight, 0));
                var ray = sceneCamera.ScreenPointToRay(Input.mousePosition);
                if (plane.Raycast(ray, out var enter)) grabOffset = transform.position - ray.GetPoint(enter);
            }
            manager.NotifyTutorialSelected();
        }
        void Update()
        {
            if (!held || !manager || manager.currentState != ExperienceState.Tutorial) return;
            if (sceneCamera)
            {
                var plane = new Plane(Vector3.up, new Vector3(0, holdHeight, 0));
                var ray = sceneCamera.ScreenPointToRay(Input.mousePosition);
                if (plane.Raycast(ray, out var enter))
                {
                    var point = ray.GetPoint(enter) + grabOffset;
                    transform.position = new Vector3(point.x, holdHeight, point.z);
                }
            }
            if (Mathf.Abs(Input.mouseScrollDelta.y) > 0.01f)
            {
                transform.Rotate(Vector3.up, Input.mouseScrollDelta.y * 18f, Space.World);
                manager.NotifyTutorialRotated();
            }
            if (Input.GetMouseButtonUp(0))
            {
                held = false;
                manager.NotifyTutorialReleased();
            }
        }
    }
}
