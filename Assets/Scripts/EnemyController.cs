using UnityEngine;

public class EnemyZombie : MonoBehaviour
{
    // ==========================================================
    // 1. VARIABLES PÚBLICAS (Configurar en el Inspector)
    // ==========================================================

    [Header("Objetivo y Detección")]
    [Tooltip("Arrastra aquí el Transform del Jugador.")]
    public Transform player;
    public float detectionRadius = 5.0f;

    [Header("Movimiento")]
    public float moveSpeedMagnitude = 2.0f;

    [Header("Ataque por Raycast")]
    [Tooltip("Objeto vacío para el origen del Raycast (ej: la mano del zombie).")]
    public Transform attackOrigin; // Punto de origen del Raycast
    [Tooltip("Distancia a la que el zombie se detiene para atacar.")]
    public float attackDistance = 1.0f;
    [Tooltip("Tiempo de espera entre ataques.")]
    public float attackCooldown = 2.0f;
    [Tooltip("Capas que el Raycast de ataque debe detectar (¡ASIGNA SOLO LA CAPA DEL PLAYER AQUÍ!).")]
    public LayerMask playerLayer; // ⬅️ CLAVE PARA LA CORRECCIÓN DE DAÑO

    [Header("Detección de Suelo")]
    public Transform controladorAbajo;
    public float groundCheckDistance = 0.2f;
    public LayerMask layerMaskAbajo; // Capa del suelo

    [Header("Combate")]
    public float bounceForce = 6f;

    // ==========================================================
    // 2. VARIABLES PRIVADAS
    // ==========================================================

    private Rigidbody2D rb;
    private Animator anim;
    private bool facingRight = true;
    private float movementX = 0f;
    private float timeUntilNextAttack;

    // ==========================================================
    // 3. START, UPDATE, FIXEDUPDATE
    // ==========================================================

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
    }

    void Update()
    {
        HandleChaseLogic();

        if (anim != null)
        {
            anim.SetFloat("Speed", Mathf.Abs(movementX));
        }
    }

    void FixedUpdate()
    {
        if (rb != null)
        {
            rb.linearVelocity = new Vector2(movementX, rb.linearVelocity.y);
        }
    }

    // ==========================================================
    // 4. LÓGICA DE MOVIMIENTO Y ATAQUE
    // ==========================================================

    private bool CheckIfGroundedAhead()
    {
        if (controladorAbajo == null) return true;
        RaycastHit2D hitGround = Physics2D.Raycast(
            controladorAbajo.position, -transform.up, groundCheckDistance, layerMaskAbajo);
        return hitGround.collider != null;
    }

    private void HandleChaseLogic()
    {
        if (player == null || rb == null)
        {
            movementX = 0f;
            return;
        }

        bool estaEnElSuelo = CheckIfGroundedAhead();
        float distanceToPlayer = Vector2.Distance(transform.position, player.position);

        movementX = 0f;

        if (estaEnElSuelo)
        {
            // Lógica de Ataque: Se detiene si está en rango
            if (distanceToPlayer <= attackDistance)
            {
                FlipTowardsPlayer();
                movementX = 0f;
                TryAttack();
            }
            // Lógica de Persecución: Moverse
            else if (distanceToPlayer < detectionRadius)
            {
                float directionX = Mathf.Sign(player.position.x - transform.position.x);
                movementX = directionX * moveSpeedMagnitude;

                FlipTowardsPlayer();
            }
        }
    }

    private void TryAttack()
    {
        if (anim == null) return;

        if (Time.time >= timeUntilNextAttack)
        {
            // Solo activa el trigger de la animación
            anim.SetTrigger("Hit");
            timeUntilNextAttack = Time.time + attackCooldown;
        }
    }

    private void FlipTowardsPlayer()
    {
        if (player == null) return;
        float directionX = Mathf.Sign(player.position.x - transform.position.x);

        if (directionX > 0 && !facingRight) Flip();
        else if (directionX < 0 && facingRight) Flip();
    }

    void Flip()
    {
        transform.eulerAngles += new Vector3(0, 180, 0);
        facingRight = !facingRight;
    }

    // =======================================================================
    // 5. FUNCIÓN LLAMADA POR EL ANIMATION EVENT (Aplica el daño)
    // =======================================================================

    /// <summary>
    /// Esta función es llamada por el Evento de Animación. Contiene el Raycast de daño.
    /// </summary>
    public void ApplyDamageToPlayer()
    {
        if (attackOrigin == null)
        {
            Debug.LogError("El AttackOrigin no está asignado. ¡Asigna el objeto vacío!");
            return;
        }
        if (player == null) return;

        // Origen del Raycast: Posición del objeto vacío
        Vector2 rayOrigin = attackOrigin.position;
        Vector2 rayDir = transform.right;

        // 🚨 USO DE LayerMask: Ahora solo busca objetos en la capa del jugador
        RaycastHit2D hit = Physics2D.Raycast(rayOrigin, rayDir, attackDistance + 0.1f, playerLayer);

        if (hit.collider != null && hit.collider.CompareTag("Player"))
        {
            ControladorJugador playerScript = hit.collider.GetComponent<ControladorJugador>();
            if (playerScript != null)
            {
                // ¡El Raycast confirma el golpe!
                Debug.Log("ZOMBIE MATA AL JUGADOR (Evento Raycast Confirmado)");
                playerScript.Die();
            }
        }

        Debug.DrawRay(rayOrigin, rayDir * (attackDistance + 0.1f), Color.red, 0.5f);
    }

    // =======================================================================
    // 6. LÓGICA DE COLISIÓN Y MUERTE DEL ZOMBIE
    // =======================================================================

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Lógica de Stomp (detecta la cabeza del zombie)
        if (other.CompareTag("Player"))
        {
            Rigidbody2D playerRB = other.GetComponent<Rigidbody2D>();

            // Si el jugador está cayendo (stomp)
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
        // 🚨 Lógica de Daño por Contacto Lateral DESACTIVADA (Para que solo mate el Raycast)
        // El Raycast debe manejar el daño si el zombie está en la distancia correcta.
        // Si necesitas daño por contacto, vuelve a poner aquí playerScript.Die().
    }

    public void Die()
    {
        if (anim != null) anim.SetBool("isDead", true);
        if (rb != null) rb.linearVelocity = Vector2.zero;

        Collider2D mainCollider = GetComponent<Collider2D>();
        if (mainCollider != null) mainCollider.enabled = false;

        Destroy(gameObject, 1.0f);
    }

    // =======================================================================
    // 7. DEBUG VISUAL
    // =======================================================================

    void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, attackDistance);

        if (attackOrigin != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(attackOrigin.position, attackOrigin.position + transform.right * (attackDistance + 0.1f));
        }
    }
}