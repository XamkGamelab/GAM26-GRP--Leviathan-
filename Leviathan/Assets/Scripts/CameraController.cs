using UnityEngine;
using UnityEngine.EventSystems;

[DefaultExecutionOrder(-50)]
public class CameraController : MonoBehaviour
{
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private Camera worldCamera;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 12f;
    [SerializeField] private float dragSpeed = 0.025f;
    [SerializeField] private float rotationSpeed = 4f;
    [SerializeField] private Vector2 minBounds = new Vector2(-25f, -25f);
    [SerializeField] private Vector2 maxBounds = new Vector2(25f, 25f);

    [Header("Zoom")]
    [SerializeField, Range(20f, 80f)] private float pitch = 55f;
    [SerializeField] private float zoomSpeed = 5f;
    [SerializeField] private float minZoom = 8f;
    [SerializeField] private float maxZoom = 40f;
    [SerializeField] private float zoomSmoothness = 10f;

    private float targetZoom;
    private float currentZoom;
    private bool rotating;
    private bool dragging;

    private void Start()
    {
        if (cameraPivot == null || worldCamera == null)
        {
            Debug.LogError("Assign Camera Pivot and World Camera.", this);
            enabled = false;
            return;
        }

        cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        worldCamera.transform.localRotation = Quaternion.identity;
        currentZoom = targetZoom = Mathf.Clamp(
            -worldCamera.transform.localPosition.z, minZoom, maxZoom);
        worldCamera.transform.localPosition = Vector3.back * currentZoom;
    }

    private void Update()
    {
        bool overUI = EventSystem.current != null &&
                      EventSystem.current.IsPointerOverGameObject();

        if (Input.GetMouseButtonDown(1)) rotating = !overUI;
        if (Input.GetMouseButtonDown(2)) dragging = !overUI;
        if (!Input.GetMouseButton(1)) rotating = false;
        if (!Input.GetMouseButton(2)) dragging = false;

        float mouseX = Input.GetAxisRaw("Mouse X");
        float mouseY = Input.GetAxisRaw("Mouse Y");

        if (rotating)
            transform.Rotate(0f, mouseX * rotationSpeed, 0f, Space.World);

        Vector3 movement = Vector3.zero;
        if (Input.GetKey(KeyCode.W)) movement += transform.forward;
        if (Input.GetKey(KeyCode.S)) movement -= transform.forward;
        if (Input.GetKey(KeyCode.D)) movement += transform.right;
        if (Input.GetKey(KeyCode.A)) movement -= transform.right;

        transform.position += movement.normalized * moveSpeed * Time.unscaledDeltaTime;

        if (dragging)
        {
            transform.position -= (transform.right * mouseX +
                transform.forward * mouseY) * dragSpeed * currentZoom;
        }

        Vector3 position = transform.position;
        position.x = Mathf.Clamp(position.x, minBounds.x, maxBounds.x);
        position.z = Mathf.Clamp(position.z, minBounds.y, maxBounds.y);
        transform.position = position;

        if (!overUI)
        {
            targetZoom -= Input.mouseScrollDelta.y * zoomSpeed;
            targetZoom = Mathf.Clamp(targetZoom, minZoom, maxZoom);
        }

        currentZoom = Mathf.Lerp(currentZoom, targetZoom,
            1f - Mathf.Exp(-zoomSmoothness * Time.unscaledDeltaTime));
        worldCamera.transform.localPosition = Vector3.back * currentZoom;
    }
}
