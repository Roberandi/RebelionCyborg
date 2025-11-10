using UnityEngine;
using UnityEngine.SceneManagement;

public class EnemyDamage : MonoBehaviour
{
    // Usamos 'damage' como entero para que coincida con la lógica de daño que espera un 'int'
    // aunque tu original fuera 'float'. Lo cambié a int para simplificar.
    [SerializeField] protected int damage = 1;

    protected void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            // ?? ¡CORRECCIÓN CLAVE! Reemplazamos 'PlayerController' por 'ControladorJugador'
            ControladorJugador jugador = collision.GetComponent<ControladorJugador>();

            if (jugador != null)
            {
                // Como tu script ControladorJugador reinicia el nivel con Die(),
                // es mejor llamar a Die() directamente en vez de TakeDamage(damage), 
                // ya que tu script de jugador actual no tiene un sistema de salud.
                jugador.Die();
            }
        }
    }
}