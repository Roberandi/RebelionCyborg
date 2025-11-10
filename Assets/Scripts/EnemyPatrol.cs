using UnityEngine;

public class EnemyController : MonoBehaviour
{
    // ==========================================================
    // 1. VARIABLES PÚBLICAS (Ajustar en el Inspector)
    // ==========================================================

    [Header("Objetivo y Detección")]
    [Tooltip("Arrastra aquí el Transform del Jugador.")]
    public Transform player;
    [Tooltip("Radio dentro del cual el enemigo comenzará a perseguir al jugador.")]
    public float detectionRadius = 5.0f;

    [Header("Movimiento")]
    public float moveSpeedMagnitude = 2.0f;

    [Header("Combate y Rebote")]
    public int attackDamage = 1;
    public float bounceForce = 8f;

    [Header("Detección de Suelo y Borde")]
    [Tooltip("Punto de inicio para el Raycast de chequeo de borde/suelo.")]
    public Transform controladorAbajo;
    [Tooltip("Distancia a la que el Raycast chequea por suelo.")]
    public float groundCheckDistance = 0.2f;
    [Tooltip("Capas que representan el suelo/plataforma.")]
    public LayerMask layerMaskAbajo;

    [Header("Configuración de Pared (No usada en Persecución)")]
    public Transform controladorEnfrente;
    public float wallCheckDistance = 0.1f;
    public LayerMask layerMaskEnfrente;

    // ==========================================================
    // 2. VARIABLES PRIVADAS
    // ==========================================================

    private Rigidbody2D rb;
    private Animator anim;
    private bool facingRight = true;

    // 🚨 CORRECCIÓN: Se almacena la velocidad horizontal para usarla en FixedUpdate.
    private float movementX = 0f;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();

        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null) player = playerObject.transform;
        }

        if (rb != null)
        {
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }
        if (rb == null) Debug.LogError("Rigidbody2D no encontrado.");
    }

    // 🔄 UPDATE: Detección, Giro, y Lógica de Animación.
    void Update()
    {
        HandleChaseLogic();

        // Controlar la animación aquí (es más responsivo que FixedUpdate)
        if (anim != null)
        {
            // Usa movementX para la animación, aunque el movimiento se aplique en FixedUpdate
            anim.SetFloat("Speed", Mathf.Abs(movementX));
        }
    }

    // ⚙️ FIXEDUPDATE: Aplicación de la Velocidad al Rigidbody2D
    void FixedUpdate()
    {
        // 🚨 CORRECCIÓN CLAVE: Aplica el movimiento horizontal calculado en Update.
        if (rb != null)
        {
            rb.linearVelocity = new Vector2(movementX, rb.linearVelocity.y);
        }
    }

    // ==========================================================
    // 3. DETECCIÓN DE SUELO
    // ==========================================================

    private bool CheckIfGroundedAhead()
    {
        if (controladorAbajo == null) return true;

        RaycastHit2D hitGround = Physics2D.Raycast(
            controladorAbajo.position,
            -transform.up,
            groundCheckDistance,
            layerMaskAbajo
        );

        Debug.DrawRay(controladorAbajo.position, -transform.up * groundCheckDistance, hitGround.collider != null ? Color.green : Color.red);

        return hitGround.collider != null;
    }

    // ==========================================================
    // 4. LÓGICA DE PERSECUCIÓN Y MOVIMIENTO (Calcula, pero NO aplica la velocidad)
    // ==========================================================

    private void HandleChaseLogic()
    {
        if (player == null)
        {
            movementX = 0f; // Detiene el cálculo de movimiento si no hay jugador
            return;
        }

        bool estaEnElSuelo = CheckIfGroundedAhead();

        float distanceToPlayer = Vector2.Distance(transform.position, player.position);

        // 🚨 REINICIA el cálculo de movimiento en cada frame
        movementX = 0f;

        // Solo persigue si está en el suelo Y cerca del jugador
        if (estaEnElSuelo && distanceToPlayer < detectionRadius)
        {
            // 1. Calcular dirección hacia el jugador
            Vector2 directionToPlayer = (player.position - transform.position);
            float directionX = Mathf.Sign(directionToPlayer.x);

            // 2. Calcular y ALMACENAR la velocidad de movimiento
            movementX = directionX * moveSpeedMagnitude;

            // 3. Girar el enemigo (Sprite/Transform)
            if (directionX > 0 && !facingRight)
            {
                Flip();
            }
            else if (directionX < 0 && facingRight)
            {
                Flip();
            }
        }
        // Si no se cumple la condición, movementX permanece en 0f, deteniendo el movimiento en FixedUpdate.
    }

    // *****************************************************************
    // FUNCIÓN FLIP
    // *****************************************************************
    void Flip()
    {
        transform.eulerAngles += new Vector3(0, 180, 0);
        facingRight = !facingRight;
    }

    // =======================================================================
    // 5. LÓGICA DE COLISIÓN Y MUERTE
    // =======================================================================

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Lógica de Stomp (saltar sobre la cabeza)
        if (other.CompareTag("Player"))
        {
            Rigidbody2D playerRB = other.GetComponent<Rigidbody2D>();

            if (playerRB != null && playerRB.linearVelocity.y < 0)
            {
                playerRB.linearVelocity = new Vector2(playerRB.linearVelocity.x, 0f);
                playerRB.AddForce(Vector3.up * bounceForce, ForceMode2D.Impulse);
                Die();
            }
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        // Daño al jugador por contacto
        if (collision.gameObject.CompareTag("Player"))
        {
            ControladorJugador playerScript = collision.gameObject.GetComponent<ControladorJugador>();
            if (playerScript != null)
            {
                playerScript.Die();
            }
        }
    }

    void Die()
    {
        if (rb != null) rb.linearVelocity = Vector2.zero;

        Collider2D mainCollider = GetComponent<Collider2D>();
        if (mainCollider != null) mainCollider.enabled = false;

        Destroy(gameObject, 0.5f);
    }

    // =======================================================================
    // 6. DEBUG VISUAL (OnDrawGizmos)
    // =======================================================================

    void OnDrawGizmos()
    {
        // Dibuja el radio de detección
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        // Dibuja el Raycast de suelo en el editor
        if (Application.isPlaying == false && controladorAbajo != null)
        {
            Gizmos.color = Color.gray;
            Gizmos.DrawLine(controladorAbajo.position, controladorAbajo.position + -transform.up * groundCheckDistance);
        }
    }
}