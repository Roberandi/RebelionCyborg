using UnityEngine;

public class EnemyAdvanced : MonoBehaviour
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

    [Header("Ataque y Cooldown")]
    [Tooltip("Objeto vacío para el origen del Raycast (ej: la mano del enemigo).")]
    public Transform attackOrigin;
    public float attackDistance = 1.0f;
    public float attackCooldown = 2.0f;
    [Tooltip("Capas que el Raycast de ataque debe detectar (¡ASIGNA SOLO LA CAPA DEL PLAYER AQUÍ!).")]
    public LayerMask playerLayer;

    [Header("Detección de Suelo")]
    public Transform controladorAbajo;
    public float groundCheckDistance = 0.2f;
    public LayerMask layerMaskAbajo;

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
                TryAttack(); // Intenta ejecutar la animación de ataque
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
            // Activa el Trigger de ataque para la animación (ej: Attack_1 o Attack)
            anim.SetTrigger("AttackTrigger");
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
    // 5. FUNCIÓN LLAMADA POR EL ANIMATION EVENT (Aplica el daño por Raycast)
    // =======================================================================

    /// <summary>
    /// LLAMADA POR EL EVENTO DE ANIMACIÓN: Ejecuta el Raycast de daño.
    /// Esta función DEBE ser configurada en el fotograma de impacto del clip 'Attack_1' o 'Attack'.
    /// </summary>
    public void ApplyDamageToPlayer()
    {
        if (attackOrigin == null)
        {
            Debug.LogError("El AttackOrigin no está asignado. Asigna el objeto vacío.");
            return;
        }
        if (player == null) return;

        Vector2 rayOrigin = attackOrigin.position;
        Vector2 rayDir = transform.right;

        // Uso de LayerMask: Solo busca objetos en la capa del jugador
        RaycastHit2D hit = Physics2D.Raycast(rayOrigin, rayDir, attackDistance + 0.1f, playerLayer);

        if (hit.collider != null && hit.collider.CompareTag("Player"))
        {
            // Asume que el script del jugador es 'ControladorJugador.cs'
            ControladorJugador playerScript = hit.collider.GetComponent<ControladorJugador>();
            if (playerScript != null)
            {
                // ¡El Raycast confirma el golpe y mata al jugador!
                playerScript.Die();
            }
        }

        // Muestra el Raycast en el juego por 0.5 segundos para debug
        Debug.DrawRay(rayOrigin, rayDir * (attackDistance + 0.1f), Color.red, 0.5f);
    }

    // Función para recibir daño (si lo necesitas para la transición 'hurt')
    public void TakeDamage(int damage)
    {
        // Lógica de reducción de vida aquí...

        if (anim != null)
        {
            anim.SetTrigger("HurtTrigger"); // Asume un Trigger para la animación Hurt
        }
    }

    // =======================================================================
    // 6. LÓGICA DE COLISIÓN Y MUERTE DEL ENEMIGO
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
        // La lógica de daño por contacto está intencionalmente vacía para que solo el Raycast ataque.
        // Si el jugador necesita morir al tocar al enemigo, puedes descomentar y usar:
        /*
        if (collision.gameObject.CompareTag("Player"))
        {
            ControladorJugador playerScript = collision.gameObject.GetComponent<ControladorJugador>();
            if (playerScript != null)
            {
                playerScript.Die();
            }
        }
        */
    }

    public void Die()
    {
        // Usa el parámetro Bool "IsDead" o "Shutdown" según tu Animator
        if (anim != null) anim.SetBool("IsDead", true);

        if (rb != null) rb.linearVelocity = Vector2.zero;

        Collider2D mainCollider = GetComponent<Collider2D>();
        if (mainCollider != null) mainCollider.enabled = false;

        Destroy(gameObject, 1.0f); // Destruye después de 1 segundo
    }

    // =======================================================================
    // 7. DEBUG VISUAL
    // =======================================================================

    void OnDrawGizmos()
    {
        // Dibujar rangos de detección y ataque
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, attackDistance);

        // Dibujar el Raycast de ataque en el Editor
        if (attackOrigin != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(attackOrigin.position, attackOrigin.position + transform.right * (attackDistance + 0.1f));
        }
    }
}