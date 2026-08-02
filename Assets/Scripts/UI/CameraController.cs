using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraController : MonoBehaviour
{
    [SerializeField] private float zoomSpeed = 0.01f;
    [SerializeField] private float minZoom = 20f;
    [SerializeField] private float maxZoom = 600f;
    [SerializeField] private float moveSpeed = 30f;
    [SerializeField] private float edgeSize = 20f;
    [SerializeField] private int outerBorderSize = 200;


    private Camera cam;
    private Country map;

    private void Awake()
    {
        cam = GetComponent<Camera>();
    }

    private void Update()
    {
        Zoom();
        KeyboardMovement();
        EdgeMovement();
        DragMovement();
    }

    float camConst = 6.5f;

    private void calculateMaxZoom()
    {
        float width = map.width + outerBorderSize * 2;
        float height = map.height + outerBorderSize * 2;

        float maxZoomHeight = height / 2f;
        float maxZoomWidth = width / (2f * cam.aspect);

        maxZoom = Mathf.Min(maxZoomHeight, maxZoomWidth) * camConst;
    }

    private void Zoom()
    {
        float scroll = Mouse.current.scroll.ReadValue().y;
        if (map != null) calculateMaxZoom();
        if (scroll != 0)
        {
            cam.orthographicSize -= scroll * zoomSpeed;
            cam.orthographicSize = Mathf.Clamp(cam.orthographicSize, minZoom, maxZoom);
            ClampCamera();
        }
    }

    private void Move(Vector2 direction)
    {
        transform.position += (Vector3)(direction * moveSpeed * Time.deltaTime);
        if (Math.Abs(direction.x) + Math.Abs(direction.y) != 0)
            ClampCamera();
    }

    private int viewRatio = 2;


    private void ClampCamera()
    {
        if (map == null) map = GameManager.gameLogic?.countryInfo;

        float width = ((map != null ? map.width : 1000) + outerBorderSize * 2) * viewRatio;
        float height = ((map != null ? map.height : 1000) + outerBorderSize * 2) * viewRatio;

        float extraSpaceV = 1.5f;
        float extraSpaceH = 1.75f;
        float mapHalfWidth = width * extraSpaceH / 2f;
        float mapHalfHeight = height * extraSpaceV / 2f;

        float camHalfWidth = cam.orthographicSize * cam.aspect;
        float camHalfHeight = cam.orthographicSize;
        float mapLeft = -mapHalfWidth;
        float mapRight = mapHalfWidth;
        float mapBottom = -mapHalfHeight;
        float mapTop = mapHalfHeight;
        Vector3 pos = transform.position;

        // Horizontal
        if (camHalfWidth * 2 >= mapHalfWidth * 2)
        {
            pos.x = 0;
        }
        else
        {
            float camLeft = pos.x - camHalfWidth;
            float camRight = pos.x + camHalfWidth;

            if (camLeft < mapLeft)
                pos.x += mapLeft - camLeft;

            if (camRight > mapRight)
                pos.x -= camRight - mapRight;
        }

        // Vertical
        if (camHalfHeight * 2 >= mapHalfHeight * 2)
        {
            pos.y = 0;
        }
        else
        {
            float camBottom = pos.y - camHalfHeight;
            float camTop = pos.y + camHalfHeight;

            if (camBottom < mapBottom)
                pos.y += mapBottom - camBottom;

            if (camTop > mapTop)
                pos.y -= camTop - mapTop;
        }
        transform.position = pos;
    }

    private void KeyboardMovement()
    {
        Vector2 dir = Vector2.zero;

        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
            dir.y += 1;

        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
            dir.y -= 1;

        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
            dir.x -= 1;

        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
            dir.x += 1;

        if (dir != Vector2.zero)
            Move(dir.normalized);
    }

    private void EdgeMovement()
    {
        Vector2 dir = Vector2.zero;

        Vector2 mouse = Mouse.current.position.ReadValue();
        if (mouse.x < 0 || mouse.x > Screen.width || mouse.y < 0 || mouse.y > Screen.height)
        {
            return;
        }
        if (mouse.x < edgeSize)
            dir.x -= 1;

        if (mouse.x > Screen.width - edgeSize)
            dir.x += 1;

        if (mouse.y < edgeSize)
            dir.y -= 1;

        if (mouse.y > Screen.height - edgeSize)
            dir.y += 1;

        if (dir != Vector2.zero)
            Move(dir.normalized);
    }

    private Vector3 lastMouseWorld;
    private bool dragging;
    private void DragMovement()
    {
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            dragging = true;

            Vector3 mouse = Mouse.current.position.ReadValue();
            mouse.z = -cam.transform.position.z;

            lastMouseWorld = cam.ScreenToWorldPoint(mouse);
        }

        if (Mouse.current.leftButton.wasReleasedThisFrame)
            dragging = false;

        if (!dragging)
            return;

        Vector3 mouseNow = Mouse.current.position.ReadValue();
        mouseNow.z = -cam.transform.position.z;

        Vector3 worldNow = cam.ScreenToWorldPoint(mouseNow);

        transform.position += lastMouseWorld - worldNow;

        ClampCamera();

        mouseNow = Mouse.current.position.ReadValue();
        mouseNow.z = -cam.transform.position.z;
        lastMouseWorld = cam.ScreenToWorldPoint(mouseNow);
    }
}