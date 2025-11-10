using UnityEngine;
using UnityEngine.SceneManagement;

public class ControladorJugador : MonoBehaviour
{
    // =======================================================================
    // ⬇️ VARIABLES PÚBLICAS (Configurar en el Inspector de Unity)
    // =======================================================================

    [Header("Detección de Suelo")]
    public Transform groundCheck;
    public LayerMask groundLayer;
    public float groundDistance = 0.2f;

    [Header("Parámetros de Movimiento")]
    public float velocidadMovimiento = 5f;
    public float fuerzaSalto = 7f;

    [Header("Ataque del Jugador ⚔️")]
    [Tooltip("Punto de inicio del Raycast (delante del jugador).")]
    public Transform attackPoint;
    public float attackRange = 1.0f;
    public LayerMask enemyLayer;
    [Tooltip("Etiqueta que deben tener los enemigos para ser golpeados.")]
    public string enemyTag = "Enemy";

    [Header("Configuración de Muerte")]
    [Tooltip("Etiqueta que deben tener los enemigos o peligros para reiniciar el nivel.")]
    public string dangerTag = "Enemy";

    // =======================================================================
    // ⬇️ VARIABLES PRIVADAS
    // =======================================================================

    private Animator _animador;
    private Rigidbody2D _rb;

    private const string PARAM_IS_RUNNING = "IsRunning";
    private const string PARAM_IS_JUMPING = "IsJumping";

    // =======================================================================
    // ⚙️ START Y UPDATE
    // =======================================================================

    void Start()
    {
        _animador = GetComponent<Animator>();
        _rb = GetComponent<Rigidbody2D>();

        if (_animador == null) Debug.LogError("Animator no encontrado.");
        if (_rb == null) Debug.LogError("Rigidbody2D no encontrado.");
        if (groundCheck == null) Debug.LogError("¡ASIGNA el objeto GroundCheck!");
        if (attackPoint == null) Debug.LogWarning("¡ASIGNA el objeto AttackPoint para el ataque!");
    }

    void Update()
    {
        HandleMovementInput(); // Permite movimiento horizontal incluso en el aire
        HandleJumpInput();
        UpdateAnimations();
    }

    // =======================================================================
    // 🏃‍♂️ LÓGICA DE MOVIMIENTO
    // =======================================================================

    private void HandleMovementInput()
    {
        float inputX = Input.GetAxisRaw("Horizontal");

        // Aplica la velocidad horizontal, manteniendo la velocidad vertical (salto/caída).
        _rb.linearVelocity = new Vector2(inputX * velocidadMovimiento, _rb.linearVelocity.y);

        // Lógica de Giro (Flip)
        if (inputX > 0)
        {
            transform.localScale = new Vector3(1, 1, 1);
        }
        else if (inputX < 0)
        {
            transform.localScale = new Vector3(-1, 1, 1);
        }
    }

    private void HandleJumpInput()
    {
        bool estaEnElSuelo = CheckIfGrounded();

        if (Input.GetButtonDown("Jump") && estaEnElSuelo)
        {
            _rb.AddForce(Vector2.up * fuerzaSalto, ForceMode2D.Impulse);
        }

        // Opcional: Lógica de Ataque (si quieres activar el ataque con un botón, no con una animación)
        // if (Input.GetButtonDown("Fire1")) { _animador.SetTrigger("Attack"); } 
    }

    private void UpdateAnimations()
    {
        bool estaEnElSuelo = CheckIfGrounded();

        // Animación de Correr: Solo si hay input horizontal Y está en el suelo.
        bool estaCorriendo = Mathf.Abs(_rb.linearVelocity.x) > 0.1f;
        _animador.SetBool(PARAM_IS_RUNNING, estaCorriendo && estaEnElSuelo);

        // Animación de Salto: Se activa si no está en el suelo
        if (!estaEnElSuelo)
        {
            _animador.SetBool(PARAM_IS_JUMPING, true);
        }
        // Finaliza Salto: Al tocar el suelo
        else if (_animador.GetBool(PARAM_IS_JUMPING) && estaEnElSuelo)
        {
            _animador.SetBool(PARAM_IS_JUMPING, false);
        }
    }

    // =======================================================================
    // ⚔️ FUNCIÓN DE ATAQUE LLAMADA POR ANIMATION EVENT ⚔️
    // =======================================================================

    // ¡Esta función DEBE ser pública para que el Animator la encuentre!
    public void AttackHitCheck()
    {
        if (attackPoint == null) return;

        // La dirección del Raycast es hacia donde apunta la escala (transform.right)
        Vector2 rayOrigin = attackPoint.position;
        Vector2 rayDirection = transform.right;

        // Dispara el Raycast
        RaycastHit2D hit = Physics2D.Raycast(
            rayOrigin,
            rayDirection,
            attackRange,
            enemyLayer
        );

        // Visualización de debug (se verá en la escena por 0.5 segundos)
        Debug.DrawRay(rayOrigin, rayDirection * attackRange, Color.yellow, 0.5f);

        // Si golpeamos algo...
        if (hit.collider != null)
        {
            // Intenta obtener el script del enemigo y matarlo
            EnemyZombie enemyScript = hit.collider.GetComponent<EnemyZombie>();

            // Verifica que tiene el script y la etiqueta correcta
            if (enemyScript != null && hit.collider.CompareTag(enemyTag))
            {
                enemyScript.Die(); // Llama a la función de muerte del enemigo
            }
        }
    }


    // =======================================================================
    // 🔍 DETECCIÓN DE SUELO Y MUERTE
    // =======================================================================

    private bool CheckIfGrounded()
    {
        return Physics2D.OverlapCircle(groundCheck.position, groundDistance, groundLayer);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Reinicio de nivel al tocar un peligro (usado por el enemigo de persecución)
        if (other.CompareTag(dangerTag))
        {
            Die();
        }
    }

    public void Die()
    {
        Debug.Log("Jugador muerto. Reiniciando nivel...");
        string currentSceneName = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene(currentSceneName);
    }

    // Opcional: Para ver el rango de ataque y suelo en el editor
    private void OnDrawGizmos()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(groundCheck.position, groundDistance);
        }

        if (attackPoint != null)
        {
            Gizmos.color = Color.yellow;
            // Dibuja una línea de Raycast en la dirección actual
            Gizmos.DrawLine(attackPoint.position, attackPoint.position + transform.right * attackRange);
        }
    }
}