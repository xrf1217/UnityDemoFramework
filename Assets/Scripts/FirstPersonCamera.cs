using UnityEngine;

public class FirstPersonCamera : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float sprintMultiplier = 2f;

    [Header("Rotation")]
    public float mouseSensitivity = 2f;
    public float smoothTime = 0.05f;

    [Header("Zoom")]
    public float zoomSpeed = 5f;
    public float minFOV = 15f;
    public float maxFOV = 90f;
    public float defaultFOV = 60f;

    private Camera cam;
    private float rotationX;
    private float rotationY;
    private float currentRotationX;
    private float currentRotationY;
    private float rotationVelocityX;
    private float rotationVelocityY;

    void Start()
    {
        cam = GetComponent<Camera>();
        if (cam == null)
            cam = gameObject.AddComponent<Camera>();

        cam.fieldOfView = defaultFOV;

        Vector3 euler = transform.eulerAngles;
        rotationX = euler.x;
        rotationY = euler.y;
        currentRotationX = rotationX;
        currentRotationY = rotationY;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        HandleRotation();
        HandleMovement();
        HandleZoom();
        HandleCursorLock();
    }

    void HandleRotation()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        rotationY += mouseX;
        rotationX -= mouseY;
        rotationX = Mathf.Clamp(rotationX, -89f, 89f);

        currentRotationX = Mathf.SmoothDamp(currentRotationX, rotationX, ref rotationVelocityX, smoothTime);
        currentRotationY = Mathf.SmoothDamp(currentRotationY, rotationY, ref rotationVelocityY, smoothTime);

        transform.rotation = Quaternion.Euler(currentRotationX, currentRotationY, 0f);
    }

    void HandleMovement()
    {
        float speed = moveSpeed;
        if (Input.GetKey(KeyCode.LeftShift))
            speed *= sprintMultiplier;

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        float ud = 0f;
        if (Input.GetKey(KeyCode.E)) ud = 1f;
        if (Input.GetKey(KeyCode.Q)) ud = -1f;

        Vector3 move = transform.right * h + transform.forward * v + Vector3.up * ud;
        if (move.sqrMagnitude > 1f)
            move.Normalize();

        transform.position += move * speed * Time.deltaTime;
    }

    void HandleZoom()
    {
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.001f)
        {
            cam.fieldOfView -= scroll * zoomSpeed;
            cam.fieldOfView = Mathf.Clamp(cam.fieldOfView, minFOV, maxFOV);
        }
    }

    void HandleCursorLock()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}
