using UnityEngine;

// Attach to Player (CharacterController). Put the Camera as a child and assign it to cameraHolder.
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 3.5f;
    public float sprintSpeed = 6f;
    public float jumpHeight = 0.9f;
    public float gravity = -20f;

    [Header("Look")]
    public Transform cameraHolder;
    public float mouseSensitivity = 2f;

    [Header("Stamina")]
    public float maxStamina = 100f;
    public float drainPerSecond = 22f;
    public float regenPerSecond = 12f;
    public float exhaustRecoverAt = 25f;

    public float Stamina { get; private set; }
    public bool IsSprinting { get; private set; }

    CharacterController cc;
    float yaw, pitch, verticalVelocity;
    bool exhausted;

    void Start()
    {
        cc = GetComponent<CharacterController>();
        Stamina = maxStamina;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;
        Look();
        Move();
    }

    void Look()
    {
        yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * mouseSensitivity, -85f, 85f);
        transform.rotation = Quaternion.Euler(0, yaw, 0);
        cameraHolder.localRotation = Quaternion.Euler(pitch, 0, 0);
    }

    void Move()
    {
        Vector3 input = new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical")).normalized;
        bool moving = input.sqrMagnitude > 0.01f;

        bool wantsSprint = Input.GetKey(KeyCode.LeftShift) && moving && !exhausted;
        IsSprinting = wantsSprint;

        if (IsSprinting) Stamina -= drainPerSecond * Time.deltaTime;
        else Stamina += regenPerSecond * Time.deltaTime;
        Stamina = Mathf.Clamp(Stamina, 0, maxStamina);

        if (Stamina <= 0f) exhausted = true;
        if (exhausted && Stamina >= exhaustRecoverAt) exhausted = false;

        float speed = IsSprinting ? sprintSpeed : walkSpeed;
        Vector3 move = transform.TransformDirection(input) * speed;

        if (cc.isGrounded && verticalVelocity < 0) verticalVelocity = -2f;
        if (cc.isGrounded && Input.GetKeyDown(KeyCode.Space))
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        verticalVelocity += gravity * Time.deltaTime;

        move.y = verticalVelocity;
        cc.Move(move * Time.deltaTime);
    }
}
