using UnityEngine;



[RequireComponent(typeof(CharacterController))]

public class FirstPersonController : MonoBehaviour

{

    [Header("References")]

    [SerializeField] private Transform cameraTransform;



    [Header("Movement")]

    [SerializeField] private float walkSpeed = 5f;

    [SerializeField] private float sprintSpeed = 8f;

    [SerializeField] private float jumpHeight = 1.2f;

    [SerializeField] private float gravity = -20f;



    [Header("Mouse Look")]

    [SerializeField] private float mouseSensitivity = 2f;

    [SerializeField] private float maxLookAngle = 85f;



    private CharacterController controller;

    private float verticalVelocity;

    private float cameraPitch;



    private void Awake()

    {

        controller = GetComponent<CharacterController>();

        if (cameraTransform == null && Camera.main != null)

            cameraTransform = Camera.main.transform;

    }



    private void Start()

    {

        Cursor.lockState = CursorLockMode.Locked;

        Cursor.visible = false;

    }



    private void Update()

    {

        HandleLook();

        HandleMovement();

    }



    private void HandleLook()

    {

        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;

        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;



        transform.Rotate(Vector3.up * mouseX); // yaw: whole player



        cameraPitch = Mathf.Clamp(cameraPitch - mouseY, -maxLookAngle, maxLookAngle);

        cameraTransform.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f); // pitch: camera only

    }



    private void HandleMovement()

    {

        float h = Input.GetAxisRaw("Horizontal");

        float v = Input.GetAxisRaw("Vertical");



        Vector3 move = transform.right * h + transform.forward * v;

        if (move.sqrMagnitude > 1f) move.Normalize();



        float speed = Input.GetKey(KeyCode.LeftShift) ? sprintSpeed : walkSpeed;



        if (controller.isGrounded && verticalVelocity < 0f)

            verticalVelocity = -2f; // keeps the controller stuck to the ground



        if (controller.isGrounded && Input.GetButtonDown("Jump"))

            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);



        verticalVelocity += gravity * Time.deltaTime;



        Vector3 velocity = move * speed + Vector3.up * verticalVelocity;

        controller.Move(velocity * Time.deltaTime);

    }

}