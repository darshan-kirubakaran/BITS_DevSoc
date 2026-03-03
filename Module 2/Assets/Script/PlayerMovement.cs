using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] float acceleration = 50f;
    [SerializeField] float maxSpeed = 7f;
    [SerializeField] float linearDrag = 3f;

    [Header("Rotation")]
    [SerializeField] float rotationSpeed = 20f;

    Rigidbody2D rb;

    Vector2 moveInput;
    float targetRotation;



    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.linearDamping = 0f;
        rb.angularDamping = 0f;
    }

    void Update()
    {
        moveInput.x = Input.GetAxisRaw("Horizontal");
        moveInput.y = Input.GetAxisRaw("Vertical");
        moveInput = Vector2.ClampMagnitude(moveInput, 1f);

        var cam = Camera.main;
        if (cam != null)
        {
            Vector3 mouseWorld = cam.ScreenToWorldPoint(Input.mousePosition);
            Vector2 dir = (mouseWorld - transform.position);
            if (dir.sqrMagnitude > 0.001f)
            {
                targetRotation = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            }
        }
    }

    void FixedUpdate()
    {
        if (moveInput.sqrMagnitude > 0.001f)
        {
            Vector2 force = moveInput.normalized * acceleration;
            rb.AddForce(force);
        }
        else
        {
            rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, Vector2.zero, linearDrag * Time.fixedDeltaTime);
        }

        if (rb.linearVelocity.sqrMagnitude > maxSpeed * maxSpeed)
        {
            rb.linearVelocity = rb.linearVelocity.normalized * maxSpeed;
        }

        float newRotation = Mathf.LerpAngle(rb.rotation, targetRotation, rotationSpeed * Time.fixedDeltaTime);
        rb.MoveRotation(newRotation);
    }
}
